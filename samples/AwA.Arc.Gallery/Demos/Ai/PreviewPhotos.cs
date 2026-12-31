using System;
using AwA.Arc.Special.Ai;
using AwAUI.Graphics;
using AwAUI.Imaging;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>On-demand bitmaps shared across the AI previews and playgrounds.</summary>
internal static class PreviewPhotos
{
    private static readonly Lazy<Bitmap> s_alpine = Load("alpine");
    private static readonly Lazy<Bitmap> s_product = Load("headphones");
    private static readonly Lazy<Bitmap[]> s_portraits = new(() =>
        [Decode("portrait-a"), Decode("portrait-b"), Decode("portrait-c")]);

    internal static Bitmap Alpine => s_alpine.Value;
    internal static Bitmap Product => s_product.Value;
    internal static Bitmap[] Portraits => s_portraits.Value;

    private static readonly Lazy<Bitmap>[] Images =
    [
        Load("sailing"), Load("terrace"), Load("coast-road"), Load("lighthouse"),
    ];

    private static readonly string[] Descriptions =
    [
        "A red sailboat cutting across deep blue water",
        "A seaside villa with a pool and red parasol",
        "A yellow convertible on a winding coastal road",
        "A lighthouse above waves breaking on the rocks",
    ];

    internal static ImageRevealSimulationPicture Picture(int index) =>
        new() { Image = Images[index].Value, AltText = Descriptions[index] };

    private static Lazy<Bitmap> Load(string name) => new(() => Decode(name));

    private static Bitmap Decode(string name)
    {
        using var file = typeof(PreviewPhotos).Assembly.GetManifestResourceStream($"AwA.Arc.Gallery.Ai.{name}.webp")
            ?? throw new InvalidOperationException($"Missing photo {name}.");
        var bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        return WebPCodec.Decode(bytes);
    }
}
