using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AwA.Arc.AgentDocs;

public static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            string repoRoot = FindRepoRoot(Environment.CurrentDirectory);
            string outputRoot = GetOption(args, "--out") ?? Path.Combine(repoRoot, "agentdocs");
            if (!Path.IsPathRooted(outputRoot))
            {
                outputRoot = Path.GetFullPath(outputRoot, repoRoot);
            }
            if (args.Contains("--gallery-index-only", StringComparer.Ordinal))
            {
                AgentDocsRenderer.WriteGalleryIndex(outputRoot);
                return 0;
            }
            string baseUrl = GetOption(args, "--base-url") ?? "https://awaui.com/arc";
            string version = ReadVersion(repoRoot);

            Console.WriteLine($"Building AwA.Arc agent documentation {version}");
            Console.WriteLine($"Repository: {repoRoot}");
            Console.WriteLine($"Output: {outputRoot}");
            var items = AgentDocBuilder.Build(repoRoot, baseUrl);
            Validate(items);
            AgentDocsRenderer.WriteAll(items, outputRoot, baseUrl, version);
            ValidateOutput(items, outputRoot, repoRoot);
            PrintSummary(items, outputRoot);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }

    private static void Validate(IReadOnlyList<AgentDocItem> items)
    {
        var duplicateSlugs = items.GroupBy(i => i.Slug, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
        if (duplicateSlugs.Length != 0)
        {
            throw new InvalidOperationException("Duplicate agent documentation slugs: " + string.Join(", ", duplicateSlugs));
        }
        var missingTypes = items.Where(i => i.Kind != "doc" && !i.IsGroup && i.ClassName is null).Select(i => i.Slug).ToArray();
        if (missingTypes.Length != 0)
        {
            throw new InvalidOperationException("Could not resolve component types for: " + string.Join(", ", missingTypes));
        }
    }

    private static void ValidateOutput(IReadOnlyList<AgentDocItem> items, string outputRoot, string repoRoot)
    {
        var errors = new List<string>();
        var slugs = items.Select(i => i.Slug).ToHashSet(StringComparer.Ordinal);
        foreach (var item in items)
        {
            string folder = item.Kind switch
            {
                "block" => "blocks",
                "screen" => "screens",
                "doc" => "docs",
                _ => "components",
            };
            string path = Path.Combine(outputRoot, folder, item.Slug + ".md");
            if (!File.Exists(path) || new FileInfo(path).Length == 0)
            {
                errors.Add("missing or empty markdown file: " + path);
                continue;
            }
            string firstLine = File.ReadLines(path).FirstOrDefault() ?? "";
            if (firstLine != "# " + item.Title)
            {
                errors.Add($"unexpected H1 in {path}: {firstLine}");
            }
            foreach (string related in item.Related.Concat(item.ChildrenItems))
            {
                if (!slugs.Contains(related))
                {
                    errors.Add($"{item.Slug} links unknown slug {related}");
                }
            }
            foreach (string source in item.SourceFiles)
            {
                if (source.Contains('*'))
                {
                    errors.Add($"{item.Slug} has wildcard source fallback {source}");
                }
                else if (!File.Exists(Path.Combine(repoRoot, source)))
                {
                    errors.Add($"{item.Slug} source file does not exist: {source}");
                }
            }
        }

        foreach (string required in new[] { "llms.txt", "llms-small.txt", "llms-full.txt", "catalog.json", "gallery-index.json" })
        {
            string path = Path.Combine(outputRoot, required);
            if (!File.Exists(path) || new FileInfo(path).Length == 0)
            {
                errors.Add("missing or empty output: " + required);
            }
        }
        string llms = File.ReadAllText(Path.Combine(outputRoot, "llms.txt"));
        if (!llms.StartsWith("# AwA.Arc\n\n> ", StringComparison.Ordinal))
        {
            errors.Add("llms.txt does not follow the required H1 + blockquote shape");
        }
        using var catalog = JsonDocument.Parse(File.ReadAllText(Path.Combine(outputRoot, "catalog.json")));
        if (!catalog.RootElement.TryGetProperty("items", out var jsonItems) || jsonItems.GetArrayLength() != items.Count)
        {
            errors.Add("catalog.json item count mismatch");
        }
        int packCount = Directory.GetFiles(Path.Combine(outputRoot, "packs"), "*.txt").Length;
        if (packCount != 13)
        {
            errors.Add($"expected 13 task packs, found {packCount}");
        }

        if (errors.Count != 0)
        {
            throw new InvalidOperationException("Agent documentation validation failed:\n" + string.Join('\n', errors.Take(40)));
        }
    }

    private static void PrintSummary(IReadOnlyList<AgentDocItem> items, string outputRoot)
    {
        int examples = items.Sum(i => i.Examples.Count);
        int awaui = items.Sum(i => i.Examples.Count(e => e.Awaui is not null));
        int api = items.Sum(i => i.Api.Count);
        Console.WriteLine($"Wrote {items.Count} agent files: {items.Count(i => i.Kind == "component")} components, {items.Count(i => i.Kind == "block")} blocks, {items.Count(i => i.Kind == "screen")} screens, {items.Count(i => i.Kind == "doc")} guides.");
        Console.WriteLine($"Extracted {api} API rows, {examples} C# examples, and {awaui} .awaui examples.");
        Console.WriteLine($"Index: {Path.Combine(outputRoot, "llms.txt")}");
        Console.WriteLine($"Catalog: {Path.Combine(outputRoot, "catalog.json")}");
    }

    private static string? GetOption(string[] args, string name)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == name && i + 1 < args.Length)
            {
                return args[i + 1];
            }
            if (args[i].StartsWith(name + "=", StringComparison.Ordinal))
            {
                return args[i][(name.Length + 1)..];
            }
        }
        return null;
    }

    private static string FindRepoRoot(string start)
    {
        var directory = new DirectoryInfo(start);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "AwA.Arc.slnx")))
            {
                return directory.FullName;
            }
            directory = directory.Parent;
        }
        throw new InvalidOperationException("Could not locate AwA.Arc.slnx above the current directory.");
    }

    private static string ReadVersion(string repoRoot)
    {
        string props = File.ReadAllText(Path.Combine(repoRoot, "Directory.Build.props"));
        var match = Regex.Match(props, "<Version>(?<version>[^<]+)</Version>");
        return match.Success ? match.Groups["version"].Value : "unknown";
    }
}
