#if ARC_GALLERY_AI
using System.IO;
using System.Runtime.CompilerServices;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>Body type for the AI examples. The gallery shell keeps its selected typeface.</summary>
internal static class GalleryAiFonts
{
    // Unmodified static faces from https://github.com/rsms/inter/releases/tag/v4.1.
    // The Inter Project Authors' SIL OFL accompanies the font files in Assets/Fonts/Inter.
    private static readonly ConditionalWeakTable<FontManager, object> s_registered = new();
    private static readonly FontSource s_regular = Read("Inter-Regular.ttf");
    private static readonly FontSource s_medium = Read("Inter-Medium.ttf");

    internal static void EnsureRegistered(FontManager fonts) =>
        s_registered.GetValue(fonts, static manager =>
        {
            manager.Register(s_regular, new FontDescriptor("Inter", FontWeight.Normal, FontStyle.Normal, FontStretch.Normal));
            manager.Register(s_medium, new FontDescriptor("Inter", FontWeight.Medium, FontStyle.Normal, FontStretch.Normal));
            return new object();
        });

    private static FontSource Read(string name)
    {
        using var resource = typeof(GalleryAiFonts).Assembly.GetManifestResourceStream("AwA.Arc.Gallery.Inter." + name)
            ?? throw new FileNotFoundException("Missing Inter preview font", name);
        var bytes = new byte[resource.Length];
        resource.ReadExactly(bytes);
        return FontSource.FromMemory(bytes);
    }
}
#endif

