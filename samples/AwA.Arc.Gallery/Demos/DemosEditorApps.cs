using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.A2UI;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.RichTextEditor;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcRichTextEditor = AwA.Arc.RichTextEditor.RichTextEditor;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos;

internal static class DemosEditorApps
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("rich-text-editor", BuildRichTextEditorSpec);
        ComponentDemoRegistry.RegisterComponent("a2ui-surface", BuildA2UISurfaceSpec);
    }

    private static ComponentPageSpec BuildRichTextEditorSpec() => new(
        [
            new ComponentDemoSection(
                "WYSIWYG Canvas Rich Text Editor",
                "Direct-drawing Writing Surface with live inline formatting, floating selection toolbar, slash commands ('/'), left-gutter block handles, Monarch syntax-highlighted editable code blocks, resizable interactive tables, and live Markdown / HTML export.",
                toasts => new RichTextEditorGalleryDemo { Toasts = toasts },
                """
                new RichTextEditor
                {
                    Markdown = "# Release Notes\n\nBuilt with **AwAUI** and *Arc* tokens.",
                    ShowToolbar = true,
                    ShowFloatingToolbar = true,
                    ShowBlockHandles = true,
                    ShowStatusBar = true,
                    OnContentChanged = args => SyncExport(args.Markdown),
                };
                """,
                IsHero: true),
            new ComponentDemoSection(
                "Docs-style minimal surface (floating toolbar + slash commands)",
                "Hide the top toolbar for a clean Notion/Arc Docs surface: select text for the floating bubble bar, hover any block for the left-gutter handle, or type '/' and Markdown prefixes (# , - , [] , > , ```).",
                _ => new ArcRichTextEditor
                {
                    Class = "w-full max-w-[680px]",
                    ShowToolbar = false,
                    ShowStatusBar = false,
                    ShowFloatingToolbar = true,
                    ShowBlockHandles = true,
                    Placeholder = "Type '/' for commands, or start writing...",
                    Html =
                        "<h2>Launch checklist</h2>" +
                        "<p>Select text for <strong>bold</strong>, <u>underline</u>, <span style=\"color:#dc2626\">text color</span>, <mark>highlight</mark>, or x<sup>2</sup> and H<sub>2</sub>O.</p>" +
                        "<ul><li>Freeze the release branch</li><li>Write the announcement</li><li>Notify support</li></ul>" +
                        "<pre><code class=\"language-bash\">git tag v1.0.0 && git push --tags</code></pre>",
                },
                """
                new RichTextEditor
                {
                    ShowToolbar = false,
                    ShowStatusBar = false,
                    ShowFloatingToolbar = true,
                    ShowBlockHandles = true,
                    Html = "<h2>Launch checklist</h2><p>Select text for <strong>bold</strong> and <mark>highlight</mark>.</p>",
                };
                """),
            new ComponentDemoSection(
                "Read-only rendered document",
                "Set ReadOnly = true to display rich formatted documents, syntax-highlighted code blocks, and tables without editing chrome.",
                _ => new ArcRichTextEditor
                {
                    Class = "w-full max-w-[680px]",
                    ReadOnly = true,
                    ShowToolbar = false,
                    ShowStatusBar = true,
                    Markdown =
                        "### Architecture Summary\n\n" +
                        "All blocks render on a single `DrawingSurface` with **zero per-frame DOM rebuilds**, native IME, and immutable Undo/Redo.\n\n" +
                        "> Tip: Switch between light and dark themes in the top bar to see Arc semantic tokens adapt live.",
                },
                """
                new RichTextEditor { ReadOnly = true, Markdown = sampleMarkdown };
                """),
        ],
        [
            new("Document", "RichTextDocument?", "null", "Controlled or initial immutable structured document."),
            new("Markdown", "string?", "null", "Initial or synced Markdown document converted via RichTextMarkdownConverter."),
            new("Html", "string?", "null", "Initial or synced HTML document converted via RichTextHtmlConverter."),
            new("ReadOnly", "bool", "false", "Disables editing interactions and hides editing chrome."),
            new("ShowToolbar", "bool", "true", "Shows the top formatting, color, alignment, and block-type toolbar."),
            new("ShowFloatingToolbar", "bool", "true", "Shows the selection-anchored floating bubble formatting toolbar."),
            new("ShowBlockHandles", "bool", "true", "Shows the left-gutter hover handle for turning, reordering, or deleting blocks."),
            new("ShowStatusBar", "bool", "true", "Displays active block kind and tabular word/character/block counts."),
            new("OnContentChanged", "Action<RichTextContentChangedEventArgs>?", "null", "Raised on every document mutation for live Markdown/HTML preview sync."),
            new("Engine", "RichTextEditorEngine", "—", "Underlying headless editing engine with undo/redo, find/replace, clipboard, and table mutations."),
        ]);

    private static ComponentPageSpec BuildA2UISurfaceSpec() => new(
        [
            new ComponentDemoSection(
                "Agent-Driven A2UI v1.0 Surface & Live JSONL",
                "Switch between Dashboard, Approval Form, and Product Catalog A2UI v1.0 JSONL scenarios, edit the JSONL payload live, push streaming data updates and inspect outbound action envelopes.",
                toasts => new A2UIGalleryDemo { Toasts = toasts },
                """
                var renderer = new A2UIRenderer(new A2UIRendererOptions
                {
                    Catalogs = [A2UICatalogs.Basic, A2UICatalogs.Arc],
                });
                renderer.ProcessJsonl(stream);
                new A2UISurfaceView { Renderer = renderer, SurfaceId = "dash" };
                """,
                IsHero: true),
        ],
        [
            new("Renderer", "A2UIRenderer?", "null", "Protocol state machine processing createSurface, updateDataModel and updateComponents."),
            new("SurfaceId", "string?", "null", "Target surface identifier to mount."),
            new("ShowErrorPlaceholders", "bool", "false", "Renders diagnostic error strips for unknown or invalid components."),
        ]);
}

internal sealed partial class RichTextEditorGalleryDemo : Component
{
    private const string SampleMarkdown =
        "# AwA.Arc v1.0 Release Notes\n\n" +
        "Build native cross-platform rich documents with **bold**, *italic*, ~~strikethrough~~, `inline code`, and [AwAUI docs](https://awaui.com). Select any text to reveal the floating toolbar, or type `/` on an empty line.\n\n" +
        "> All editing mutations are immutable, undoable, and serialize cleanly to Markdown or sanitized HTML.\n\n" +
        "## Release Checklist\n\n" +
        "- [x] Direct-drawing WYSIWYG canvas with multi-block selection & caret\n" +
        "- [x] Live Monarch syntax highlighting inside editable code blocks\n" +
        "- [x] Interactive tables with direct cell editing & column resize\n" +
        "- [ ] Publish desktop & web live playground\n\n" +
        "```csharp\npublic static decimal ComputeArr(int seats, decimal unitPrice)\n{\n    return seats * unitPrice * 12m;\n}\n```\n\n" +
        "| Package | Capability | Runtime |\n" +
        "| --- | --- | --- |\n" +
        "| AwA.Arc.RichTextEditor | WYSIWYG Canvas & Converters | NativeAOT |\n" +
        "| AwA.Arc.DataGrid | Virtualized Spreadsheet | NativeAOT |\n" +
        "| AwA.Arc.Workflow | DAG Node Graph Canvas | NativeAOT |\n";

    private readonly State<string> _exportMode = new("editor");
    private readonly State<int> _docVersion = new(0);
    private ArcRichTextEditor? _editor;

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        _ = _docVersion.Value;
        _editor ??= new ArcRichTextEditor
        {
            Markdown = SampleMarkdown,
            ShowToolbar = true,
            ShowStatusBar = true,
            OnContentChanged = _ => _docVersion.Value = _docVersion.Peek() + 1,
        };

        string mode = _exportMode.Value;
        string liveExport = mode switch
        {
            "markdown" => RichTextMarkdownConverter.ToMarkdown(_editor.Engine.Document),
            "html" => RichTextHtmlConverter.ToHtml(_editor.Engine.Document),
            _ => string.Empty,
        };

        var bodyNodes = new NodeList { _editor };
        if (mode != "editor")
        {
            bodyNodes.Add(new CodeBlock
            {
                FileName = mode == "html" ? "document.html" : "document.md",
                Language = mode,
                Code = liveExport,
                ShowLineNumbers = true,
                ShowCopyButton = true,
            });
        }

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options =
                            [
                                new("editor", "Editor only"),
                                new("markdown", "Live Markdown"),
                                new("html", "Live HTML"),
                            ],
                            Value = mode,
                            ValueChanged = v => _exportMode.Value = v,
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Badge
                                {
                                    Variant = BadgeVariant.Secondary,
                                    Children = [new UIText($"{_editor.Engine.Blocks.Length} blocks")],
                                },
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Ghost,
                                    OnClick = _ =>
                                    {
                                        _editor.Engine.LoadDocument(RichTextMarkdownConverter.FromMarkdown(SampleMarkdown));
                                        _docVersion.Value = _docVersion.Peek() + 1;
                                        Toasts?.Show(new ToastOptions { Title = "Document reset", Description = "Restored sample release notes.", DurationMs = 1600 });
                                    },
                                    Children = [new UIText("Reset Sample")],
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = mode == "editor"
                        ? "flex w-full flex-col gap-3"
                        : "grid w-full grid-cols-1 xl:grid-cols-2 gap-3 items-start",
                    Children = bodyNodes,
                },
            ],
        };
    }
}

internal sealed partial class A2UIGalleryDemo : Component
{
    private readonly State<string> _scenario = new("dashboard");
    private readonly State<bool> _showEditor = new(false);
    private State<string>? _jsonlDraftField;
    private State<string> _jsonlDraft => _jsonlDraftField ??= new(string.Empty);
    private readonly State<int> _rev = new(0);
    private readonly State<string> _lastOutbound = new("Interact with the live A2UI v1.0 surface or switch JSONL scenarios above.");
    private A2UIRenderer? _renderer;
    private string _activeSurfaceId = string.Empty;
    private int _tick;

    public ToastStore? Toasts { get; set; }

    private void EnsureInitialized()
    {
        if (_renderer is not null) return;
        var (surfaceId, jsonl) = GetScenarioJsonl("dashboard");
        _activeSurfaceId = surfaceId;
        _jsonlDraftField = new(jsonl);
        _renderer = CreateRenderer();
        _renderer.ProcessJsonl(jsonl);
    }

    private A2UIRenderer CreateRenderer()
    {
        var r = new A2UIRenderer(new A2UIRendererOptions
        {
            Catalogs = [A2UICatalogs.Basic, A2UICatalogs.Arc],
            ValidationMode = A2UIValidationMode.Lenient,
        });
        r.Outbound += (_, e) =>
        {
            _lastOutbound.Value = $"Outbound action: {e.Envelope.ToJsonString()}";
            Toasts?.Show(new ToastOptions { Title = "A2UI Action Dispatched", Description = e.Envelope.ToJsonString(), Tone = ToastTone.Info, DurationMs = 2200 });
        };
        return r;
    }

    private static (string SurfaceId, string Jsonl) GetScenarioJsonl(string key)
    {
        string basic = A2UICatalogs.BasicCatalogId;
        string arc = A2UICatalogs.ArcCatalogId;

        return key switch
        {
            "form" => ("deploy_form", string.Join('\n',
            [
                """{"version":"1.0","createSurface":{"surfaceId":"deploy_form","catalogId":"__BASIC__"}}""".Replace("__BASIC__", basic, StringComparison.Ordinal),
                """{"version":"1.0","updateDataModel":{"surfaceId":"deploy_form","value":{"service":"checkout-api","owner":"ada@awaui.com","canary":true,"priority":4,"notes":"Rollout v2.14 with zero-downtime drain."}}}""",
                """{"version":"1.0","updateComponents":{"surfaceId":"deploy_form","components":[{"id":"root","component":"Column","children":["alert","form_card","submit_btn"]},{"id":"alert","@catalogId":"__ARC__","component":"Alert","tone":"warning","title":"Production Release Gate","text":"Agent prepared a canary deployment plan. Review fields and dispatch approval."},{"id":"form_card","component":"Card","child":"form_col"},{"id":"form_col","component":"Column","children":["svc","owner","notes","canary","prio"]},{"id":"svc","component":"TextField","label":"Target Service","value":{"@path":"/service"}},{"id":"owner","component":"TextField","label":"Release Owner","value":{"@path":"/owner"}},{"id":"notes","component":"TextField","label":"Change Summary","value":{"@path":"/notes"}},{"id":"canary","@catalogId":"__ARC__","component":"Switch","label":"Enable 10% canary traffic split","value":{"@path":"/canary"}},{"id":"prio","@catalogId":"__ARC__","component":"Rating","max":5,"value":{"@path":"/priority"}},{"id":"submit_lbl","component":"Text","text":"Approve & Trigger Rollout"},{"id":"submit_btn","component":"Button","variant":"primary","child":"submit_lbl","action":{"event":{"name":"approve_deploy","context":{"service":{"@path":"/service"},"owner":{"@path":"/owner"},"canary":{"@path":"/canary"}}}}}]}}""".Replace("__ARC__", arc, StringComparison.Ordinal),
            ])),
            "products" => ("catalog", string.Join('\n',
            [
                """{"version":"1.0","createSurface":{"surfaceId":"catalog","catalogId":"__BASIC__"}}""".Replace("__BASIC__", basic, StringComparison.Ordinal),
                """{"version":"1.0","updateDataModel":{"surfaceId":"catalog","value":{"selected":"Arc Pro","seats":25}}}""",
                """{"version":"1.0","updateComponents":{"surfaceId":"catalog","components":[{"id":"root","component":"Column","children":["hdr","cards_row","foot"]},{"id":"hdr","@catalogId":"__ARC__","component":"Markdown","text":"### Recommended Plans\nAgent compared your **team size** against active usage telemetry."},{"id":"cards_row","component":"Row","children":["card_a","card_b"]},{"id":"card_a","component":"Card","child":"col_a"},{"id":"col_a","component":"Column","children":["m_a","d_a","btn_a"]},{"id":"m_a","@catalogId":"__ARC__","component":"Metric","label":"Arc Team","value":29,"prefix":"$","change":"per seat / mo"},{"id":"d_a","component":"Text","text":"Core components, Charts, Markdown & Mobile controls."},{"id":"lbl_a","component":"Text","text":"Select Team"},{"id":"btn_a","component":"Button","variant":"secondary","child":"lbl_a","action":{"event":{"name":"select_plan","context":{"plan":"Arc Team"}}}},{"id":"card_b","component":"Card","child":"col_b"},{"id":"col_b","component":"Column","children":["m_b","d_b","btn_b"]},{"id":"m_b","@catalogId":"__ARC__","component":"Metric","label":"Arc Enterprise","value":79,"prefix":"$","change":"Full 40-package suite"},{"id":"d_b","component":"Text","text":"Includes Dock, Ribbon, Workflow, DataGrid, Terminal, PDF & 3D."},{"id":"lbl_b","component":"Text","text":"Select Enterprise"},{"id":"btn_b","component":"Button","variant":"primary","child":"lbl_b","action":{"event":{"name":"select_plan","context":{"plan":"Arc Enterprise"}}}},{"id":"foot","@catalogId":"__ARC__","component":"Alert","tone":"info","title":"A2UI Catalog Binding","text":"Clicking either plan button dispatches a typed outbound event with bound context."}]}}""".Replace("__ARC__", arc, StringComparison.Ordinal),
            ])),
            _ => ("dash", string.Join('\n',
            [
                """{"version":"1.0","createSurface":{"surfaceId":"dash","catalogId":"__BASIC__"}}""".Replace("__BASIC__", basic, StringComparison.Ordinal),
                """{"version":"1.0","updateDataModel":{"surfaceId":"dash","value":{"score":4,"enabled":true,"note":"Agent-synced Q4 forecast","months":["Jan","Feb","Mar","Apr","May"],"sales":[120,185,240,310,365]}}}""",
                """{"version":"1.0","updateComponents":{"surfaceId":"dash","components":[{"id":"root","component":"Column","children":["arc_alert","row_top","arc_bar","card_controls","btn"]},{"id":"arc_alert","@catalogId":"__ARC__","component":"Alert","tone":"success","title":"A2UI v1.0 Dashboard Live","text":"Bound to Basic + Arc catalogs with live JSON Pointer two-way updates."},{"id":"row_top","component":"Row","children":["arc_metric","arc_md"]},{"id":"arc_metric","@catalogId":"__ARC__","component":"Metric","label":"Monthly Revenue","value":36540,"prefix":"$","change":"+22.4%"},{"id":"arc_md","@catalogId":"__ARC__","component":"Markdown","text":"### Agent Summary\nAll **4 regions** are trending above Q4 forecast."},{"id":"arc_bar","@catalogId":"__ARC__","component":"BarChart","title":"Monthly Growth","labels":{"@path":"/months"},"values":{"@path":"/sales"}},{"id":"card_controls","component":"Card","child":"ctrl_col"},{"id":"ctrl_col","component":"Column","children":["input","arc_switch","arc_rating"]},{"id":"input","component":"TextField","label":"Release Note","value":{"@path":"/note"}},{"id":"arc_switch","@catalogId":"__ARC__","component":"Switch","label":"Auto-scale workers","value":{"@path":"/enabled"}},{"id":"arc_rating","@catalogId":"__ARC__","component":"Rating","max":5,"value":{"@path":"/score"}},{"id":"btn_lbl","component":"Text","text":"Dispatch Agent Action"},{"id":"btn","component":"Button","variant":"primary","child":"btn_lbl","action":{"event":{"name":"approve_plan","context":{"note":{"@path":"/note"},"score":{"@path":"/score"}}}}}]}}""".Replace("__ARC__", arc, StringComparison.Ordinal),
            ])),
        };
    }

    private void LoadScenario(string key)
    {
        var (surfaceId, jsonl) = GetScenarioJsonl(key);
        _activeSurfaceId = surfaceId;
        _jsonlDraft.Value = jsonl;
        ApplyJsonl(jsonl);
    }

    private void ApplyJsonl(string jsonl)
    {
        _renderer = CreateRenderer();
        _renderer.ProcessJsonl(jsonl);
        _rev.Value = _rev.Peek() + 1;
    }

    protected override Node Build()
    {
        EnsureInitialized();
        _ = _rev.Value;
        bool editorOpen = _showEditor.Value;

        var surfaceCard = new Div
        {
            Class = "w-full rounded-panel border border-border bg-surface p-4 shadow-resting",
            Children =
            [
                new A2UISurfaceView
                {
                    Renderer = _renderer,
                    SurfaceId = _activeSurfaceId,
                    ShowErrorPlaceholders = true,
                },
            ],
        };

        var mainNodes = new NodeList { surfaceCard };
        if (editorOpen)
        {
            mainNodes.Add(new Div
            {
                Class = "flex w-full flex-col gap-2 rounded-panel border border-border bg-surface p-3 shadow-resting",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText("Live A2UI v1.0 JSONL Stream") { Class = "text-xs font-semibold text-foreground" },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Primary,
                                OnClick = _ =>
                                {
                                    ApplyJsonl(_jsonlDraft.Peek());
                                    _lastOutbound.Value = "Applied edited JSONL stream to live A2UISurfaceView.";
                                },
                                Children = [new UIText("Apply JSONL")],
                            },
                        ],
                    },
                    new Textarea
                    {
                        Rows = 12,
                        Value = _jsonlDraft.Value,
                        ValueChanged = v => _jsonlDraft.Value = v,
                        Class = "font-mono text-xs leading-relaxed",
                    },
                ],
            });
        }

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options =
                            [
                                new("dashboard", "Dashboard"),
                                new("form", "Approval Form"),
                                new("products", "Product Catalog"),
                            ],
                            Value = _scenario.Value,
                            ValueChanged = v =>
                            {
                                _scenario.Value = v;
                                LoadScenario(v);
                                _lastOutbound.Value = $"Switched to A2UI scenario: {v}.";
                            },
                        },
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-2",
                            Children =
                            [
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Secondary,
                                    OnClick = _ =>
                                    {
                                        if (_activeSurfaceId != "dash")
                                        {
                                            _scenario.Value = "dashboard";
                                            LoadScenario("dashboard");
                                        }
                                        _tick++;
                                        int boost = _tick * 25;
                                        EnsureInitialized();
                                        _renderer!.Process(
                                            string.Create(
                                                CultureInfo.InvariantCulture,
                                                $"{{\"version\":\"1.0\",\"updateDataModel\":{{\"surfaceId\":\"dash\",\"value\":{{\"score\":5,\"enabled\":true,\"note\":\"Stream update #{_tick}\",\"months\":[\"Jan\",\"Feb\",\"Mar\",\"Apr\",\"May\"],\"sales\":[{120 + boost},{185 + boost},{240 + boost},{310 + boost},{365 + boost}]}}}}}}"));
                                        _rev.Value++;
                                        Toasts?.Show(new ToastOptions { Title = "Streamed JSONL patch", Description = $"Dashboard tick #{_tick}", Tone = ToastTone.Info, DurationMs = 1600 });
                                    },
                                    Children = [new UIText("Stream Data Patch")],
                                },
                                new Switch
                                {
                                    Checked = editorOpen,
                                    CheckedChanged = v => _showEditor.Value = v,
                                    Label = "Edit JSONL",
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = editorOpen
                        ? "grid w-full grid-cols-1 xl:grid-cols-2 gap-3 items-start"
                        : "flex w-full flex-col",
                    Children = mainNodes,
                },
                new UIText(_lastOutbound.Value) { Class = "font-mono text-xs text-muted break-all" },
            ],
        };
    }
}
