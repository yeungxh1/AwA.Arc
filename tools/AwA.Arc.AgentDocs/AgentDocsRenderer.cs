using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Docs;

namespace AwA.Arc.AgentDocs;

public static class AgentDocsRenderer
{
    public static void WriteAll(IReadOnlyList<AgentDocItem> items, string outputRoot, string baseUrl, string version)
    {
        baseUrl = baseUrl.TrimEnd('/');
        Directory.CreateDirectory(outputRoot);
        foreach (string folder in new[] { "components", "blocks", "screens", "docs", "packs", "schema" })
        {
            Directory.CreateDirectory(Path.Combine(outputRoot, folder));
        }

        foreach (var item in items)
        {
            string folder = item.Kind switch
            {
                "block" => "blocks",
                "screen" => "screens",
                "doc" => "docs",
                _ => "components",
            };
            File.WriteAllText(Path.Combine(outputRoot, folder, item.Slug + ".md"), RenderItem(item, items, version), new UTF8Encoding(false));
        }

        WritePacks(items, outputRoot, baseUrl, version);
        File.WriteAllText(Path.Combine(outputRoot, "llms.txt"), RenderLlms(items, baseUrl, version, small: false), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(outputRoot, "llms-small.txt"), RenderLlms(items, baseUrl, version, small: true), new UTF8Encoding(false));
        WriteFullCorpus(items, outputRoot, baseUrl, version);
        WriteCatalog(items, outputRoot, baseUrl, version);
        WriteGalleryIndex(outputRoot);
        File.WriteAllText(Path.Combine(outputRoot, "schema", "catalog.schema.json"), CatalogSchema, new UTF8Encoding(false));
    }

    // Resolve short links before downloading Wasm, without fetching the full API catalog.
    public static void WriteGalleryIndex(string outputRoot)
    {
        Directory.CreateDirectory(outputRoot);
        var entries = GalleryCatalog.Docs.Concat(GalleryCatalog.AllComponents).Select(entry =>
        {
            string path = GalleryDocs.GetRelativePath(entry, GalleryDocLanguages.EnUs);
            return JsonSerializer.Serialize(new
            {
                slug = entry.Slug,
                title = entry.Title,
                zh = GalleryDocs.TryGet(entry, GalleryDocLanguages.ZhCn)?.Title,
                type = entry.ClassName,
                bundle = entry.IsDoc ? "core" : GalleryBundleRouter.BundleForEntry(entry),
                directory = path[..path.LastIndexOf('/')],
            });
        });
        File.WriteAllText(Path.Combine(outputRoot, "gallery-index.json"), "[\n" + string.Join(",\n", entries) + "\n]\n");
    }

    private static string RenderItem(AgentDocItem item, IReadOnlyList<AgentDocItem> allItems, string version)
    {
        var bySlug = allItems.Where(other => other.Kind != "doc").GroupBy(other => other.Slug).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var md = new StringBuilder(12_000);
        md.Append("# ").AppendLine(item.Title);
        md.AppendLine();
        md.Append("> ").AppendLine(item.Description);
        md.AppendLine();
        md.AppendLine("## Identity");
        md.AppendLine();
        md.AppendLine($"- Kind: `{item.Kind}`");
        md.AppendLine($"- Section / category: `{item.Section}` / `{item.Category}`");
        if (item.ClassName is not null) md.AppendLine($"- Class: `{item.Namespace}.{item.ClassName}`");
        if (item.InstallPackage is not null) md.AppendLine($"- Install package: `{item.InstallPackage}`");
        if (item.ImplementationPackage is not null && item.ImplementationPackage != item.InstallPackage) md.AppendLine($"- Implementation package: `{item.ImplementationPackage}`");
        md.AppendLine($"- Gallery: {item.GalleryUrl}");
        md.AppendLine($"- Canonical markdown: {item.MarkdownUrl}");
        md.AppendLine($"- Generated from AwA.Arc `{version}`");
        if (item.IsArcPort && item.UpstreamArcSlug is not null)
        {
            md.AppendLine($"- React Arc design counterpart: https://uiarc.dev/components/{item.UpstreamArcSlug} (visual/behavioral reference only; APIs differ)");
        }
        if (item.IsGroup)
        {
            md.AppendLine("- Important: this is a family overview, not a concrete component class.");
        }
        md.AppendLine();

        md.AppendLine("## Agent selection contract");
        md.AppendLine();
        md.AppendLine("### Use this when");
        AppendBullets(md, item.WhenToUse, "Use when the requested behavior matches the summary above.");
        md.AppendLine();
        md.AppendLine("### Do not use this when");
        AppendBullets(md, item.WhenNotToUse, "No negative selection rule is curated yet; compare the related items before choosing.");
        md.AppendLine();
        if (item.ChildrenItems.Count > 0)
        {
            md.AppendLine("### Child components");
            md.AppendLine();
            foreach (string child in item.ChildrenItems)
            {
                if (bySlug.TryGetValue(child, out var childItem))
                {
                    md.AppendLine($"- [{childItem.Title}]({childItem.MarkdownUrl}): {childItem.Description}");
                }
                else
                {
                    md.AppendLine($"- `{child}`");
                }
            }
            md.AppendLine();
        }

        if (item.InstallPackage is not null)
        {
            md.AppendLine("## Installation and registration");
            md.AppendLine();
            md.AppendLine("```bash");
            md.AppendLine($"dotnet add package {item.InstallPackage}");
            md.AppendLine("```");
            md.AppendLine();
            md.AppendLine("```csharp");
            md.AppendLine("// During application initialization, before mounting the root UI.");
            md.AppendLine("ArcTheme.Register();");
            if (item.Registrar is not null)
            {
                md.AppendLine(item.Registrar + ";");
            }
            else
            {
                md.AppendLine("// This package does not expose an additional public control registrar;");
                md.AppendLine("// its Arc integration is self-contained or module-initialized.");
            }
            md.AppendLine();
            md.AppendLine("// After creating or resolving your UIRoot:");
            md.AppendLine("ArcTheme.Attach(root);");
            md.AppendLine("```");
            md.AppendLine();
            md.AppendLine("Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.");
            md.AppendLine();
        }

        var hero = item.Examples.FirstOrDefault(e => e.IsHero) ?? item.Examples.FirstOrDefault();
        if (hero is not null || item.ClassName is not null)
        {
            md.AppendLine("## Quick start");
            md.AppendLine();
            if (hero is not null)
            {
                md.AppendLine("The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.");
                md.AppendLine();
                md.AppendLine("````csharp");
                md.Append(hero.CSharp);
                md.AppendLine("````");
                if (hero.Awaui is not null)
                {
                    md.AppendLine();
                    md.AppendLine("Equivalent `.awaui` markup when authoring in an AwAUI markup file:");
                    md.AppendLine();
                    md.AppendLine("````xml");
                    md.Append(hero.Awaui);
                    md.AppendLine("````");
                }
            }
            else
            {
                md.AppendLine("```csharp");
                string fullType = item.Namespace is null ? item.ClassName! : item.Namespace + "." + item.ClassName;
                var textProperty = item.Api.FirstOrDefault(p => p.Access == "set" && p.Type is "string" or "string?" && p.Name is "Label" or "Text" or "Title");
                if (textProperty is not null)
                {
                    md.AppendLine($"var control = new {fullType}");
                    md.AppendLine("{");
                    string sampleText = textProperty.Name == "Title" ? "Title" : "Continue";
                    md.AppendLine("    " + textProperty.Name + " = \"" + sampleText + "\",");
                    md.AppendLine("};");
                }
                else
                {
                    md.AppendLine($"var control = new {fullType}();");
                }
                md.AppendLine("```");
            }
            md.AppendLine();
        }

        md.AppendLine("## API reference");
        md.AppendLine();
        if (item.Api.Count == 0)
        {
            md.AppendLine(item.IsGroup
                ? "This family overview has no single public component type. Open the child component documents for exact APIs."
                : "No public API table could be extracted for this item. Treat the gallery example and source reference as authoritative.");
        }
        else
        {
            md.AppendLine("| Property | Type | Default | Access | Kind | Description |");
            md.AppendLine("| --- | --- | --- | --- | --- | --- |");
            foreach (var property in item.Api)
            {
                md.AppendLine($"| `{EscapeTable(property.Name)}` | `{EscapeTable(property.Type)}` | `{EscapeTable(property.DefaultValue)}` | `{property.Access}` | `{property.Kind}` | {EscapeTable(property.Description)} |");
            }
        }
        md.AppendLine();
        md.AppendLine("Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.");
        md.AppendLine();

        if (item.SupportingComponents.Count > 0)
        {
            md.AppendLine("## Composition part APIs");
            md.AppendLine();
            md.AppendLine("These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.");
            md.AppendLine();
            foreach (var part in item.SupportingComponents)
            {
                md.Append("### `").Append(part.Name).AppendLine("`");
                md.AppendLine();
                md.AppendLine($"Full type: `{part.FullName}`");
                md.AppendLine();
                if (!string.IsNullOrWhiteSpace(part.Description))
                {
                    md.AppendLine(part.Description);
                    md.AppendLine();
                }
                if (part.Properties.Count == 0)
                {
                    md.AppendLine("No public Arc-declared properties were extracted for this composition part.");
                    md.AppendLine();
                }
                else
                {
                    md.AppendLine("| Property | Type | Default | Access | Kind | Description |");
                    md.AppendLine("| --- | --- | --- | --- | --- | --- |");
                    foreach (var property in part.Properties)
                    {
                        md.AppendLine($"| `{EscapeTable(property.Name)}` | `{EscapeTable(property.Type)}` | `{EscapeTable(property.DefaultValue)}` | `{property.Access}` | `{property.Kind}` | {EscapeTable(property.Description)} |");
                    }
                    md.AppendLine();
                }
                foreach (var model in part.Models)
                {
                    md.Append("#### `").Append(model.Name).Append("` (").Append(model.Kind).AppendLine(")");
                    md.AppendLine();
                    if (!string.IsNullOrWhiteSpace(model.Description))
                    {
                        md.AppendLine(model.Description);
                        md.AppendLine();
                    }
                    if (model.Members.Count > 0)
                    {
                        md.AppendLine("| Member | Type | Value | Description |");
                        md.AppendLine("| --- | --- | --- | --- |");
                        foreach (var member in model.Members)
                        {
                            md.AppendLine($"| `{EscapeTable(member.Name)}` | `{EscapeTable(member.Type)}` | `{EscapeTable(member.Value ?? "")}` | {EscapeTable(member.Description)} |");
                        }
                        md.AppendLine();
                    }
                }
            }
        }

        if (item.Models.Count > 0)
        {
            md.AppendLine("## Supporting API models");
            md.AppendLine();
            md.AppendLine("These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.");
            md.AppendLine();
            foreach (var model in item.Models)
            {
                md.Append("### `").Append(model.Name).Append("` (").Append(model.Kind).AppendLine(")");
                md.AppendLine();
                if (!string.IsNullOrWhiteSpace(model.Description))
                {
                    md.AppendLine(model.Description);
                    md.AppendLine();
                }
                if (model.Members.Count > 0)
                {
                    md.AppendLine("| Member | Type | Value | Description |");
                    md.AppendLine("| --- | --- | --- | --- |");
                    foreach (var member in model.Members)
                    {
                        md.AppendLine($"| `{EscapeTable(member.Name)}` | `{EscapeTable(member.Type)}` | `{EscapeTable(member.Value ?? "")}` | {EscapeTable(member.Description)} |");
                    }
                    md.AppendLine();
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(item.ImplementationNotes) || !string.IsNullOrWhiteSpace(item.Guidance))
        {
            md.AppendLine("## Implementation notes");
            md.AppendLine();
            if (!string.IsNullOrWhiteSpace(item.ImplementationNotes))
            {
                md.AppendLine(item.ImplementationNotes);
                md.AppendLine();
            }
            if (!string.IsNullOrWhiteSpace(item.Guidance))
            {
                md.AppendLine(item.Guidance);
                md.AppendLine();
            }
        }

        AppendBehaviorSection(md, "Accessibility and interaction", item.Accessibility, "No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.");
        AppendBehaviorSection(md, "Motion", item.Motion, "No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.");
        AppendBehaviorSection(md, "Responsive and platform behavior", item.Responsive, "No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.");
        AppendBehaviorSection(md, "Performance", item.Performance, "No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.");

        md.AppendLine("## Notes for AI agents");
        md.AppendLine();
        AppendBullets(md, item.AiNotes, "Follow the global AwA.Arc agent rules.");
        md.AppendLine();

        if (item.Examples.Count > 0)
        {
            md.AppendLine("## Examples");
            md.AppendLine();
            foreach (var example in item.Examples)
            {
                md.Append("### ").AppendLine(example.Title);
                md.AppendLine();
                if (!string.IsNullOrWhiteSpace(example.Description))
                {
                    md.AppendLine(example.Description);
                    md.AppendLine();
                }
                md.AppendLine("````csharp");
                md.Append(example.CSharp);
                md.AppendLine("````");
                if (example.Awaui is not null)
                {
                    md.AppendLine();
                    md.AppendLine("`.awaui` form:");
                    md.AppendLine();
                    md.AppendLine("````xml");
                    md.Append(example.Awaui);
                    md.AppendLine("````");
                }
                md.AppendLine();
            }
        }

        if (item.Related.Count > 0)
        {
            md.AppendLine("## Related");
            md.AppendLine();
            foreach (string slug in item.Related)
            {
                if (bySlug.TryGetValue(slug, out var related))
                {
                    md.AppendLine($"- [{related.Title}]({related.MarkdownUrl}): {related.Description}");
                }
                else
                {
                    md.AppendLine($"- `{slug}`");
                }
            }
            md.AppendLine();
        }

        if (item.SourceFiles.Count > 0)
        {
            md.AppendLine("## Source and validation");
            md.AppendLine();
            foreach (string file in item.SourceFiles)
            {
                md.AppendLine($"- `{file}`");
            }
            md.AppendLine("- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.");
            md.AppendLine();
        }

        md.AppendLine("---");
        md.AppendLine($"Generated machine-readable agent documentation for AwA.Arc {version}. Do not edit this file directly; update the generator or its curated metadata.");
        return md.ToString();
    }

    private static void AppendBehaviorSection(StringBuilder md, string title, IReadOnlyList<string> notes, string fallback)
    {
        md.Append("## ").AppendLine(title);
        md.AppendLine();
        AppendBullets(md, notes, fallback);
        md.AppendLine();
    }

    private static void AppendBullets(StringBuilder md, IReadOnlyList<string> notes, string fallback)
    {
        if (notes.Count == 0)
        {
            md.AppendLine("- " + fallback);
            return;
        }
        foreach (string note in notes)
        {
            md.AppendLine("- " + note);
        }
    }

    private static string EscapeTable(string value)
        => value.Replace("|", "\\|", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim();

    private static string RenderLlms(IReadOnlyList<AgentDocItem> items, string baseUrl, string version, bool small)
    {
        var md = new StringBuilder(small ? 32_000 : 160_000);
        md.AppendLine("# AwA.Arc");
        md.AppendLine();
        md.AppendLine("> AwA.Arc is a Native AOT-safe C#/.NET port and extension of the Arc design system for AwAUI. It provides components, blocks, screens, mobile controls, special AI/motion widgets, .awaui markup support, and gallery-verified examples. This documentation is for coding agents generating correct AwAUI/C# UI, not React.");
        md.AppendLine();
        md.AppendLine($"Base URL: {baseUrl}/");
        md.AppendLine($"Version: {version}");
        md.AppendLine();
        md.AppendLine("## Non-negotiable rules for agents");
        md.AppendLine();
        foreach (string rule in GlobalRules())
        {
            md.AppendLine("- " + rule);
        }
        md.AppendLine();
        md.AppendLine("## Start here");
        md.AppendLine();
        md.AppendLine($"- [Agent rules]({baseUrl}/packs/rules.txt): compact standalone rules for generating AwA.Arc UI.");
        md.AppendLine($"- [Quickstart]({baseUrl}/packs/quickstart.txt): package installation, registration, theme attachment, and first component.");
        md.AppendLine($"- [C# authoring]({baseUrl}/packs/csharp-authoring.txt): object initializers, State<T>, callbacks, Node composition, and semantic tokens.");
        md.AppendLine($"- [.awaui authoring]({baseUrl}/packs/awaui-markup.txt): markup syntax, bindings, and when to use it.");
        md.AppendLine($"- [Machine-readable catalog]({baseUrl}/catalog.json): complete structured metadata and API extraction for every item.");
        md.AppendLine($"- [Selection index]({baseUrl}/packs/selection-index.txt): compact inventory grouped by task/domain.");
        md.AppendLine();

        if (!small)
        {
            RenderLlmsSection(md, "Guides", items.Where(i => i.Kind == "doc"));
            RenderLlmsSection(md, "Components", items.Where(i => i.Kind == "component" && i.Section == "Components"));
            RenderLlmsSection(md, "Studio and application components", items.Where(i => i.Kind == "component" && i.Section == "Components" && false));
            RenderLlmsSection(md, "Special components", items.Where(i => i.Kind == "component" && i.Section != "Components"));
            RenderLlmsSection(md, "Blocks", items.Where(i => i.Kind == "block"));
            RenderLlmsSection(md, "Screens", items.Where(i => i.Kind == "screen"));
        }
        else
        {
            foreach (var group in items.Where(i => i.Kind != "doc").GroupBy(i => (i.Section, i.Category)))
            {
                md.AppendLine($"- {group.Key.Section} / {group.Key.Category}: " + string.Join(", ", group.Select(i => $"[{i.Title}]({i.MarkdownUrl})")));
            }
            md.AppendLine();
        }

        md.AppendLine("## Task packs");
        md.AppendLine();
        foreach (string pack in PackNames())
        {
            md.AppendLine($"- [{pack}]({baseUrl}/packs/{pack}.txt)");
        }
        md.AppendLine();
        md.AppendLine("## Optional");
        md.AppendLine();
        md.AppendLine($"- [Full corpus]({baseUrl}/llms-full.txt): all generated item documentation concatenated; use only when a broad offline corpus is explicitly needed.");
        md.AppendLine($"- [Small index]({baseUrl}/llms-small.txt): compressed inventory for narrow context windows.");
        md.AppendLine($"- [Catalog JSON schema]({baseUrl}/schema/catalog.schema.json): schema for the machine-readable catalog.");
        return md.ToString();
    }

    private static void RenderLlmsSection(StringBuilder md, string title, IEnumerable<AgentDocItem> sectionItems)
    {
        var rows = sectionItems.ToArray();
        if (rows.Length == 0)
        {
            return;
        }
        md.Append("## ").AppendLine(title);
        md.AppendLine();
        foreach (var category in rows.GroupBy(i => i.Category))
        {
            md.AppendLine($"- **{category.Key}**");
            foreach (var item in category)
            {
                md.AppendLine($"  - [{item.Title}]({item.MarkdownUrl}): {item.Description}");
            }
        }
        md.AppendLine();
    }

    private static void WriteFullCorpus(IReadOnlyList<AgentDocItem> items, string outputRoot, string baseUrl, string version)
    {
        using var writer = new StreamWriter(Path.Combine(outputRoot, "llms-full.txt"), false, new UTF8Encoding(false));
        writer.WriteLine("# AwA.Arc full agent corpus");
        writer.WriteLine();
        writer.WriteLine($"> Complete generated agent-facing documentation for AwA.Arc {version}. Prefer llms.txt and individual item files for normal retrieval; this file is for deliberate broad-context ingestion.");
        writer.WriteLine();
        writer.WriteLine($"Base URL: {baseUrl}/");
        writer.WriteLine();
        writer.WriteLine(File.ReadAllText(Path.Combine(outputRoot, "packs", "rules.txt")));
        writer.WriteLine("\n---\n");
        writer.WriteLine(File.ReadAllText(Path.Combine(outputRoot, "packs", "quickstart.txt")));
        foreach (var item in items)
        {
            string folder = item.Kind switch
            {
                "block" => "blocks",
                "screen" => "screens",
                "doc" => "docs",
                _ => "components",
            };
            writer.WriteLine("\n---\n");
            writer.WriteLine(File.ReadAllText(Path.Combine(outputRoot, folder, item.Slug + ".md")));
        }
    }

    private static void WriteCatalog(IReadOnlyList<AgentDocItem> items, string outputRoot, string baseUrl, string version)
    {
        var catalog = new AgentCatalog(
            "awa-arc",
            baseUrl,
            DateTime.UtcNow.ToString("O"),
            version,
            "AwA.Arc machine-readable agent catalog: Native AOT-safe AwAUI/C# components, blocks, screens, mobile controls, and special AI/motion widgets.",
            "dotnet add package AwAUI.Arc",
            $"{baseUrl}/llms.txt",
            $"{baseUrl}/llms-small.txt",
            $"{baseUrl}/llms-full.txt",
            items);
        string json = JsonSerializer.Serialize(catalog, AgentDocsJsonContext.Default.AgentCatalog);
        File.WriteAllText(Path.Combine(outputRoot, "catalog.json"), json + "\n", new UTF8Encoding(false));
    }

    private static void WritePacks(IReadOnlyList<AgentDocItem> items, string outputRoot, string baseUrl, string version)
    {
        string packDir = Path.Combine(outputRoot, "packs");
        File.WriteAllText(Path.Combine(packDir, "rules.txt"), RenderRulesPack(baseUrl, version), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(packDir, "quickstart.txt"), RenderQuickstartPack(baseUrl, version), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(packDir, "csharp-authoring.txt"), RenderCSharpPack(items, baseUrl), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(packDir, "awaui-markup.txt"), RenderAwauiPack(items, baseUrl), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(packDir, "migration.txt"), RenderMigrationPack(baseUrl), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(packDir, "selection-index.txt"), RenderSelectionIndex(items), new UTF8Encoding(false));
        WriteDomainPack(items, packDir, "forms", "Forms and input selection", i => i.Category.Contains("Input", StringComparison.OrdinalIgnoreCase) || i.Category.Contains("Text field", StringComparison.OrdinalIgnoreCase) || i.Category.Contains("Form", StringComparison.OrdinalIgnoreCase) || i.Category.Contains("Select", StringComparison.OrdinalIgnoreCase) || i.Category.Contains("Picker", StringComparison.OrdinalIgnoreCase));
        WriteDomainPack(items, packDir, "charts-data", "Charts, tables, and dense data", i => i.Category.Contains("Chart", StringComparison.OrdinalIgnoreCase) || i.Category.Contains("Table", StringComparison.OrdinalIgnoreCase) || i.Slug is "data-grid" or "tree-table" or "property-grid");
        WriteDomainPack(items, packDir, "overlays-navigation", "Overlays, navigation, and disclosure", i => i.Category.Contains("Overlay", StringComparison.OrdinalIgnoreCase) || i.Category.Contains("Navigation", StringComparison.OrdinalIgnoreCase) || i.Category.Contains("Menu", StringComparison.OrdinalIgnoreCase) || i.Category.Contains("Expand", StringComparison.OrdinalIgnoreCase));
        WriteDomainPack(items, packDir, "ai-special", "AI, agent, and special motion widgets", i => i.Section.Contains("Special", StringComparison.OrdinalIgnoreCase) || i.Category.Contains("Ai", StringComparison.OrdinalIgnoreCase) || i.Category.Contains("Agents", StringComparison.OrdinalIgnoreCase));
        WriteDomainPack(items, packDir, "mobile", "Mobile touch-native controls", i => i.Category == "Mobile" || i.Slug.StartsWith("mobile-", StringComparison.Ordinal));
        WriteDomainPack(items, packDir, "blocks-screens", "Composable blocks and full screens", i => i.Kind is "block" or "screen");
        WriteDomainPack(items, packDir, "studio", "Studio, editor, media, and developer tools", i => i.Bundle == "studio" || i.Category.Contains("Editor", StringComparison.OrdinalIgnoreCase) || i.Category.Contains("Application", StringComparison.OrdinalIgnoreCase) || i.Category.Contains("Media", StringComparison.OrdinalIgnoreCase));
    }

    private static string[] PackNames() =>
    [
        "rules", "quickstart", "csharp-authoring", "awaui-markup", "migration", "selection-index",
        "forms", "charts-data", "overlays-navigation", "ai-special", "mobile", "blocks-screens", "studio"
    ];

    private static IReadOnlyList<string> GlobalRules() =>
    [
        "AwA.Arc is C#/.NET for AwAUI. Never emit React, JSX, npm installation instructions, HTML event props, or camelCase React props when using these files.",
        "Use exact PascalCase component names, property names, enum values, namespaces, package IDs, and registrar methods shown in the item documentation or catalog.json.",
        "Install AwAUI.Arc.* NuGet packages; assembly and namespace names often remain AwA.Arc.* while package IDs use the AwAUI.Arc.* prefix.",
        "Register Arc styles before mounting UI and attach ArcTheme to the UIRoot. Additional AwAUI.Arc.* packages may require their own *Controls.Register() call.",
        "Prefer the documented C# object-initializer examples in normal C# code and documented .awaui examples only inside AwAUI markup files.",
        "Compose UI with AwAUI Node/NodeList, State<T>, and C# delegate callbacks. Do not invent INotifyPropertyChanged, XAML, Razor, Blazor, or browser DOM patterns.",
        "Use semantic Arc tokens and utility classes such as foreground, background, surface, muted, border, accent, danger, and focus-ring instead of hard-coded colors.",
        "Respect ArcThemeManager.MotionLevel and reduced-motion behavior; never implement custom animation that ignores the user's motion setting.",
        "Preserve accessibility: labels, focus visibility, keyboard interaction, sufficient contrast, disabled semantics, and touch target size.",
        "When selection is uncertain, consult the item's Use/Do-not-use contract and related items instead of choosing the most visually elaborate component."
    ];

    private static string RenderRulesPack(string baseUrl, string version)
    {
        var md = new StringBuilder();
        md.AppendLine("# AwA.Arc agent rules");
        md.AppendLine();
        md.AppendLine($"Version: {version}. Canonical index: {baseUrl}/llms.txt");
        md.AppendLine();
        foreach (string rule in GlobalRules()) md.AppendLine("- " + rule);
        md.AppendLine();
        md.AppendLine("Validation workflow for agents:");
        md.AppendLine("1. Open catalog.json or the individual markdown file for the chosen item.");
        md.AppendLine("2. Copy the install package, registrar, class, namespace, and API names exactly.");
        md.AppendLine("3. Start from the quick-start example, then adapt only data, callbacks, layout classes, and documented properties.");
        md.AppendLine("4. If a desired property is absent from the API table, do not invent it; compose with documented slots/Children/Class or choose another item.");
        md.AppendLine("5. Build the project and fix type errors against the exact package version instead of guessing alternative APIs.");
        return md.ToString();
    }

    private static string RenderQuickstartPack(string baseUrl, string version)
    {
        return $$"""
        # AwA.Arc quickstart for agents

        Version: {{version}}. Canonical index: {{baseUrl}}/llms.txt

        ## Install

        Core components:

        ```bash
        dotnet add package AwAUI.Arc
        ```

        Common optional families:

        ```bash
        dotnet add package AwAUI.Arc.Special
        dotnet add package AwAUI.Arc.Special.Ai
        dotnet add package AwAUI.Arc.Mobile
        dotnet add package AwAUI.Arc.Markdown
        dotnet add package AwAUI.Arc.Chat
        ```

        Package IDs use `AwAUI.Arc.*`; namespaces generally remain `AwA.Arc` or a child namespace.

        ## Register and attach

        ```csharp
        using AwA.Arc;
        using AwAUI.UI;

        // During Application.Initialize or equivalent startup:
        ArcTheme.Register();
        ArcControls.Register();

        // If using optional packages, call their documented registrar too, for example:
        // AwA.Arc.Special.ArcSpecialControls.Register();
        // AwA.Arc.Mobile.ArcMobileControls.Register();

        // After creating/resolving the root:
        ArcTheme.Attach(root);
        ```

        ## First component in C#

        ```csharp
        using AwA.Arc;
        using AwAUI.UI;

        var saveButton = new Button
        {
            Variant = ButtonVariant.Primary,
            Children = [new Text("Save changes")],
            OnClick = _ => Save(),
        };
        ```

        ## First component in .awaui

        ```xml
        @using AwA.Arc

        <Button Variant="ButtonVariant.Primary" OnClick="_ => Save()">
            Save changes
        </Button>
        ```

        Use `.awaui` only in AwAUI markup files. In ordinary C# use object initializers and Node composition.
        """;
    }

    private static string RenderCSharpPack(IReadOnlyList<AgentDocItem> items, string baseUrl)
    {
        var button = items.FirstOrDefault(i => i.Slug == "button");
        var md = new StringBuilder();
        md.AppendLine("# AwA.Arc C# authoring pack");
        md.AppendLine();
        md.AppendLine("AwA.Arc components are AwAUI components configured with PascalCase C# properties. Typical usage is a node-producing method returning `Node` or composing `NodeList` children.");
        md.AppendLine();
        md.AppendLine("```csharp");
        md.AppendLine(button?.Examples.FirstOrDefault()?.CSharp.Trim() ?? "new Button { Children = [new Text(\"Save\")] };");
        md.AppendLine("```");
        md.AppendLine();
        md.AppendLine("Key patterns:");
        md.AppendLine("- Object initializers set configuration once; mutable UI state normally lives in `State<T>`.");
        md.AppendLine("- `Children` accepts `NodeList` collection expressions such as `[new Text(\"Save\")]`.");
        md.AppendLine("- Callbacks are C# delegates such as `Action<PointerEvent>` or item-specific generic delegates. Check each API table exactly.");
        md.AppendLine("- `Class` merges Tailwind/Arc utility classes; prefer semantic tokens over raw hex colors.");
        md.AppendLine("- `Rest` forwards unmatched attributes to the rendered root where supported.");
        md.AppendLine("- Blocks and screens are composition blueprints, not page framework magic; wire their data records and callbacks into application state.");
        md.AppendLine();
        md.AppendLine($"Machine-readable API source: {baseUrl}/catalog.json");
        return md.ToString();
    }

    private static string RenderAwauiPack(IReadOnlyList<AgentDocItem> items, string baseUrl)
    {
        var examples = items.SelectMany(i => i.Examples.Select(e => (i, e))).Where(x => x.e.Awaui is not null).Take(8).ToArray();
        var md = new StringBuilder();
        md.AppendLine("# AwA.Arc .awaui authoring pack");
        md.AppendLine();
        md.AppendLine(".awaui is AwAUI markup. It is not HTML, Razor, XAML, or JSX. Use PascalCase component tags and exact C# enum/property names. Expressions are C# expressions.");
        md.AppendLine();
        foreach (var example in examples)
        {
            md.AppendLine($"## {example.i.Title} / {example.e.Title}");
            md.AppendLine();
            md.AppendLine("```xml");
            md.AppendLine(example.e.Awaui!.Trim());
            md.AppendLine("```");
            md.AppendLine();
        }
        md.AppendLine("Rules:");
        md.AppendLine("- Do not convert enum values to strings such as `primary`; use `ButtonVariant.Primary` unless the example explicitly shows otherwise.");
        md.AppendLine("- Bind state with the same AwAUI `State<T>` model used in C# examples.");
        md.AppendLine("- If a component has no .awaui example in its item file, use the C# object-initializer form instead of inventing markup.");
        md.AppendLine($"- Individual component examples: {baseUrl}/llms.txt");
        return md.ToString();
    }

    private static string RenderMigrationPack(string baseUrl)
    {
        return $$"""
        # AwA.Arc migration and interoperability notes for agents

        AwA.Arc is visually and behaviorally inspired by the React Arc design system, but its public API is C#/.NET for AwAUI. React Arc pages are useful for design intent only. Never copy React props, npm commands, JSX, browser-only DOM assumptions, or TypeScript types into AwA.Arc code.

        When migrating TkCode.Arc code, consult the repository guide `docs/migration-from-tkcode-arc.md`. The broad migration direction is:

        - `TKCode.Arc` namespaces become `AwA.Arc` namespaces.
        - NuGet package IDs use `AwAUI.Arc.*`.
        - Component composition remains AwAUI-native: Node, NodeList, State<T>, delegates, and .awaui where available.
        - ArcTheme registration/attachment is mandatory for semantic tokens, motion, density, and component styling.

        Canonical machine-readable inventory: {{baseUrl}}/catalog.json
        """;
    }

    private static string RenderSelectionIndex(IReadOnlyList<AgentDocItem> items)
    {
        var md = new StringBuilder();
        md.AppendLine("# AwA.Arc selection index");
        md.AppendLine();
        foreach (var group in items.Where(i => i.Kind != "doc").GroupBy(i => (i.Section, i.Category)))
        {
            md.AppendLine($"## {group.Key.Section} / {group.Key.Category}");
            foreach (var item in group)
            {
                md.AppendLine($"- {item.Slug}: {item.Title} — {item.Description}");
            }
            md.AppendLine();
        }
        return md.ToString();
    }

    private static void WriteDomainPack(IReadOnlyList<AgentDocItem> items, string packDir, string slug, string title, Func<AgentDocItem, bool> predicate)
    {
        var rows = items.Where(predicate).Where(i => i.Kind != "doc").ToArray();
        var md = new StringBuilder();
        md.AppendLine($"# AwA.Arc pack: {title}");
        md.AppendLine();
        md.AppendLine("Use this pack to select a component, then open the linked item file before writing code. Do not infer APIs from this compact index alone.");
        md.AppendLine();
        foreach (var item in rows)
        {
            md.AppendLine($"## {item.Title}");
            md.AppendLine($"- File: {item.MarkdownUrl}");
            md.AppendLine($"- Summary: {item.Description}");
            if (item.WhenToUse.Count > 0) md.AppendLine($"- Use: {item.WhenToUse[0]}");
            if (item.WhenNotToUse.Count > 0) md.AppendLine($"- Avoid: {item.WhenNotToUse[0]}");
            md.AppendLine();
        }
        File.WriteAllText(Path.Combine(packDir, slug + ".txt"), md.ToString(), new UTF8Encoding(false));
    }

    private const string CatalogSchema = """
    {
      "$schema": "https://json-schema.org/draft/2020-12/schema",
      "$id": "https://awaui.com/arc/schema/catalog.schema.json",
      "title": "AwA.Arc agent catalog",
      "type": "object",
      "required": ["name", "homepage", "generatedAt", "version", "description", "install", "items"],
      "properties": {
        "name": { "type": "string" },
        "homepage": { "type": "string", "format": "uri" },
        "generatedAt": { "type": "string", "format": "date-time" },
        "version": { "type": "string" },
        "description": { "type": "string" },
        "install": { "type": "string" },
        "llms": { "type": "string", "format": "uri" },
        "llmsSmall": { "type": "string", "format": "uri" },
        "llmsFull": { "type": "string", "format": "uri" },
        "items": {
          "type": "array",
          "items": {
            "type": "object",
            "required": ["slug", "kind", "title", "description", "section", "category", "bundle", "galleryUrl", "markdownUrl", "isGroup", "isArcPort", "keywords", "whenToUse", "whenNotToUse", "accessibility", "motion", "responsive", "performance", "aiNotes", "related", "childrenItems", "api", "supportingComponents", "models", "examples", "sourceFiles"],
            "properties": {
              "slug": { "type": "string" },
              "kind": { "enum": ["component", "block", "screen", "doc"] },
              "title": { "type": "string" },
              "description": { "type": "string" },
              "section": { "type": "string" },
              "category": { "type": "string" },
              "className": { "type": "string" },
              "namespace": { "type": "string" },
              "installPackage": { "type": "string" },
              "implementationPackage": { "type": "string" },
              "registrar": { "type": "string" },
              "bundle": { "type": "string" },
              "galleryUrl": { "type": "string", "format": "uri" },
              "markdownUrl": { "type": "string", "format": "uri" },
              "isGroup": { "type": "boolean" },
              "isArcPort": { "type": "boolean" },
              "upstreamArcSlug": { "type": "string" },
              "keywords": { "type": "array", "items": { "type": "string" } },
              "whenToUse": { "type": "array", "items": { "type": "string" } },
              "whenNotToUse": { "type": "array", "items": { "type": "string" } },
              "accessibility": { "type": "array", "items": { "type": "string" } },
              "motion": { "type": "array", "items": { "type": "string" } },
              "responsive": { "type": "array", "items": { "type": "string" } },
              "performance": { "type": "array", "items": { "type": "string" } },
              "aiNotes": { "type": "array", "items": { "type": "string" } },
              "related": { "type": "array", "items": { "type": "string" } },
              "childrenItems": { "type": "array", "items": { "type": "string" } },
              "implementationNotes": { "type": "string" },
              "guidance": { "type": "string" },
              "api": {
                "type": "array",
                "items": {
                  "type": "object",
                  "required": ["name", "type", "defaultValue", "access", "kind", "description"],
                  "properties": {
                    "name": { "type": "string" },
                    "type": { "type": "string" },
                    "defaultValue": { "type": "string" },
                    "access": { "type": "string" },
                    "kind": { "type": "string" },
                    "description": { "type": "string" }
                  }
                }
              },
              "supportingComponents": {
                "type": "array",
                "items": {
                  "type": "object",
                  "required": ["name", "fullName", "properties", "models"],
                  "properties": {
                    "name": { "type": "string" },
                    "fullName": { "type": "string" },
                    "description": { "type": "string" },
                    "properties": {
                      "type": "array",
                      "items": {
                        "type": "object",
                        "required": ["name", "type", "defaultValue", "access", "kind", "description"],
                        "properties": {
                          "name": { "type": "string" },
                          "type": { "type": "string" },
                          "defaultValue": { "type": "string" },
                          "access": { "type": "string" },
                          "kind": { "type": "string" },
                          "description": { "type": "string" }
                        }
                      }
                    },
                    "models": {
                      "type": "array",
                      "items": {
                        "type": "object",
                        "required": ["name", "kind", "description", "members"],
                        "properties": {
                          "name": { "type": "string" },
                          "kind": { "type": "string" },
                          "description": { "type": "string" },
                          "members": {
                            "type": "array",
                            "items": {
                              "type": "object",
                              "required": ["name", "type", "description"],
                              "properties": {
                                "name": { "type": "string" },
                                "type": { "type": "string" },
                                "description": { "type": "string" },
                                "value": { "type": "string" }
                              }
                            }
                          }
                        }
                      }
                    }
                  }
                }
              },
              "models": {
                "type": "array",
                "items": {
                  "type": "object",
                  "required": ["name", "kind", "description", "members"],
                  "properties": {
                    "name": { "type": "string" },
                    "kind": { "type": "string" },
                    "description": { "type": "string" },
                    "members": {
                      "type": "array",
                      "items": {
                        "type": "object",
                        "required": ["name", "type", "description"],
                        "properties": {
                          "name": { "type": "string" },
                          "type": { "type": "string" },
                          "description": { "type": "string" },
                          "value": { "type": "string" }
                        }
                      }
                    }
                  }
                }
              },
              "examples": {
                "type": "array",
                "items": {
                  "type": "object",
                  "required": ["title", "description", "cSharp", "isHero"],
                  "properties": {
                    "title": { "type": "string" },
                    "description": { "type": "string" },
                    "cSharp": { "type": "string" },
                    "awaui": { "type": "string" },
                    "isHero": { "type": "boolean" }
                  }
                }
              },
              "sourceFiles": { "type": "array", "items": { "type": "string" } }
            }
          }
        }
      }
    }
    """;
}
