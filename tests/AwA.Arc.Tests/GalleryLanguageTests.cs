using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Docs;
using AwA.Arc.Gallery.Shell;
using Xunit;

namespace AwA.Arc.Tests;

/// <summary>The documentation language is process-wide, so tests that switch it must not run beside ones that render docs.</summary>
[CollectionDefinition("GalleryLanguage", DisableParallelization = true)]
public sealed class GalleryLanguageCollectionDefinition;

[Collection("GalleryLanguage")]
public sealed class GalleryLanguageTests
{
    [Fact]
    public async Task PreparedDocument_IsSharedAndBoundToTheSelectedLanguage()
    {
        var before = GalleryAssets.NetworkLoader;
        var language = GalleryDocs.CurrentLanguage.Peek();
        var responses = new List<string>();
        var pending = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entry = GalleryCatalog.FindBySlug("button")!;
        try
        {
            GalleryDocs.ClearCache();
            GalleryDocs.CurrentLanguage.Value = GalleryDocLanguages.EnUs;
            GalleryAssets.NetworkLoader = path =>
            {
                responses.Add(path);
                return path.EndsWith("/zh-CN.md", StringComparison.Ordinal)
                    ? Task.FromResult(System.Text.Encoding.UTF8.GetBytes("# 中文"))
                    : pending.Task;
            };
            GalleryDocs.PrepareForNavigation(entry.Slug);
            GalleryDocs.PrepareForNavigation(entry.Slug);
            var first = GalleryDocs.GetAsync(entry);
            Assert.False(first.IsCompleted);
            Assert.Equal(GalleryDocs.GetRelativePath(entry, GalleryDocLanguages.EnUs), Assert.Single(responses));
            var translated = await GalleryDocs.GetAsync(entry, GalleryDocLanguages.ZhCn);
            Assert.Equal(GalleryDocLanguages.ZhCn, translated?.RequestedLanguage);
            pending.SetResult(System.Text.Encoding.UTF8.GetBytes("# Example"));
            var english = await first;
            Assert.Equal(GalleryDocLanguages.EnUs, english?.RequestedLanguage);
            Assert.Same(english, GalleryDocs.TryGet(entry, GalleryDocLanguages.EnUs));
            Assert.Same(translated, GalleryDocs.TryGet(entry, GalleryDocLanguages.ZhCn));
            Assert.Equal(2, responses.Count);
        }
        finally
        {
            pending.TrySetResult([]);
            GalleryAssets.NetworkLoader = before;
            GalleryDocs.CurrentLanguage.Value = language;
            GalleryDocs.ClearCache();
        }
    }

    [Fact]
    public void MissingPreparedDocument_StillRendersBuiltInExamples()
    {
        var before = GalleryAssets.NetworkLoader;
        var language = GalleryDocs.CurrentLanguage.Peek();
        var entry = GalleryCatalog.FindBySlug("button")!;
        try
        {
            GalleryDocs.ClearCache();
            GalleryDocs.CurrentLanguage.Value = GalleryDocLanguages.EnUs;
            int requests = 0;
            GalleryAssets.NetworkLoader = _ =>
            {
                requests++;
                return Task.FromResult(Array.Empty<byte>());
            };
            GalleryDocs.PrepareForNavigation(entry.Slug);
            using var host = new ArcTestHost(width: 1380f, height: 800f);
            host.Mount(new GalleryPageView { Entry = entry, Toasts = new ToastStore() });
            host.Frame();
            Assert.Equal(1, requests);
            Assert.Empty(host.FindAll(e => e.TextContent == "Loading documentation…"));
            Assert.NotEmpty(host.FindAll(e => e.TextContent == "Copy code"));
        }
        finally
        {
            GalleryAssets.NetworkLoader = before;
            GalleryDocs.CurrentLanguage.Value = language;
            GalleryDocs.ClearCache();
        }
    }

    [Fact]
    public void LanguageToggle_StoresTheChoiceForTheNextBundle()
    {
        var saved = new List<string>();
        string before = GalleryDocs.CurrentLanguage.Peek();
        GalleryDocs.LanguageSaver = saved.Add;
        try
        {
            using var host = new ArcTestHost(width: 1380f, height: 400f);
            GalleryDocs.CurrentLanguage.Value = GalleryDocLanguages.EnUs;
            host.Mount(new GalleryTopBar { CurrentRoute = GalleryRoute.Home });

            host.Click(host.FindAll(e => e.Tag == "button" && e.TextContent == "EN").First());
            Assert.Equal(GalleryDocLanguages.ZhCn, GalleryDocs.CurrentLanguage.Peek());
            Assert.Equal([GalleryDocLanguages.ZhCn], saved);
        }
        finally
        {
            GalleryDocs.LanguageSaver = null;
            GalleryDocs.CurrentLanguage.Value = before;
        }
    }
}
