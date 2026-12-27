using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AwA.Arc;
using AwAUI.Localization;
using AwAUI.Localization.Json;

namespace AwA.Arc.Core.Tests.Issue24Localization;

public sealed partial class LocalizationCatalogTests
{
    private static readonly string[] RequiredNewPackages =
    [
        "AwA.Arc.Primitives",
        "AwA.Arc.Tables",
        "AwA.Arc.Extras",
        "AwA.Arc.DataGrid",
        "AwA.Arc.QrCode",
        "AwA.Arc.Charts",
        "AwA.Arc.AdvancedCharts",
        "AwA.Arc.Ribbon",
        "AwA.Arc.Dock",
        "AwA.Arc.RichTextEditor",
        "AwA.Arc.Workflow",
        "AwA.Arc.Editor.Controls",
        "AwA.Arc.Spreadsheet",
        "AwA.Arc.Reporting",
        "AwA.Arc.Planning",
        "AwA.Arc.Pdf",
        "AwA.Arc.Mobile",
        "AwA.Arc.Audio",
        "AwA.Arc.Video",
    ];

    private static readonly string[] ShippedCultures = ["en.json", "zh-Hans.json", "ru.json"];

    // Pre-existing intentional empty prefix in AwA.Arc.Special.Surfaces (WalletStackTypes.cs:79):
    // English formats "1 of 5" with no leading text while zh-Hans uses "第 " ("第 1 张，共 5 张").
    private static readonly HashSet<(string Package, string FileName, string Key)> AllowedEmptyValues =
    [
        ("AwA.Arc.Special.Surfaces", "en.json", "arc.WalletStack.CountBefore"),
    ];

    [GeneratedRegex(@"\{(\d+)(?:[,:][^}]*)?\}", RegexOptions.CultureInvariant)]
    private static partial Regex PlaceholderRegex();

    private static string RepoRoot
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "AwA.Arc.slnx")))
            {
                dir = dir.Parent;
            }
            return dir?.FullName ?? throw new InvalidOperationException("Could not locate repository root.");
        }
    }

    private static List<string> GetLocalizationPackageDirectories()
    {
        string srcDir = Path.Combine(RepoRoot, "src");
        var result = new List<string>();
        foreach (string pkgDir in Directory.EnumerateDirectories(srcDir).OrderBy(static p => p, StringComparer.Ordinal))
        {
            string locDir = Path.Combine(pkgDir, "Localization");
            if (Directory.Exists(locDir) && Directory.EnumerateFiles(locDir, "*.json").Any())
            {
                result.Add(pkgDir);
            }
        }
        return result;
    }

    private static Dictionary<string, string> ParseFlatCatalog(string path)
    {
        string json = File.ReadAllText(path);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);

        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (JsonProperty prop in doc.RootElement.EnumerateObject())
        {
            Assert.False(dict.ContainsKey(prop.Name), $"Duplicate key '{prop.Name}' in {path}.");
            Assert.Equal(JsonValueKind.String, prop.Value.ValueKind);
            dict[prop.Name] = prop.Value.GetString()!;
        }
        return dict;
    }

    private static string[] ExtractPlaceholders(string value)
    {
        var indices = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in PlaceholderRegex().Matches(value))
        {
            indices.Add(match.Groups[1].Value);
        }
        var sorted = indices.ToArray();
        Array.Sort(sorted, StringComparer.Ordinal);
        return sorted;
    }

    [Fact]
    public void AllExpectedPackages_HaveEnZhHansAndRuCatalogs()
    {
        string srcDir = Path.Combine(RepoRoot, "src");
        foreach (string packageName in RequiredNewPackages)
        {
            foreach (string fileName in ShippedCultures)
            {
                string path = Path.Combine(srcDir, packageName, "Localization", fileName);
                Assert.True(File.Exists(path), $"Missing {path}");
            }
        }
    }

    [Fact]
    public void AllCatalogs_ParseAsFlatDictionaries_WithNonEmptyValues_AndArcPrefix()
    {
        var packageDirs = GetLocalizationPackageDirectories();
        Assert.True(packageDirs.Count >= RequiredNewPackages.Length);

        foreach (string pkgDir in packageDirs)
        {
            string pkgName = Path.GetFileName(pkgDir);
            string locDir = Path.Combine(pkgDir, "Localization");
            foreach (string fileName in ShippedCultures)
            {
                string path = Path.Combine(locDir, fileName);
                Assert.True(File.Exists(path), $"Missing catalog file {path}.");

                Dictionary<string, string> catalog = ParseFlatCatalog(path);
                Assert.NotEmpty(catalog);

                foreach ((string key, string value) in catalog)
                {
                    Assert.StartsWith("arc.", key, StringComparison.Ordinal);
                    Assert.True(key.Split('.').Length >= 3, $"Key '{key}' in {pkgName}/{fileName} should follow arc.<Control>.<Key> naming.");
                    if (!AllowedEmptyValues.Contains((pkgName, fileName, key)))
                    {
                        Assert.False(string.IsNullOrWhiteSpace(value), $"Empty value for '{key}' in {pkgName}/{fileName}.");
                    }
                }
            }
        }
    }

    [Fact]
    public void AllCatalogs_HaveExactKeyAndPlaceholderParity_BetweenEnZhHansAndRu()
    {
        var packageDirs = GetLocalizationPackageDirectories();
        Assert.NotEmpty(packageDirs);

        foreach (string pkgDir in packageDirs)
        {
            string pkgName = Path.GetFileName(pkgDir);
            string enPath = Path.Combine(pkgDir, "Localization", "en.json");
            Dictionary<string, string> en = ParseFlatCatalog(enPath);

            foreach (string targetFile in new[] { "zh-Hans.json", "ru.json" })
            {
                string targetPath = Path.Combine(pkgDir, "Localization", targetFile);
                Assert.True(File.Exists(targetPath), $"Missing {targetPath}");
                Dictionary<string, string> target = ParseFlatCatalog(targetPath);

                var missing = en.Keys.Except(target.Keys, StringComparer.Ordinal).OrderBy(static k => k, StringComparer.Ordinal).ToArray();
                var extra = target.Keys.Except(en.Keys, StringComparer.Ordinal).OrderBy(static k => k, StringComparer.Ordinal).ToArray();
                Assert.True(missing.Length == 0, $"{pkgName}/{targetFile} missing keys: {string.Join(", ", missing)}");
                Assert.True(extra.Length == 0, $"{pkgName}/{targetFile} has extra keys: {string.Join(", ", extra)}");

                foreach (string key in en.Keys)
                {
                    string[] enPlaceholders = ExtractPlaceholders(en[key]);
                    string[] targetPlaceholders = ExtractPlaceholders(target[key]);
                    Assert.True(
                        enPlaceholders.SequenceEqual(targetPlaceholders, StringComparer.Ordinal),
                        $"Placeholder mismatch in {pkgName}/{targetFile} for '{key}': en=[{string.Join(",", enPlaceholders)}] {targetFile}=[{string.Join(",", targetPlaceholders)}]");
                }
            }
        }
    }

    [Fact]
    public void ArcLocalization_GetCulture_AndFallbackResolution_WorkForZhCnZhHansAndEn()
    {
        CultureInfo zhCn = ArcLocalization.GetCulture("zh-CN");
        CultureInfo zhHans = ArcLocalization.GetCulture("zh-Hans");
        CultureInfo en = ArcLocalization.GetCulture("en");

        Assert.Equal("zh-CN", zhCn.Name);
        Assert.Equal("zh-Hans", zhHans.Name);
        Assert.Equal("en", en.Name);

        // Verify zh-CN falls back to zh-Hans (via culture parent chain) and en acts as default fallback.
        bool reachesZhHans = false;
        CultureInfo? cursor = zhCn;
        while (cursor is not null && cursor.Name.Length > 0)
        {
            if (string.Equals(cursor.Name, "zh-Hans", StringComparison.OrdinalIgnoreCase))
            {
                reachesZhHans = true;
                break;
            }
            if (Equals(cursor, cursor.Parent)) break;
            cursor = cursor.Parent;
        }
        Assert.True(reachesZhHans, $"Expected '{zhCn.Name}' parent chain to include 'zh-Hans'.");

        string primitivesLocDir = Path.Combine(RepoRoot, "src", "AwA.Arc.Primitives", "Localization");
        string dataGridLocDir = Path.Combine(RepoRoot, "src", "AwA.Arc.DataGrid", "Localization");

        var manager = ArcLocalization.CreateManager(en, en);
        using var primitivesSource = JsonLocalizationSource.FromDirectory(primitivesLocDir);
        using var dataGridSource = JsonLocalizationSource.FromDirectory(dataGridLocDir);
        manager.AddSource(primitivesSource);
        manager.AddSource(dataGridSource);

        // English lookup
        manager.SetArcCulture("en");
        Assert.Equal("Select record...", ArcLocalization.Text(manager, "arc.Lookup.Placeholder", "fallback"));
        Assert.Equal("Filter (3)", ArcLocalization.Text(manager, "arc.DataGrid.FilterCount", "fallback", 3));

        // zh-Hans direct lookup
        manager.SetArcCulture("zh-Hans");
        Assert.Equal("请选择记录...", ArcLocalization.Text(manager, "arc.Lookup.Placeholder", "fallback"));
        Assert.Equal("筛选 (3)", ArcLocalization.Text(manager, "arc.DataGrid.FilterCount", "fallback", 3));

        // zh-CN resolves through fallback chain to zh-Hans
        manager.SetArcCulture("zh-CN");
        Assert.Equal("请选择记录...", ArcLocalization.Text(manager, "arc.Lookup.Placeholder", "fallback"));
        Assert.Equal("筛选 (3)", ArcLocalization.Text(manager, "arc.DataGrid.FilterCount", "fallback", 3));

        // ru and ru-RU resolve Russian translations directly and through parent fallback
        manager.SetArcCulture("ru");
        string ruSave = ArcLocalization.Text(manager, "arc.Common.Save", "Save");
        Assert.NotEqual("Save", ruSave);
        Assert.False(string.IsNullOrWhiteSpace(ruSave));
        manager.SetArcCulture("ru-RU");
        Assert.Equal(ruSave, ArcLocalization.Text(manager, "arc.Common.Save", "Save"));

        // Unknown culture falls back to en
        manager.SetArcCulture("zz-ZZ");
        Assert.Equal("Select record...", ArcLocalization.Text(manager, "arc.Lookup.Placeholder", "fallback"));

        // Missing key falls back to caller's englishDefault
        Assert.Equal("Default fallback", ArcLocalization.Text(manager, "arc.NonExistent.Key", "Default fallback"));
    }
}
