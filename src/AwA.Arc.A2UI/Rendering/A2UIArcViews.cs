using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.A2UI;

/// <summary>The Arc catalog's 18 components (<see cref="A2UICatalogs.Arc"/>) rendered with AwA.Arc and AwA.Arc.Markdown controls.</summary>
public static class A2UIArcViews
{
    internal const int MaxChartPoints = 5000;

    public static void RegisterAll(A2UIComponentRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        string id = A2UICatalogs.ArcCatalogId;
        registry.Register(id, "BarChart", BuildBarChart)
                .Register(id, "LineChart", BuildLineChart)
                .Register(id, "DonutChart", BuildDonutChart)
                .Register(id, "Sparkline", BuildSparkline)
                .Register(id, "Metric", BuildMetric)
                .Register(id, "Table", BuildTable)
                .Register(id, "Timeline", BuildTimeline)
                .Register(id, "Stepper", BuildStepper)
                .Register(id, "Progress", BuildProgress)
                .Register(id, "Alert", BuildAlert)
                .Register(id, "Badge", BuildBadge)
                .Register(id, "Avatar", BuildAvatar)
                .Register(id, "Markdown", BuildMarkdown)
                .Register(id, "CodeBlock", BuildCodeBlock)
                .Register(id, "Accordion", BuildAccordion)
                .Register(id, "Switch", BuildSwitch)
                .Register(id, "SegmentedControl", BuildSegmentedControl)
                .Register(id, "Rating", BuildRating);
    }

    private static List<double> Numbers(JsonNode? node)
        => (node as JsonArray ?? new JsonArray())
            .Take(MaxChartPoints)
            .Select(v => A2UIJson.TryGetDouble(v, out double d) ? d : 0.0)
            .ToList();

    private static float PlotHeight(A2UINode node, float fallback)
        => node.GetNumber("height") is { } h ? (float)Math.Clamp(h, 120, 600) : fallback;

    private static Node BuildBarChart(A2UINode node, A2UIBuildContext context)
    {
        var labels = node.GetStringList("labels") ?? [];
        var values = Numbers(node.Get("values"));
        int count = Math.Min(Math.Min(labels.Count, values.Count), 48);
        var data = new List<ChartDatum>(count);
        for (int i = 0; i < count; i++)
        {
            data.Add(new ChartDatum(labels[i], values[i]));
        }

        return new BarChart
        {
            Height = PlotHeight(node, 180f),
            Data = data,
        };
    }

    private static Node BuildLineChart(A2UINode node, A2UIBuildContext context)
    {
        var labels = node.GetStringList("labels") ?? [];
        var rawSeries = (node.Get("series") as JsonArray ?? new JsonArray()).OfType<JsonObject>().ToList();
        var series = new List<LineSeries>(rawSeries.Count);
        foreach (var s in rawSeries)
        {
            series.Add(new LineSeries(A2UIJson.ToDisplayString(s["name"]), Numbers(s["values"])));
        }

        return new LineChart
        {
            Height = PlotHeight(node, 200f),
            Labels = labels.Take(MaxChartPoints).ToList(),
            Series = series,
        };
    }

    private static Node BuildDonutChart(A2UINode node, A2UIBuildContext context)
    {
        var labels = node.GetStringList("labels") ?? [];
        var values = Numbers(node.Get("values"));
        var data = labels.Zip(values, (l, v) => new ChartDatum(l, v)).ToList();
        return new DonutChart
        {
            Size = 180f,
            CenterLabel = node.GetString("totalLabel") ?? node.GetString("title"),
            Data = data,
        };
    }

    private static Node BuildSparkline(A2UINode node, A2UIBuildContext context)
    {
        return new Sparkline
        {
            Values = Numbers(node.Get("values")),
        };
    }

    private static Node BuildMetric(A2UINode node, A2UIBuildContext context)
    {
        double val = node.GetNumber("value") ?? 0;
        int decimals = Math.Clamp((int)(node.GetNumber("decimals") ?? 0), 0, 4);
        string? prefix = node.GetString("prefix");
        string? suffix = node.GetString("suffix");
        string formatted = val.ToString("N" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        string? change = node.GetString("change");
        bool? positive = change is not null
            ? !change.TrimStart().StartsWith("-", StringComparison.Ordinal)
            : null;

        return new MetricCard
        {
            Label = node.GetString("label"),
            Prefix = string.IsNullOrEmpty(prefix) ? null : prefix,
            Value = formatted,
            Suffix = string.IsNullOrEmpty(suffix) ? null : suffix,
            Delta = change,
            DeltaPositive = positive,
            Subtext = node.GetString("context"),
        };
    }

    private static Node BuildTable(A2UINode node, A2UIBuildContext context)
    {
        var rawColumns = (node.Get("columns") as JsonArray ?? new JsonArray()).OfType<JsonObject>().ToList();
        var columns = new List<TableColumn>(rawColumns.Count);
        var formats = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var col in rawColumns)
        {
            string key = A2UIJson.AsString(col["key"]) ?? string.Empty;
            string? format = A2UIJson.AsString(col["format"]);
            bool numeric = A2UIJson.AsBoolean(col["numeric"]) == true || format is not null;
            formats[key] = format;
            columns.Add(new TableColumn(A2UIJson.AsString(col["title"]) ?? key, key, AlignRight: numeric));
        }

        var rawRows = (node.Get("rows") as JsonArray ?? new JsonArray()).OfType<JsonObject>().Take(MaxChartPoints).ToList();
        var rows = new List<TableRow>(rawRows.Count);
        for (int i = 0; i < rawRows.Count; i++)
        {
            var r = rawRows[i];
            var cells = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var col in columns)
            {
                cells[col.Key] = FormatCell(r[col.Key], formats.GetValueOrDefault(col.Key));
            }
            rows.Add(new TableRow("row-" + i.ToString(CultureInfo.InvariantCulture), cells));
        }

        return new Table
        {
            Columns = columns,
            Rows = rows,
        };
    }

    private static string FormatCell(JsonNode? value, string? format)
    {
        if (format is not null && A2UIJson.TryGetDouble(value, out double d))
        {
            if (format.StartsWith("currency:", StringComparison.Ordinal))
            {
                return A2UICurrency.Format(d, format[9..], 0, grouping: true, CultureInfo.CurrentCulture);
            }

            return format switch
            {
                "percent" => d.ToString("0.#", CultureInfo.CurrentCulture) + "%",
                _ => d.ToString("N0", CultureInfo.CurrentCulture),
            };
        }

        return A2UIJson.ToDisplayString(value);
    }

    private static Node BuildTimeline(A2UINode node, A2UIBuildContext context)
    {
        var raw = (node.Get("items") as JsonArray ?? new JsonArray()).OfType<JsonObject>().ToList();
        var items = new List<TimelineItem>(raw.Count);
        foreach (var item in raw)
        {
            TimelineTone tone = A2UIJson.AsString(item["tone"]) switch
            {
                "accent" or "info" => TimelineTone.Accent,
                "success" => TimelineTone.Success,
                "warning" => TimelineTone.Warning,
                "danger" or "error" => TimelineTone.Danger,
                _ => TimelineTone.Default,
            };
            items.Add(new TimelineItem(
                Title: A2UIJson.ToDisplayString(item["title"]),
                Description: A2UIJson.AsString(item["description"]),
                Timestamp: A2UIJson.AsString(item["time"]) ?? A2UIJson.AsString(item["timestamp"]),
                Tone: tone));
        }

        return new Timeline { Items = items };
    }

    private static Node BuildStepper(A2UINode node, A2UIBuildContext context)
    {
        var raw = (node.Get("steps") as JsonArray ?? new JsonArray()).OfType<JsonObject>().ToList();
        var steps = new List<StepItem>(raw.Count);
        foreach (var step in raw)
        {
            steps.Add(new StepItem(
                Title: A2UIJson.ToDisplayString(step["title"]),
                Description: A2UIJson.AsString(step["description"])));
        }

        int current = Math.Max(0, (int)(node.GetNumber("current") ?? node.GetNumber("activeIndex") ?? 0));
        return new Stepper
        {
            Steps = steps,
            ActiveIndex = current,
            Vertical = node.GetString("orientation") == "vertical",
        };
    }

    private static Node BuildProgress(A2UINode node, A2UIBuildContext context)
    {
        double value = node.GetNumber("value") ?? 0;
        double max = node.GetNumber("max") ?? 100;
        if (max <= 0) max = 100;
        ProgressTone tone = node.GetString("tone") switch
        {
            "success" => ProgressTone.Success,
            "warning" => ProgressTone.Warning,
            "danger" => ProgressTone.Danger,
            _ => ProgressTone.Accent,
        };
        return new Progress
        {
            Value = Math.Clamp(value, 0, max),
            Max = max,
            Indeterminate = node.GetBoolean("indeterminate") == true,
            Tone = tone,
            Label = node.GetString("label"),
            ShowLabel = node.GetString("label") is not null || node.GetBoolean("showLabel") == true,
        };
    }

    private static Node BuildAlert(A2UINode node, A2UIBuildContext context)
    {
        AlertTone tone = node.GetString("tone") switch
        {
            "info" => AlertTone.Info,
            "success" => AlertTone.Success,
            "warning" => AlertTone.Warning,
            "danger" or "error" => AlertTone.Danger,
            _ => AlertTone.Neutral,
        };
        return new Alert
        {
            Tone = tone,
            Title = node.GetString("title"),
            Description = node.GetString("text") ?? node.GetString("description") ?? node.GetString("message"),
        };
    }

    private static Node BuildBadge(A2UINode node, A2UIBuildContext context)
    {
        BadgeVariant variant = node.GetString("tone") switch
        {
            "accent" => BadgeVariant.Accent,
            "success" => BadgeVariant.Success,
            "warning" => BadgeVariant.Warning,
            "danger" or "error" => BadgeVariant.Danger,
            "outline" => BadgeVariant.Outline,
            _ => BadgeVariant.Default,
        };
        return new Badge
        {
            Variant = variant,
            ShowDot = node.GetBoolean("dot") == true,
            Children = [new UIText(node.GetString("text") ?? node.GetString("label") ?? string.Empty)],
        };
    }

    private static Node BuildAvatar(A2UINode node, A2UIBuildContext context)
    {
        var uri = context.Renderer.Options.UrlPolicy.ResolveMedia(node.GetString("url"), context.Renderer.Options.BaseUri);
        return new Avatar
        {
            Name = node.GetString("name") ?? node.GetString("label"),
            Src = uri?.ToString(),
        };
    }

    private static Node BuildMarkdown(A2UINode node, A2UIBuildContext context)
    {
        return new Markdown
        {
            Text = node.GetString("text") ?? node.GetString("content") ?? string.Empty,
            IsPaced = false,
        };
    }

    private static Node BuildCodeBlock(A2UINode node, A2UIBuildContext context)
    {
        return new CodeBlock
        {
            Code = node.GetString("code") ?? string.Empty,
            Language = node.GetString("language"),
            FileName = node.GetString("title") ?? node.GetString("fileName"),
        };
    }

    private static Node BuildAccordion(A2UINode node, A2UIBuildContext context)
    {
        var raw = (node.Get("items") as JsonArray ?? new JsonArray()).OfType<JsonObject>().ToList();
        var childNodes = node.GetChildren("items");
        var items = new NodeList(raw.Count);
        for (int i = 0; i < raw.Count; i++)
        {
            string val = "acc-" + i.ToString(CultureInfo.InvariantCulture);
            string title = A2UIJson.ToDisplayString(raw[i]["title"]);
            string? subtitle = A2UIJson.AsString(raw[i]["subtitle"]);
            Node content = i < childNodes.Count ? context.BuildChild(childNodes[i]) : new Div();
            items.Add(new AccordionItem
            {
                Value = val,
                Title = title,
                Subtitle = subtitle,
                Children = [content],
            });
        }

        return new Accordion
        {
            Multiple = node.GetBoolean("multiple") == true,
            Children = items,
        };
    }

    private static Node BuildSwitch(A2UINode node, A2UIBuildContext context)
    {
        return new Switch
        {
            Checked = node.GetBoolean("value") == true,
            Label = node.GetString("label"),
            CheckedChanged = v => node.Write("value", JsonValue.Create(v)),
        };
    }

    private static Node BuildSegmentedControl(A2UINode node, A2UIBuildContext context)
    {
        var raw = (node.Get("options") as JsonArray ?? new JsonArray()).OfType<JsonObject>().ToList();
        var options = new List<SegmentedOption>(raw.Count);
        foreach (var opt in raw)
        {
            string val = A2UIJson.AsString(opt["value"]) ?? string.Empty;
            string label = A2UIJson.ToDisplayString(opt["label"]);
            if (string.IsNullOrEmpty(label)) label = val;
            options.Add(new SegmentedOption(val, label));
        }

        return new SegmentedControl
        {
            Options = options,
            Value = node.GetString("value"),
            ValueChanged = v => node.Write("value", JsonValue.Create(v)),
        };
    }

    private static Node BuildRating(A2UINode node, A2UIBuildContext context)
    {
        int max = Math.Clamp((int)(node.GetNumber("max") ?? 5), 1, 10);
        int value = Math.Clamp((int)Math.Round(node.GetNumber("value") ?? 0), 0, max);
        return new Rating
        {
            Max = max,
            Value = value,
            ReadOnly = node.GetBoolean("readOnly") == true,
            ValueChanged = v => node.Write("value", JsonValue.Create(v)),
        };
    }
}
