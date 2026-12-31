using System.Text.Json.Nodes;
using AwA.Arc.A2UI;
using AwAUI;

namespace AwA.Arc.MediaAndProtocol.Tests;

[Collection("MediaAndProtocolTheme")]
public sealed class A2UITests
{
    [Fact]
    public void Catalogs_LoadOfficialBasicAndArcSchemas()
    {
        var basic = A2UICatalogs.Basic;
        var arc = A2UICatalogs.Arc;

        Assert.Equal(A2UICatalogs.BasicCatalogId, basic.Id);
        Assert.Equal(A2UICatalogs.ArcCatalogId, arc.Id);
        Assert.True(basic.Components.Count >= 18);
        Assert.True(basic.Functions.Count >= 14);
        Assert.True(arc.Components.Count >= 18);
        Assert.Contains("Text", basic.Components.Keys);
        Assert.Contains("Button", basic.Components.Keys);
        Assert.Contains("BarChart", arc.Components.Keys);
        Assert.Contains("Markdown", arc.Components.Keys);
    }

    [Fact]
    public void Renderer_ProcessesMessages_EvaluatesBindingsAndDispatchesActions()
    {
        var renderer = new A2UIRenderer(new A2UIRendererOptions
        {
            Catalogs = [A2UICatalogs.Basic, A2UICatalogs.Arc],
        });

        var outbound = new List<string>();
        renderer.Outbound += (_, e) => outbound.Add(e.Envelope.ToJsonString());

        string stream = string.Join('\n',
            """{"version":"1.0","createSurface":{"surfaceId":"main","catalogId":"__BASIC__"}}""".Replace("__BASIC__", A2UICatalogs.BasicCatalogId, StringComparison.Ordinal),
            """{"version":"1.0","updateDataModel":{"surfaceId":"main","value":{"user":{"name":"Ada"},"count":42,"accepted":true}}}""",
            """{"version":"1.0","updateComponents":{"surfaceId":"main","components":[{"id":"root","component":"Column","children":["greeting","chk","btn"]},{"id":"greeting","component":"Text","text":{"@call":"formatString","args":{"value":"Hello ${/user/name}, count=${/count}"}}},{"id":"chk","component":"CheckBox","label":"Accept","value":{"@path":"/accepted"}},{"id":"btn_lbl","component":"Text","text":"Submit"},{"id":"btn","component":"Button","variant":"primary","child":"btn_lbl","action":{"event":{"name":"submit","context":{"who":{"@path":"/user/name"}}}}}]}}""");

        Assert.Equal(0, renderer.ProcessJsonl(stream));

        var surface = renderer.GetSurface("main");
        Assert.NotNull(surface);
        Assert.NotNull(surface!.Root);
        Assert.Equal("Column", surface.Root!.Type);

        var children = surface.Root.GetChildren();
        Assert.Equal(3, children.Count);
        Assert.Equal("Hello Ada, count=42", children[0].GetString("text"));
        Assert.True(children[1].GetBoolean("value"));

        // Two-way write updates data model
        Assert.True(children[1].Write("value", JsonValue.Create(false)));
        Assert.False(children[1].GetBoolean("value"));

        // Dispatch action emits outbound user action envelope
        Assert.True(children[2].InvokeAction());
        Assert.Single(outbound);
        Assert.Contains("submit", outbound[0], StringComparison.Ordinal);
        Assert.Contains("Ada", outbound[0], StringComparison.Ordinal);

        // Delete surface cleans up
        Assert.True(renderer.Process("""{"version":"1.0","deleteSurface":{"surfaceId":"main"}}"""));
        Assert.Null(renderer.GetSurface("main"));
    }

    [Fact]
    public void InlineMarkdown_ParsesHeadingBoldItalicAndCode()
    {
        var parsed = A2UIInlineMarkdown.Parse("## Hello **world** and *Arc* `code`");
        Assert.Equal(2, parsed.HeadingLevel);
        Assert.Contains(parsed.Segments, s => s.Bold && s.Text == "world");
        Assert.Contains(parsed.Segments, s => s.Italic && s.Text == "Arc");
        Assert.Contains(parsed.Segments, s => s.Code && s.Text == "code");
    }

    [Fact]
    public void SurfaceView_HeadlessRendersBasicAndArcCatalogComponents()
    {
        var renderer = new A2UIRenderer(new A2UIRendererOptions
        {
            Catalogs = [A2UICatalogs.Basic, A2UICatalogs.Arc],
            ValidationMode = A2UIValidationMode.Lenient,
        });

        var errors = new List<string>();
        renderer.ErrorReported += (_, e) => errors.Add(e.Error.Message);

        Assert.True(renderer.Process($$$"""{"version":"1.0","createSurface":{"surfaceId":"dash","catalogId":"{{{A2UICatalogs.BasicCatalogId}}}"}}"""));
        Assert.True(renderer.Process("""
        {"version":"1.0","updateDataModel":{"surfaceId":"dash","value":{
          "score": 4,
          "enabled": true,
          "note": "Initial note",
          "months": ["Jan","Feb","Mar"],
          "sales": [120, 185, 240]
        }}}
        """));
        bool ok = renderer.Process($$$"""
        {"version":"1.0","updateComponents":{"surfaceId":"dash","components":[
          {"id":"root","component":"Column","children":["card","arc_metric","arc_bar","arc_md","arc_alert","arc_switch","arc_rating","unknown_box"]},
          {"id":"card","component":"Card","child":"row"},
          {"id":"row","component":"Row","children":["title","input","slider"]},
          {"id":"title","component":"Text","text":"# Dashboard **Live**"},
          {"id":"input","component":"TextField","label":"Note","value":{"@path":"/note"}},
          {"id":"slider","component":"Slider","label":"Target","min":0,"max":100,"value":65},
          {"id":"arc_metric","@catalogId":"{{{A2UICatalogs.ArcCatalogId}}}","component":"Metric","label":"MRR","value":12400,"prefix":"$","change":"+14%"},
          {"id":"arc_bar","@catalogId":"{{{A2UICatalogs.ArcCatalogId}}}","component":"BarChart","title":"Revenue","labels":{"@path":"/months"},"values":{"@path":"/sales"}},
          {"id":"arc_md","@catalogId":"{{{A2UICatalogs.ArcCatalogId}}}","component":"Markdown","text":"### Summary\nAll **systems** nominal."},
          {"id":"arc_alert","@catalogId":"{{{A2UICatalogs.ArcCatalogId}}}","component":"Alert","tone":"success","title":"Healthy","text":"All regions green"},
          {"id":"arc_switch","@catalogId":"{{{A2UICatalogs.ArcCatalogId}}}","component":"Switch","label":"Auto-scale","value":{"@path":"/enabled"}},
          {"id":"arc_rating","@catalogId":"{{{A2UICatalogs.ArcCatalogId}}}","component":"Rating","max":5,"value":{"@path":"/score"}},
          {"id":"unknown_box","component":"NonExistentWidget"}
        ]}}
        """);
        Assert.True(ok, string.Join(" | ", errors));

        using var host = new MediaProtocolHost(1024f, 900f);
        host.Mount(new A2UISurfaceView
        {
            Renderer = renderer,
            SurfaceId = "dash",
            ShowErrorPlaceholders = true,
        });

        Assert.NotNull(host.FindBySlot("a2ui-surface"));
        Assert.NotNull(host.FindBySlot("a2ui-error-strip"));
        Assert.True(host.FindAllBySlot("a2ui-node").Count >= 10);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp, Color.White) > 5000);
    }

    [Fact]
    public void Metric_PassesPrefixAndSuffixSeparately_AndNeverOverflowsNarrowRow()
    {
        var renderer = new A2UIRenderer(new A2UIRendererOptions
        {
            Catalogs = [A2UICatalogs.Basic, A2UICatalogs.Arc],
            ValidationMode = A2UIValidationMode.Lenient,
        });

        Assert.True(renderer.Process($$$"""{"version":"1.0","createSurface":{"surfaceId":"narrow","catalogId":"{{{A2UICatalogs.BasicCatalogId}}}"}}"""));
        Assert.True(renderer.Process($$$"""
        {"version":"1.0","updateComponents":{"surfaceId":"narrow","components":[
          {"id":"root","component":"Card","child":"body"},
          {"id":"body","component":"Column","children":["metricsRow"]},
          {"id":"metricsRow","component":"Row","children":["mSteps","mScore"]},
          {"id":"mSteps","@catalogId":"{{{A2UICatalogs.ArcCatalogId}}}","component":"Metric","label":"步骤数","value":3,"weight":1},
          {"id":"mScore","@catalogId":"{{{A2UICatalogs.ArcCatalogId}}}","component":"Metric","label":"质量分","value":100,"suffix":"/100","weight":1}
        ]}}
        """));

        using var host = new MediaProtocolHost(310f, 240f);
        host.Mount(new AwAUI.UI.Div
        {
            Class = "w-full p-2 bg-white",
            Children =
            [
                new A2UISurfaceView
                {
                    Renderer = renderer,
                    SurfaceId = "narrow",
                },
            ],
        });

        var cards = host.FindAllBySlot("arc-metric-card");
        Assert.Equal(2, cards.Count);

        var suffix = host.FindBySlot("arc-metric-suffix");
        Assert.NotNull(suffix);
        Assert.Equal("/100", suffix!.TextContent);

        var values = host.FindAllBySlot("arc-metric-value");
        Assert.Equal(2, values.Count);
        Assert.Equal("100/100", values[1].TextContent);
        Assert.True(suffix.ComputedStyle!.FontSize < values[1].ComputedStyle!.FontSize);

        var scoreCardRect = cards[1].BoundingRect;
        var scoreValueRect = values[1].BoundingRect;
        Assert.True(scoreValueRect.Right <= scoreCardRect.Right + 0.5f,
            $"Expected score value right ({scoreValueRect.Right}) <= card right ({scoreCardRect.Right}).");
    }

    [Theory]
    [InlineData("/newList/10001")]
    [InlineData("/a/0/10001")]
    [InlineData("/items/1/a/10001")]
    public void FailedWrite_DoesNotCreateContainersOrNotify(string path)
    {
        using var model = new A2UIDataModel(JsonNode.Parse("""{"items":[],"scalar":3}"""));
        var before = model.Get("/");
        int changes = 0;
        model.Changed += _ => changes++;
        Assert.Throws<A2UIException>(() => model.Set(path, 1));
        Assert.Throws<A2UIException>(() => model.Set("/scalar/text", null));
        Assert.True(JsonNode.DeepEquals(before, model.Get("/")));
        Assert.Equal(0, model.Version);
        Assert.Equal(0, changes);
        model.Set("/items/1/a/0", 1);
        Assert.Equal(1, changes);
        Assert.Equal(1, model.Get("/items/1/a/0")!.GetValue<int>());
    }

    [Fact]
    public void ObjectTemplate_DeletingFirstKeyRefreshesIndices()
    {
        var renderer = new A2UIRenderer(new A2UIRendererOptions { Catalogs = [A2UICatalogs.Basic] });
        Assert.True(renderer.Process("""{"version":"1.0","createSurface":{"surfaceId":"main","catalogId":"BASIC"}}"""
            .Replace("BASIC", A2UICatalogs.BasicCatalogId, StringComparison.Ordinal)));
        Assert.True(renderer.Process("""{"version":"1.0","updateDataModel":{"surfaceId":"main","value":{"items":{"a":"A","b":"B","c":"C"}}}}"""));
        Assert.True(renderer.Process("""
            {"version":"1.0","updateComponents":{"surfaceId":"main","components":[
              {"id":"root","component":"Column","children":{"componentId":"item","path":"/items"}},
              {"id":"item","component":"Text","text":{"@call":"formatString","args":{"value":"${@index()}"}}}
            ]}}
            """));
        var root = renderer.GetSurface("main")!.Root!;
        string[] Indices() => root.GetChildren().Select(c => c.GetString("text")!).ToArray();
        Assert.Equal(["0", "1", "2"], Indices());
        Assert.True(renderer.Process("""{"version":"1.0","updateDataModel":{"surfaceId":"main","path":"/items/a","value":null}}"""));
        Assert.Equal(["0", "1"], Indices());
    }

    [Theory]
    [InlineData("Infinity", "min", false)]
    [InlineData("-Infinity", "max", false)]
    [InlineData("1e400", "min", false)]
    [InlineData("1e30", "min", true)]
    public void Numeric_RequiresFiniteInput(string value, string bound, bool valid)
    {
        var numeric = A2UICatalogs.Basic.Functions["numeric"].Implementation!;
        var result = numeric(null!, new Dictionary<string, JsonNode?> { ["value"] = value, [bound] = 0 });
        Assert.Equal(valid, result!["valid"]!.GetValue<bool>());
    }
}
