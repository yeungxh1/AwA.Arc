using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.Text.OpenType;
using AwAUI.UI;

namespace AwA.Arc.Fonts;

/// <summary>
/// Metadata and lazy cached embedded OpenType binary loader for a font asset shipped in <c>AwA.Arc.Fonts*</c>.
/// NativeAOT and trimming safe (reads directly from <see cref="Assembly.GetManifestResourceStream(string)"/>).
/// </summary>
public sealed class ArcFontAsset
{
    private readonly Assembly _resourceAssembly;
    private readonly Lazy<ReadOnlyMemory<byte>> _bytes;
    private readonly Lazy<FontSource> _source;

    internal ArcFontAsset(
        string resourceName,
        string familyName,
        FontWeight weight,
        FontStyle style,
        string collectionKey,
        string licenseResourceName,
        Assembly? resourceAssembly = null)
    {
        _resourceAssembly = resourceAssembly ?? typeof(ArcFontAsset).Assembly;
        ResourceName = resourceName;
        FamilyName = familyName;
        Weight = weight;
        Style = style;
        CollectionKey = collectionKey;
        LicenseResourceName = licenseResourceName;
        _bytes = new Lazy<ReadOnlyMemory<byte>>(() => LoadResourceBytes(_resourceAssembly, resourceName));
        _source = new Lazy<FontSource>(() => new EmbeddedFontSource(resourceName, _bytes));
    }

    /// <summary>Embedded manifest resource name inside the owning font assembly.</summary>
    public string ResourceName { get; }

    /// <summary>Canonical CSS / OpenType family name (e.g. <c>"Geist"</c>, <c>"Geist Mono"</c>, <c>"Silkscreen"</c>, <c>"VT323"</c>).</summary>
    public string FamilyName { get; }

    /// <summary>Font weight (e.g. Regular 400, Medium 500, Bold 700).</summary>
    public FontWeight Weight { get; }

    /// <summary>Font style (Normal / Italic).</summary>
    public FontStyle Style { get; }

    /// <summary>Logical font collection key (<c>fonts:Geist</c>, <c>fonts:GeistMono</c>, <c>fonts:ArcPixel</c>).</summary>
    public string CollectionKey { get; }

    /// <summary>Embedded SIL OFL 1.1 license resource name.</summary>
    public string LicenseResourceName { get; }

    /// <summary>Returns the cached raw TrueType / OpenType bytes.</summary>
    public ReadOnlyMemory<byte> GetBytes() => _bytes.Value;

    /// <summary>Returns a reusable AwAUI <see cref="FontSource"/> backed by the cached embedded bytes.</summary>
    public FontSource ToFontSource() => _source.Value;

    /// <summary>Parses and returns the <see cref="OpenTypeFace"/> directly from embedded bytes.</summary>
    public OpenTypeFace LoadFace() => OpenTypeFace.Load(GetBytes(), faceIndex: 0);

    /// <summary>Reads the associated SIL OFL 1.1 license text.</summary>
    public string ReadLicenseText() => ReadEmbeddedLicenseText(_resourceAssembly, LicenseResourceName);

#if ARC_GALLERY_SHARED_FONTS
    // Assigned by the NetWasm host before it registers the first face. Each
    // font crosses the JS boundary just once, on first access through Lazy.
    internal static Func<string, byte[]>? SharedLoader { private get; set; }

    private static ReadOnlyMemory<byte> LoadResourceBytes(Assembly assembly, string resourceName)
    {
        int fileStart = resourceName.IndexOf('.', "AwA.Arc.Fonts.Assets.".Length) + 1;
        var load = SharedLoader ?? throw new InvalidOperationException("The gallery font loader is not initialized.");
        return load(resourceName[fileStart..]);
    }
#else
    private static ReadOnlyMemory<byte> LoadResourceBytes(Assembly assembly, string resourceName)
    {
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException($"Embedded font resource '{resourceName}' was not found in {assembly.GetName().Name}.", resourceName);
        var buffer = new byte[stream.Length];
        stream.ReadExactly(buffer);
        return buffer;
    }
#endif

    internal static string ReadEmbeddedLicenseText(Assembly assembly, string resourceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceName);
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException($"Embedded license resource '{resourceName}' was not found in {assembly.GetName().Name}.", resourceName);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private sealed class EmbeddedFontSource(string name, Lazy<ReadOnlyMemory<byte>> bytes) : FontSource
    {
        public override string Name => name;
        public override ReadOnlyMemory<byte> GetData() => bytes.Value;
    }
}

/// <summary>Base class for logical embedded AwA.Arc font collections mirroring <c>TKCode.Arc.Fonts</c>.</summary>
public abstract class EmbeddedArcFontCollection
{
    protected EmbeddedArcFontCollection(string key, IReadOnlyList<string> familyNames, IReadOnlyList<ArcFontAsset> assets)
    {
        Key = key;
        FamilyNames = familyNames;
        Assets = assets;
    }

    /// <summary>Logical collection URI key (e.g. <c>fonts:Geist</c>).</summary>
    public string Key { get; }

    /// <summary>Font family names provided by this collection.</summary>
    public IReadOnlyList<string> FamilyNames { get; }

    /// <summary>Embedded font assets belonging to this collection.</summary>
    public IReadOnlyList<ArcFontAsset> Assets { get; }

    /// <summary>Registers every asset in this collection into <paramref name="fontManager"/>.</summary>
    public IReadOnlyList<FontRegistration> RegisterInto(FontManager fontManager)
    {
        ArgumentNullException.ThrowIfNull(fontManager);
        var registrations = new FontRegistration[Assets.Count];
        for (var i = 0; i < Assets.Count; i++)
        {
            var asset = Assets[i];
            var descriptor = new FontDescriptor(asset.FamilyName, asset.Weight, asset.Style, FontStretch.Normal);
            registrations[i] = fontManager.Register(asset.ToFontSource(), descriptor);
        }
        return registrations;
    }

    /// <summary>Creates a standalone AwAUI <see cref="FontCollection"/> pre-populated with this font collection.</summary>
    public FontCollection CreateFontCollection(bool includeSystemFonts = false)
    {
        var collection = includeSystemFonts ? SystemFonts.CreateCollection() : new FontCollection();
        RegisterInto(collection);
        return collection;
    }
}

/// <summary>Geist (400, 500) as the font collection <c>fonts:Geist</c>; family name <c>"Geist"</c>.</summary>
public sealed class GeistFontCollection : EmbeddedArcFontCollection
{
    public const string CollectionKey = "fonts:Geist";

    public GeistFontCollection()
        : base(CollectionKey, [ArcFonts.GeistFamily], ArcFonts.GeistAssets)
    {
    }
}

/// <summary>Geist Mono (400, 500) as the font collection <c>fonts:GeistMono</c>; family name <c>"Geist Mono"</c>.</summary>
public sealed class GeistMonoFontCollection : EmbeddedArcFontCollection
{
    public const string CollectionKey = "fonts:GeistMono";

    public GeistMonoFontCollection()
        : base(CollectionKey, [ArcFonts.GeistMonoFamily], ArcFonts.GeistMonoAssets)
    {
    }
}

/// <summary>Catalog of embedded open-source fonts (SIL OFL 1.1) and recommended CSS font stacks for AwA.Arc.</summary>
public static class ArcFonts
{
    public const string GeistFamily = "Geist";
    public const string GeistMonoFamily = "Geist Mono";
    public const string SilkscreenFamily = "Silkscreen";
    public const string Vt323Family = "VT323";

    public const string GeistLicenseResource = "AwA.Arc.Fonts.Assets.OFL.txt";
    public const string SilkscreenLicenseResource = "AwA.Arc.Fonts.Assets.Silkscreen-OFL.txt";
    public const string Vt323LicenseResource = "AwA.Arc.Fonts.Assets.VT323-OFL.txt";

    public const string GeistFontStack = "\"Geist\", Inter, -apple-system, \"SF Pro Text\", \"Segoe UI\", \"PingFang SC\", \"Microsoft YaHei\", sans-serif";
    public const string GeistMonoFontStack = "\"Geist Mono\", Menlo, \"Cascadia Mono\", Consolas, \"DejaVu Sans Mono\", monospace";
    public const string PixelFontStack = "\"VT323\", Menlo, \"Cascadia Mono\", Consolas, \"DejaVu Sans Mono\", \"Courier New\", monospace";
    public const string PixelDisplayFontStack = "\"Silkscreen\", " + PixelFontStack;

    public static ArcFontAsset GeistRegular { get; } = new(
        "AwA.Arc.Fonts.Assets.Geist.Geist-Regular.ttf",
        GeistFamily,
        FontWeight.Normal,
        FontStyle.Normal,
        GeistFontCollection.CollectionKey,
        GeistLicenseResource);

    public static ArcFontAsset GeistMedium { get; } = new(
        "AwA.Arc.Fonts.Assets.Geist.Geist-Medium.ttf",
        GeistFamily,
        FontWeight.Medium,
        FontStyle.Normal,
        GeistFontCollection.CollectionKey,
        GeistLicenseResource);

    public static ArcFontAsset GeistMonoRegular { get; } = new(
        "AwA.Arc.Fonts.Assets.GeistMono.GeistMono-Regular.ttf",
        GeistMonoFamily,
        FontWeight.Normal,
        FontStyle.Normal,
        GeistMonoFontCollection.CollectionKey,
        GeistLicenseResource);

    public static ArcFontAsset GeistMonoMedium { get; } = new(
        "AwA.Arc.Fonts.Assets.GeistMono.GeistMono-Medium.ttf",
        GeistMonoFamily,
        FontWeight.Medium,
        FontStyle.Normal,
        GeistMonoFontCollection.CollectionKey,
        GeistLicenseResource);

    public static IReadOnlyList<ArcFontAsset> GeistAssets { get; } = [GeistRegular, GeistMedium];
    public static IReadOnlyList<ArcFontAsset> GeistMonoAssets { get; } = [GeistMonoRegular, GeistMonoMedium];
    public static IReadOnlyList<ArcFontAsset> AllAssets { get; } =
        [GeistRegular, GeistMedium, GeistMonoRegular, GeistMonoMedium];

    public static GeistFontCollection Geist { get; } = new();
    public static GeistMonoFontCollection GeistMono { get; } = new();

    /// <summary>Reads one of the embedded SIL OFL 1.1 license files from <c>AwA.Arc.Fonts</c>.</summary>
    public static string ReadLicenseText(string resourceName)
        => ArcFontAsset.ReadEmbeddedLicenseText(typeof(ArcFonts).Assembly, resourceName);

    public static string GeistLicenseText => ReadLicenseText(GeistLicenseResource);

    /// <summary>Creates an AwAUI <see cref="FontCollection"/> pre-registered with Geist + Geist Mono.</summary>
    public static FontCollection CreateFontCollection(bool includeSystemFonts = true)
    {
        var collection = includeSystemFonts ? SystemFonts.CreateCollection() : new FontCollection();
        collection.UseArcFonts();
        return collection;
    }
}

/// <summary>
/// Idempotent AwAUI font registration extensions for <see cref="FontManager"/>, <see cref="TextEngine"/>,
/// <see cref="RenderPipeline"/>, <see cref="UIRoot"/>, and <see cref="ArcThemeBuilder"/>.
/// Calling <c>UseArcFonts()</c> repeatedly on the same manager is a safe no-op.
/// </summary>
public static class ArcFontRegistrationExtensions
{
    private static readonly ConditionalWeakTable<FontManager, HashSet<string>> s_registered = new();

    /// <summary>Registers Geist and Geist Mono into <paramref name="fontManager"/> (idempotent per manager).</summary>
    public static FontManager UseArcFonts(this FontManager fontManager)
    {
        ArgumentNullException.ThrowIfNull(fontManager);
        RegisterOnce(fontManager, ArcFonts.Geist);
        RegisterOnce(fontManager, ArcFonts.GeistMono);
        return fontManager;
    }

    /// <summary>Registers Geist and Geist Mono into <paramref name="collection"/> (idempotent per collection).</summary>
    public static FontCollection UseArcFonts(this FontCollection collection)
    {
        ((FontManager)collection).UseArcFonts();
        return collection;
    }

    /// <summary>Registers Geist and Geist Mono into <paramref name="textEngine"/>'s <see cref="TextEngine.Fonts"/>.</summary>
    public static TextEngine UseArcFonts(this TextEngine textEngine)
    {
        ArgumentNullException.ThrowIfNull(textEngine);
        textEngine.Fonts.UseArcFonts();
        return textEngine;
    }

    /// <summary>Registers Geist and Geist Mono into <paramref name="pipeline"/>'s text engine.</summary>
    public static RenderPipeline UseArcFonts(this RenderPipeline pipeline)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        pipeline.TextEngine.UseArcFonts();
        return pipeline;
    }

    /// <summary>Registers Geist and Geist Mono into <paramref name="root"/>'s <see cref="UIRoot.TextEngine"/> if present.</summary>
    public static UIRoot UseArcFonts(this UIRoot root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root.TextEngine?.UseArcFonts();
        return root;
    }

    /// <summary>Configures Arc theme CSS font stacks to prefer Geist and Geist Mono, optionally registering them into <paramref name="fontManager"/>.</summary>
    public static ArcThemeBuilder UseArcFonts(this ArcThemeBuilder builder, FontManager? fontManager = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        fontManager?.UseArcFonts();
        return builder
            .CssVariable("--arc-font-body", ArcFonts.GeistFontStack)
            .CssVariable("--arc-font-display", ArcFonts.GeistFontStack)
            .CssVariable("--arc-font-mono", ArcFonts.GeistMonoFontStack);
    }

    /// <summary>Returns true if Geist and Geist Mono have been registered into <paramref name="fontManager"/>.</summary>
    public static bool HasArcFonts(this FontManager fontManager)
    {
        ArgumentNullException.ThrowIfNull(fontManager);
        return HasCollection(fontManager, GeistFontCollection.CollectionKey)
            && HasCollection(fontManager, GeistMonoFontCollection.CollectionKey);
    }

    internal static bool HasCollection(FontManager fontManager, string collectionKey)
    {
        if (!s_registered.TryGetValue(fontManager, out var set)) return false;
        lock (set)
        {
            return set.Contains(collectionKey);
        }
    }

    internal static void RegisterOnce(FontManager fontManager, EmbeddedArcFontCollection collection)
    {
        var set = s_registered.GetOrCreateValue(fontManager);
        lock (set)
        {
            if (!set.Add(collection.Key))
            {
                return;
            }
        }
        collection.RegisterInto(fontManager);
    }
}
