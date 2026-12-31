using System.Text.Json;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Docs;

namespace AwA.Arc.Tests;

public sealed class GalleryIndexTests
{
    [Fact]
    public void CanonicalRoutesWinOverCaseInsensitiveClassAliases()
    {
        foreach (var entry in GalleryCatalog.Docs.Concat(GalleryCatalog.AllComponents))
            Assert.Same(entry, GalleryCatalog.FindBySlug(entry.Slug));

        Assert.Equal("ToastStack", GalleryCatalog.FindBySlug("toast")?.ClassName);
        Assert.Equal("Toast", GalleryCatalog.FindBySlug("toast-card")?.ClassName);
        Assert.Equal("toast", GalleryCatalog.FindBySlug("ToastStack")?.Slug);
        Assert.Equal("ai-command-palette", GalleryCatalog.FindBySlug("ai-command")?.Slug);
    }

    [Fact]
    public void BrowserIndexMatchesGalleryRoutesAndBothLanguages()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "AwA.Arc.slnx")))
            root = root.Parent;
        Assert.NotNull(root);
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(root.FullName, "agentdocs", "gallery-index.json")));
        var entries = json.RootElement.EnumerateArray().ToDictionary(
            e => e.GetProperty("slug").GetString()!, StringComparer.OrdinalIgnoreCase);
        foreach (var entry in GalleryCatalog.Docs.Concat(GalleryCatalog.AllComponents))
        {
            Assert.True(entries.Remove(entry.Slug, out var row), $"Missing {entry.Slug}. Regenerate with --gallery-index-only.");
            Assert.Equal(entry.Title, row.GetProperty("title").GetString());
            Assert.Equal(GalleryDocs.TryGet(entry, GalleryDocLanguages.ZhCn)?.Title, row.GetProperty("zh").GetString());
            Assert.Equal(entry.ClassName, row.GetProperty("type").GetString());
            Assert.Equal(entry.IsDoc ? "core" : GalleryBundleRouter.BundleForEntry(entry), row.GetProperty("bundle").GetString());
            var directory = row.GetProperty("directory").GetString();
            foreach (string language in new[] { GalleryDocLanguages.EnUs, GalleryDocLanguages.ZhCn })
            {
                string path = GalleryDocs.GetRelativePath(entry, language);
                Assert.Equal($"{directory}/{language}.md", path);
                Assert.True(File.Exists(Path.Combine(root.FullName, "samples", "AwA.Arc.Gallery", "Docs",
                    path["gallery-docs/".Length..])), path);
            }
        }
        Assert.Empty(entries);
    }
}
