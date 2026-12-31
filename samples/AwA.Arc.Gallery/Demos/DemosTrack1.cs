using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    private enum Track1Priority
    {
        Low,
        Medium,
        High,
        Urgent,
    }

    [Flags]
    private enum Track1DemoPermissions
    {
        None = 0,
        Read = 1,
        Write = 2,
        Export = 4,
        Admin = 8,
        All = Read | Write | Export | Admin,
    }

    private static readonly PlaygroundChoice[] s_fieldPlacementChoices =
    [
        new("Top", "Top"),
        new("Left", "Left"),
    ];

    private static readonly PlaygroundChoice[] s_fieldVariantChoices =
    [
        new("Outline", "Outline"),
        new("Ghost", "Ghost"),
    ];

    private static readonly PlaygroundChoice[] s_toggleGroupModeChoices =
    [
        new("Single", "Single"),
        new("Multiple", "Multiple"),
    ];

    private static readonly PlaygroundChoice[] s_dateRangeMonthsChoices =
    [
        new("Auto", "Auto"),
        new("One", "One"),
        new("Two", "Two"),
    ];

    private static readonly PlaygroundChoice[] s_clockFormatChoices =
    [
        new("TwelveHour", "12-hour"),
        new("TwentyFourHour", "24-hour"),
        new("Auto", "Auto"),
    ];

    private static readonly PlaygroundChoice[] s_timePrecisionChoices =
    [
        new("Minute", "Minute"),
        new("Second", "Second"),
    ];

    private static readonly PlaygroundChoice[] s_minuteStepChoices =
    [
        new("5", "5 min"),
        new("15", "15 min"),
        new("30", "30 min"),
    ];

    private static readonly PlaygroundChoice[] s_cascaderTriggerChoices =
    [
        new("Click", "Click"),
        new("Hover", "Hover"),
    ];

    private static readonly PlaygroundChoice[] s_currencyChoices =
    [
        new("USD", "USD ($)"),
        new("EUR", "EUR (€)"),
        new("GBP", "GBP (£)"),
        new("JPY", "JPY (¥)"),
        new("CNY", "CNY (¥)"),
    ];

    private static readonly PlaygroundChoice[] s_phoneCountryChoices =
    [
        new("US", "United States (+1)"),
        new("GB", "United Kingdom (+44)"),
        new("JP", "Japan (+81)"),
        new("CN", "China (+86)"),
        new("DE", "Germany (+49)"),
    ];

    private static readonly SelectOption[] s_track1SkillOptions =
    [
        new("csharp", "C# / .NET", "Runtime & compilers"),
        new("ts", "TypeScript", "Frontend & SDKs"),
        new("rust", "Rust", "Systems & Wasm"),
        new("go", "Go", "Services & CLI"),
        new("swift", "Swift", "Apple platforms"),
        new("sql", "PostgreSQL", "Storage & analytics"),
        new("glsl", "WGSL / Metal", "GPU shaders"),
    ];

    private static readonly TreeSelectNode[] s_track1OrgTree =
    [
        new("eng", "Engineering", ArcIcons.Folder, Children:
        [
            new("platform", "Platform Core", ArcIcons.Cpu, Children:
            [
                new("layout", "Layout Engine", ArcIcons.LayoutGrid),
                new("renderer", "GPU Renderer", ArcIcons.Sparkles),
                new("text", "Text & IME", ArcIcons.FileText),
            ]),
            new("apps", "Client Apps", ArcIcons.Monitor, Children:
            [
                new("web", "Web Studio", ArcIcons.Globe),
                new("desktop", "Desktop Shell", ArcIcons.Monitor),
                new("mobile", "Mobile SDK", ArcIcons.Smartphone),
            ]),
        ]),
        new("design", "Design Systems", ArcIcons.Palette, Children:
        [
            new("tokens", "OKLCH Tokens", ArcIcons.Palette),
            new("motion", "Spring Physics", ArcIcons.Activity),
        ]),
        new("security", "Security & Trust", ArcIcons.ShieldCheck),
    ];

    private static readonly CascaderOption[] s_track1RegionsTree =
    [
        new("na", "North America", Children:
        [
            new("us", "United States", Children:
            [
                new("us-west-2", "Oregon (us-west-2)"),
                new("us-east-1", "Virginia (us-east-1)"),
                new("us-central-1", "Iowa (us-central-1)"),
            ]),
            new("ca", "Canada", Children:
            [
                new("ca-central-1", "Montreal (ca-central-1)"),
            ]),
        ]),
        new("eu", "Europe", Children:
        [
            new("de", "Germany", Children:
            [
                new("eu-central-1", "Frankfurt (eu-central-1)"),
            ]),
            new("ch", "Switzerland", Children:
            [
                new("eu-zurich", "Zurich (eu-zurich-1)"),
                new("eu-geneva", "Geneva (eu-geneva-1)"),
            ]),
        ]),
        new("apac", "Asia-Pacific", Children:
        [
            new("jp", "Japan", Children:
            [
                new("ap-tokyo", "Tokyo (ap-northeast-1)"),
                new("ap-osaka", "Osaka (ap-northeast-3)"),
            ]),
            new("sg", "Singapore", Children:
            [
                new("ap-sg", "Singapore (ap-southeast-1)"),
            ]),
        ]),
    ];

    private static readonly TransferBoxItem[] s_track1WorkspaceModules =
    [
        new("sso", "SAML & OIDC SSO", "Enterprise identity provider federation"),
        new("telemetry", "Real-time Telemetry", "Streaming metrics and trace ingestion"),
        new("webhooks", "Outbound Webhooks", "Signed HTTP event deliveries with retries"),
        new("audit", "Compliance Audit Log", "Immutable 365-day activity export"),
        new("rbac", "Fine-grained RBAC", "Custom workspace roles and branch rules"),
        new("scim", "SCIM Provisioning", "Automated directory user & group sync"),
        new("kms", "Customer-managed KMS", "Bring-your-own encryption keys"),
    ];

    private static readonly ExpandingSearchItem[] s_track1ConsoleItems =
    [
        new("q3-report", "Quarterly architecture review", "Doc · Edited 2 hours ago", "Docs", ArcIcons.FileText, ["report", "review"]),
        new("roadmap", "Roadmap 2026", "Doc · Ada Lovelace", "Docs", ArcIcons.FileText, ["plan", "milestones"]),
        new("tokens-guide", "OKLCH design tokens", "Doc · 18 swatches", "Docs", ArcIcons.Palette, ["color", "theme"]),
        new("atlas-ui", "Atlas component redesign", "Project · 12 open tasks", "Projects", ArcIcons.Folder, ["arc", "gallery"]),
        new("billing-v2", "Billing migration v2", "Project · In review", "Projects", ArcIcons.Folder, ["invoices", "payments"]),
        new("revenue-dash", "Revenue & retention", "Dashboard · Updated daily", "Dashboards", ArcIcons.ChartBar, ["arr", "mrr"]),
        new("latency-dash", "Edge P99 latency", "Dashboard · Live 5s", "Dashboards", ArcIcons.Activity, ["perf", "sla"]),
        new("release-train", "Release train 2.4", "Pipeline · Passing", "Pipelines", ArcIcons.Sparkles, ["ci", "deploy"]),
    ];

    private static readonly MentionPerson[] s_track1People =
    [
        new("u-maya", "Maya Chen", "Design Lead"),
        new("u-alex", "Alex Rivera", "Staff Engineer"),
        new("u-priya", "Priya Nair", "Release Manager"),
        new("u-jonas", "Jonas Lind", "Platform SRE"),
        new("u-hana", "Hana Sato", "Product Manager"),
    ];

    private static readonly MentionChannel[] s_track1Channels =
    [
        new("c-arc", "arc-design", "Design system & token updates"),
        new("c-releases", "releases", "Production ship log & cutovers"),
        new("c-incidents", "incidents", "Live triage & postmortems"),
        new("c-perf", "perf-lab", "Benchmarks and frame budgets"),
    ];

    static partial void RegisterTrack1(Dictionary<string, ComponentPageSpec> map)
    {
        RegisterTrack1FieldsAndSearch(map);
        RegisterTrack1TogglesAndPickers(map);
        RegisterTrack1SelectsAndTransfer(map);
        RegisterTrack1SpecialInputs(map);
    }

    // -------------------------------------------------------------------------
    // 1. Field, SearchBox, ExpandingSearch
    // -------------------------------------------------------------------------

    private static void RegisterTrack1FieldsAndSearch(Dictionary<string, ComponentPageSpec> map)
    {
        var fieldPlayground = new ComponentPlaygroundSpec(
            "Field",
            [
                new PlaygroundKnob("Label", PlaygroundKnobKind.Text, "Workspace slug", Group: "Content", Presets: ["Workspace slug", "Billing email", "Repository name"]),
                new PlaygroundKnob("Description", PlaygroundKnobKind.Text, "Used in your team's public URL.", Group: "Content", Presets: ["Used in your team's public URL.", "Shown on invoices."]),
                new PlaygroundKnob("LabelPlacement", PlaygroundKnobKind.Choice, "Top", Group: "Layout", Choices: s_fieldPlacementChoices),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("Required", PlaygroundKnobKind.Switch, true, Group: "State"),
                new PlaygroundKnob("Invalid", PlaygroundKnobKind.Switch, false, Group: "State"),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
            ],
            (values, _) =>
            {
                string label = GetKnobString(values, "Label", "Workspace slug");
                string desc = GetKnobString(values, "Description", "Used in your team's public URL.");
                bool isLeft = GetKnobString(values, "LabelPlacement", "Top") == "Left";
                var size = ParseControlSize(GetKnobString(values, "Size", "Medium"));
                bool required = GetKnobBool(values, "Required", true);
                bool invalid = GetKnobBool(values, "Invalid", false);
                bool disabled = GetKnobBool(values, "Disabled", false);

                return new Div
                {
                    Class = "w-full max-w-[440px]",
                    Children =
                    [
                        new Field
                        {
                            Label = label,
                            Description = invalid ? null : desc,
                            ErrorMessage = invalid ? "Only lowercase letters, digits, and hyphens are allowed." : null,
                            LabelPlacement = isLeft ? FieldLabelPlacement.Left : FieldLabelPlacement.Top,
                            LabelWidth = isLeft ? 132 : null,
                            Size = size,
                            Required = required,
                            Invalid = invalid,
                            Children =
                            [
                                new FieldFrame
                                {
                                    Size = size,
                                    Invalid = invalid,
                                    Disabled = disabled,
                                    Prefix = new Span("https://") { Class = "text-xs text-muted select-none" },
                                    Suffix = new Span(".awaui.dev") { Class = "text-xs text-muted select-none" },
                                    Children =
                                    [
                                        new AwAUI.UI.Input
                                        {
                                            Placeholder = "studio-core",
                                            Disabled = disabled,
                                            Class = "h-full w-full border-0 bg-transparent text-sm text-foreground outline-none",
                                        },
                                    ],
                                },
                            ],
                        },
                    ],
                };
            },
            values =>
            {
                var attrs = new List<(string, string)>
                {
                    ("Label", GetKnobString(values, "Label", "Workspace slug")),
                };
                if (GetKnobString(values, "LabelPlacement", "Top") == "Left") attrs.Add(("LabelPlacement", "FieldLabelPlacement.Left"));
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") attrs.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Required", true)) attrs.Add(("Required", "true"));
                if (GetKnobBool(values, "Invalid", false)) attrs.Add(("ErrorMessage", "Only lowercase letters, digits, and hyphens are allowed."));
                else attrs.Add(("Description", GetKnobString(values, "Description", "Used in your team's public URL.")));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("Field", attrs, innerBlock: "<FieldFrame Prefix=\"https://\" Suffix=\".awaui.dev\">\n    <Input Placeholder=\"studio-core\" />\n</FieldFrame>");
            },
            values =>
            {
                var props = new List<(string, string)>
                {
                    ("Label", "\"" + EscapeCSharp(GetKnobString(values, "Label", "Workspace slug")) + "\""),
                };
                if (GetKnobString(values, "LabelPlacement", "Top") == "Left") props.Add(("LabelPlacement", "FieldLabelPlacement.Left"));
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") props.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Required", true)) props.Add(("Required", "true"));
                if (GetKnobBool(values, "Invalid", false)) props.Add(("ErrorMessage", "\"Only lowercase letters, digits, and hyphens are allowed.\""));
                else props.Add(("Description", "\"" + EscapeCSharp(GetKnobString(values, "Description", "Used in your team's public URL.")) + "\""));
                return FormatCSharpInitializer("Field", props);
            });

        map["field"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Arc Field and FieldFrame pair an accessible label, required marker, prefix/suffix frame slots, helper copy, and validation alerts.",
                    _ => new Field
                    {
                        Label = "Workspace slug",
                        Description = "Used in your team's public URL.",
                        Required = true,
                        Children =
                        [
                            new FieldFrame
                            {
                                Prefix = new Span("https://") { Class = "text-xs text-muted" },
                                Suffix = new Span(".awaui.dev") { Class = "text-xs text-muted" },
                                Children = [new AwAUI.UI.Input { Placeholder = "studio-core", Class = "h-full w-full border-0 bg-transparent text-sm text-foreground outline-none" }],
                            },
                        ],
                    },
                    """
                    new Field
                    {
                        Label = "Workspace slug",
                        Required = true,
                        Description = "Used in your team's public URL.",
                        Children =
                        [
                            new FieldFrame
                            {
                                Prefix = new Span("https://"),
                                Suffix = new Span(".awaui.dev"),
                                Children = [new AwAUI.UI.Input { Placeholder = "studio-core" }],
                            },
                        ],
                    };
                    """,
                    IsHero: true,
                    Playground: fieldPlayground),
                new ComponentDemoSection(
                    "Horizontal label alignment",
                    "Set LabelPlacement to Left with a shared LabelWidth for compact inspector and settings forms.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-[460px] flex-col gap-3 rounded-panel border border-border-subtle bg-surface p-4",
                        Children =
                        [
                            new Field
                            {
                                Label = "Organization",
                                LabelPlacement = FieldLabelPlacement.Left,
                                LabelWidth = 116,
                                Required = true,
                                Children = [new ArcInput { Value = "Arc Labs Inc." }],
                            },
                            new Field
                            {
                                Label = "Billing email",
                                LabelPlacement = FieldLabelPlacement.Left,
                                LabelWidth = 116,
                                Description = "Invoices and receipts go here.",
                                Children = [new ArcInput { Value = "finance@arclabs.dev" }],
                            },
                            new Field
                            {
                                Label = "Webhook URL",
                                LabelPlacement = FieldLabelPlacement.Left,
                                LabelWidth = 116,
                                ErrorMessage = "URL must start with https://",
                                Children = [new ArcInput { Value = "http://hooks.local", Invalid = true }],
                            },
                        ],
                    },
                    """
                    new Field
                    {
                        Label = "Billing email",
                        LabelPlacement = FieldLabelPlacement.Left,
                        LabelWidth = 116,
                        Description = "Invoices and receipts go here.",
                        Children = [new Input { DefaultValue = "finance@arclabs.dev" }],
                    };
                    """),
                new ComponentDemoSection(
                    "FieldFrame variants, sizes & states",
                    "FieldFrame supports Outline and Ghost variants, Small/Medium/Large heights, ReadOnly, Invalid, and Disabled styling.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[520px] grid-cols-1 sm:grid-cols-2 gap-3",
                        Children =
                        [
                            new Field
                            {
                                Label = "Outline · Small",
                                Size = ControlSize.Small,
                                Children =
                                [
                                    new FieldFrame
                                    {
                                        Size = ControlSize.Small,
                                        Prefix = BatchAGlyph(ArcIcons.Globe, "size-3.5 text-muted"),
                                        Children = [new AwAUI.UI.Input { Value = "awaui.com", Class = "h-full w-full border-0 bg-transparent text-xs text-foreground outline-none" }],
                                    },
                                ],
                            },
                            new Field
                            {
                                Label = "Ghost · Medium",
                                Children =
                                [
                                    new FieldFrame
                                    {
                                        Variant = FieldVariant.Ghost,
                                        Prefix = BatchAGlyph(ArcIcons.Tag, "size-3.5 text-muted"),
                                        Children = [new AwAUI.UI.Input { Value = "v2.4-release", Class = "h-full w-full border-0 bg-transparent text-sm text-foreground outline-none" }],
                                    },
                                ],
                            },
                            new Field
                            {
                                Label = "Read-only key",
                                Children =
                                [
                                    new FieldFrame
                                    {
                                        ReadOnly = true,
                                        Suffix = new Span("LIVE") { Class = "text-[11px] font-semibold text-accent" },
                                        Children = [new AwAUI.UI.Input { Value = "arc_live_98f2e4", ReadOnly = true, Class = "h-full w-full border-0 bg-transparent font-mono text-xs text-secondary outline-none" }],
                                    },
                                ],
                            },
                            new Field
                            {
                                Label = "Disabled",
                                Children =
                                [
                                    new FieldFrame
                                    {
                                        Disabled = true,
                                        Children = [new AwAUI.UI.Input { Value = "Locked by org policy", Disabled = true, Class = "h-full w-full border-0 bg-transparent text-sm text-muted outline-none" }],
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new FieldFrame
                    {
                        Variant = FieldVariant.Ghost,
                        Size = ControlSize.Medium,
                        ReadOnly = true,
                        Children = [new AwAUI.UI.Input { DefaultValue = "arc_live_98f2e4", ReadOnly = true }],
                    };
                    """),
            ],
            [
                new("Label", "string?", "null", "Visible label (and accessible name) for the field."),
                new("LabelPlacement", "FieldLabelPlacement", "Top", "Top or Left column label layout."),
                new("LabelWidth", "double?", "null", "Fixed label column width in px when LabelPlacement is Left."),
                new("Description", "string?", "null", "Helper text shown below the editor."),
                new("ErrorMessage", "string?", "null", "Error copy; non-empty implies Invalid."),
                new("Required", "bool", "false", "Shows a required indicator next to the label."),
                new("Size", "ControlSize", "Medium", "Control sizing for Field and FieldFrame."),
            ],
            Guidance: "Use Field to provide consistent spacing, required indicators, descriptions, and validation alerts around any custom editor. Wrap bare inputs inside FieldFrame when you need leading/trailing affixes.");

        var searchBoxPlayground = new ComponentPlaygroundSpec(
            "SearchBox",
            [
                new PlaygroundKnob("Placeholder", PlaygroundKnobKind.Text, "Search files, commands or people...", Group: "Content", Presets: ["Search files, commands or people...", "Filter workspace..."]),
                new PlaygroundKnob("ShortcutHint", PlaygroundKnobKind.Text, "⌘K", Group: "Content", Presets: ["⌘K", "/", "Ctrl+P"]),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("OpenOnFocus", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("OpenOnInput", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
            ],
            (values, toasts) => new Track1SearchBoxLiveDemo
            {
                Placeholder = GetKnobString(values, "Placeholder", "Search files, commands or people..."),
                ShortcutHint = GetKnobString(values, "ShortcutHint", "⌘K"),
                Size = ParseControlSize(GetKnobString(values, "Size", "Medium")),
                OpenOnFocus = GetKnobBool(values, "OpenOnFocus", true),
                OpenOnInput = GetKnobBool(values, "OpenOnInput", true),
                Disabled = GetKnobBool(values, "Disabled", false),
                Toasts = toasts,
            },
            values =>
            {
                var attrs = new List<(string, string)>
                {
                    ("Placeholder", GetKnobString(values, "Placeholder", "Search files, commands or people...")),
                };
                string hint = GetKnobString(values, "ShortcutHint", "⌘K");
                if (!string.IsNullOrEmpty(hint)) attrs.Add(("ShortcutHint", hint));
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") attrs.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "OpenOnFocus", true)) attrs.Add(("OpenOnFocus", "true"));
                if (GetKnobBool(values, "OpenOnInput", true)) attrs.Add(("OpenOnInput", "true"));
                if (GetKnobBool(values, "Disabled", false)) attrs.Add(("Disabled", "true"));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("SearchBox", attrs);
            },
            values =>
            {
                var props = new List<(string, string)>
                {
                    ("Placeholder", "\"" + EscapeCSharp(GetKnobString(values, "Placeholder", "Search files, commands or people...")) + "\""),
                };
                string hint = GetKnobString(values, "ShortcutHint", "⌘K");
                if (!string.IsNullOrEmpty(hint)) props.Add(("ShortcutHint", "\"" + EscapeCSharp(hint) + "\""));
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") props.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "OpenOnFocus", true)) props.Add(("OpenOnFocus", "true"));
                if (GetKnobBool(values, "OpenOnInput", true)) props.Add(("OpenOnInput", "true"));
                if (GetKnobBool(values, "Disabled", false)) props.Add(("Disabled", "true"));
                return FormatCSharpInitializer("SearchBox", props);
            });

        map["search-box"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "A search input with an anchored custom popup panel that never steals keyboard focus while typing.",
                    toasts => new Track1SearchBoxLiveDemo { Toasts = toasts },
                    """
                    new SearchBox
                    {
                        Placeholder = "Search files, commands or people...",
                        ShortcutHint = "⌘K",
                        OpenOnFocus = true,
                        OpenOnInput = true,
                        PopupContent = resultsList,
                    };
                    """,
                    IsHero: true,
                    Playground: searchBoxPlayground),
                new ComponentDemoSection(
                    "Sizes & disabled state",
                    "Match toolbar density with Small, Medium, or Large sizes and communicate read-only search states with Disabled.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-[380px] flex-col gap-3",
                        Children =
                        [
                            new SearchBox { Size = ControlSize.Small, Placeholder = "Small search...", ShortcutHint = "/" },
                            new SearchBox { Size = ControlSize.Medium, Placeholder = "Medium search...", ShortcutHint = "⌘K" },
                            new SearchBox { Size = ControlSize.Large, Placeholder = "Large search...", ShortcutHint = "⌘F" },
                            new SearchBox { DefaultValue = "Offline index rebuilding", Disabled = true },
                        ],
                    },
                    """
                    new SearchBox { Size = ControlSize.Small, Placeholder = "Small search...", ShortcutHint = "/" };
                    new SearchBox { Size = ControlSize.Large, Placeholder = "Large search...", ShortcutHint = "⌘F" };
                    new SearchBox { DefaultValue = "Offline index rebuilding", Disabled = true };
                    """),
            ],
            [
                new("Value", "string?", "null", "Controlled query string."),
                new("DefaultValue", "string", "\"\"", "Initial query when uncontrolled."),
                new("ValueChanged", "Action<string>?", "null", "Raised on every input change."),
                new("OnSubmit", "Action<string>?", "null", "Raised when pressing Enter."),
                new("OpenOnFocus / OpenOnInput", "bool", "false", "Automatically opens the anchored popup on focus or typing."),
                new("ShortcutHint", "string?", "null", "Optional trailing keyboard shortcut badge (e.g. ⌘K)."),
                new("PopupContent", "Node?", "null", "Custom content rendered inside the anchored surface."),
            ],
            Guidance: "Use SearchBox when you need full control over the anchored dropdown results (tabs, grouped previews, filters) while preserving focus in the search field.");

        map["expanding-search"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Console header search",
                    "An icon trigger docked at the end of a header bar that morphs into a search field with recent suggestions and ranked, grouped results.",
                    toasts => new Track1ExpandingSearchHeaderDemo { Toasts = toasts },
                    """
                    new ExpandingSearch
                    {
                        Label = "Search projects and docs",
                        Suggestions = recentItems,
                        Items = consoleItems,
                        OnSelect = item => Navigate(item.Id),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Anchored at start",
                    "Pin the collapsed button to the leading edge with Anchor = Start so the field expands rightward into toolbar space.",
                    toasts => new Div
                    {
                        Class = "flex w-full max-w-[460px] flex-col gap-3 rounded-[18px] border border-border bg-surface p-3",
                        Children =
                        [
                            new ExpandingSearch
                            {
                                Label = "Find a dashboard",
                                Anchor = ExpandingSearchAnchor.Start,
                                ExpandedWidth = 310,
                                Items =
                                [
                                    new("revenue", "Revenue dashboard", "Dashboard · Updated daily", "Dashboards", ArcIcons.ChartBar),
                                    new("growth", "Growth funnel", "Dashboard · Weekly", "Dashboards", ArcIcons.TrendingUp),
                                    new("latency", "Edge P99 latency", "Dashboard · Live 5s", "Dashboards", ArcIcons.Activity),
                                    new("errors", "Error budget burn", "Alert · 99.98% SLO", "Reliability", ArcIcons.ShieldCheck),
                                ],
                                OnSelect = item => toasts.Show("Opened dashboard", item.Title, ToastTone.Info, 2000),
                            },
                        ],
                    },
                    """
                    new ExpandingSearch
                    {
                        Label = "Find a dashboard",
                        Anchor = ExpandingSearchAnchor.Start,
                        ExpandedWidth = 310,
                        Items = dashboardItems,
                    };
                    """),
                new ComponentDemoSection(
                    "Controlled query & disabled state",
                    "Drive expansion and query externally or lock search while data loads.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-[440px] items-center justify-between rounded-panel border border-border-subtle bg-surface px-4 py-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new UIText("Archive workspace") { Class = "text-sm font-medium text-foreground" },
                                    new UIText("Search index paused during migration") { Class = "text-xs text-muted" },
                                ],
                            },
                            new ExpandingSearch
                            {
                                Label = "Search disabled",
                                Disabled = true,
                                Items = s_track1ConsoleItems,
                            },
                        ],
                    },
                    """
                    new ExpandingSearch
                    {
                        Label = "Search disabled",
                        Disabled = true,
                        Items = items,
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<ExpandingSearchItem>", "[]", "Searchable entries ranked by match quality and grouped by Group."),
                new("Suggestions", "IReadOnlyList<ExpandingSearchItem>?", "null", "Recent or suggested entries shown before the user types."),
                new("Anchor", "ExpandingSearchAnchor", "End", "Edge where the collapsed icon button rests (Start or End)."),
                new("ExpandedWidth", "double", "340", "Expanded search field width in logical pixels."),
                new("OnSelect", "Action<ExpandingSearchItem>?", "null", "Invoked when a suggestion or match is activated."),
            ],
            Guidance: "Use ExpandingSearch in crowded app headers where search should stay an unobtrusive icon until invoked.");
    }

    // -------------------------------------------------------------------------
    // 2. ToggleGroup, EnumSelector, BillingPrice, DateRangePicker, TimePicker
    // -------------------------------------------------------------------------

    private static void RegisterTrack1TogglesAndPickers(Dictionary<string, ComponentPageSpec> map)
    {
        var toggleGroupPlayground = new ComponentPlaygroundSpec(
            "ToggleGroup",
            [
                new PlaygroundKnob("Mode", PlaygroundKnobKind.Choice, "Single", Group: "Behavior", Choices: s_toggleGroupModeChoices),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
            ],
            (values, toasts) => new Track1ToggleGroupPlaygroundPreview
            {
                Mode = GetKnobString(values, "Mode", "Single") == "Multiple" ? ToggleGroupMode.Multiple : ToggleGroupMode.Single,
                Size = ParseControlSize(GetKnobString(values, "Size", "Medium")),
                Disabled = GetKnobBool(values, "Disabled", false),
                Toasts = toasts,
            },
            values =>
            {
                string mode = GetKnobString(values, "Mode", "Single");
                string size = GetKnobString(values, "Size", "Medium");
                var attrs = new List<(string, string)> { ("Mode", "ToggleGroupMode." + mode) };
                if (size != "Medium") attrs.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Disabled", false)) attrs.Add(("Disabled", "true"));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("ToggleGroup", attrs);
            },
            values =>
            {
                string mode = GetKnobString(values, "Mode", "Single");
                string size = GetKnobString(values, "Size", "Medium");
                var props = new List<(string, string)> { ("Mode", "ToggleGroupMode." + mode) };
                if (size != "Medium") props.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Disabled", false)) props.Add(("Disabled", "true"));
                props.Add(("Options", "options"));
                return FormatCSharpInitializer("ToggleGroup", props);
            });

        map["toggle-group"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "A row of toggle buttons for one gliding choice (Single) or several independent fused-corner options (Multiple).",
                    toasts => new Track1ToggleGroupPlaygroundPreview { Toasts = toasts },
                    """
                    new ToggleGroup
                    {
                        Mode = ToggleGroupMode.Multiple,
                        DefaultSelectedValues = ["bold", "italic"],
                        Options =
                        [
                            new("bold", Icon: ArcIcons.Bold, AriaLabel: "Bold"),
                            new("italic", Icon: ArcIcons.Italic, AriaLabel: "Italic"),
                            new("underline", Icon: ArcIcons.Underline, AriaLabel: "Underline"),
                        ],
                    };
                    """,
                    IsHero: true,
                    Playground: toggleGroupPlayground),
                new ComponentDemoSection(
                    "Text formatting & live preview",
                    "Multiple mode joins adjacent active toggles into a continuous highlight band — ideal for rich text formatting bars.",
                    _ => new Track1ToggleGroupFormattingDemo(),
                    """
                    new ToggleGroup
                    {
                        Label = "Text formatting",
                        Mode = ToggleGroupMode.Multiple,
                        SelectedValues = activeStyles,
                        SelectedValuesChanged = v => activeStyles = v,
                        Options = formattingOptions,
                    };
                    """),
                new ComponentDemoSection(
                    "Sizes & disabled options",
                    "Compare Small, Medium, and Large heights, or disable individual options without locking the whole group.",
                    _ => new Div
                    {
                        Class = "flex flex-col items-start gap-4",
                        Children =
                        [
                            new ToggleGroup
                            {
                                Size = ControlSize.Small,
                                DefaultValue = "list",
                                Options = [new("list", "List", ArcIcons.List), new("grid", "Grid", ArcIcons.LayoutGrid), new("board", "Board", ArcIcons.Columns2)],
                            },
                            new ToggleGroup
                            {
                                Size = ControlSize.Medium,
                                DefaultValue = "grid",
                                Options = [new("list", "List", ArcIcons.List), new("grid", "Grid", ArcIcons.LayoutGrid), new("board", "Board", ArcIcons.Columns2)],
                            },
                            new ToggleGroup
                            {
                                Size = ControlSize.Large,
                                DefaultValue = "list",
                                Options =
                                [
                                    new("list", "List", ArcIcons.List),
                                    new("grid", "Grid", ArcIcons.LayoutGrid),
                                    new("board", "Board (Pro)", ArcIcons.Columns2, IsEnabled: false),
                                ],
                            },
                        ],
                    },
                    """
                    new ToggleGroup
                    {
                        Size = ControlSize.Large,
                        Options =
                        [
                            new("list", "List", ArcIcons.List),
                            new("board", "Board (Pro)", ArcIcons.Columns2, IsEnabled: false),
                        ],
                    };
                    """),
            ],
            [
                new("Options", "IReadOnlyList<ToggleGroupOption>", "[]", "Toggle buttons rendered in the row."),
                new("Mode", "ToggleGroupMode", "Single", "Single (gliding highlight) or Multiple (fused active pills)."),
                new("Value / DefaultValue", "string?", "null", "Controlled or default value in Single mode."),
                new("SelectedValues / DefaultSelectedValues", "IReadOnlyList<string>?", "null", "Controlled or default values in Multiple mode."),
                new("Size", "ControlSize", "Medium", "Small, Medium, or Large height."),
                new("Disabled", "bool", "false", "Disables interaction across all options."),
            ],
            Guidance: "Use ToggleGroup in toolbars for view switching or text formatting. For tabbing between separate panels, use SegmentedControl or Tabs.");

        map["enum-selector"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Plain enum & [Flags] bitmask",
                    "AOT-safe EnumSelector renders radio choices for plain enums and combining three-state checkboxes for [Flags] bitmask enums.",
                    _ => new Track1EnumSelectorHeroDemo(),
                    """
                    new EnumSelector<Track1Priority>
                    {
                        Header = "Issue priority",
                        Value = priority,
                        ValueChanged = v => priority = v,
                    };

                    new EnumSelector<Track1DemoPermissions>
                    {
                        Header = "Token scopes ([Flags])",
                        Value = perms,
                        ValueChanged = v => perms = v,
                        Columns = 2,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Display modes & custom labels",
                    "Override DisplayMode between Auto, Radio, and Check, or supply a LabelFormatter for friendly copy.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[540px] grid-cols-1 sm:grid-cols-2 gap-6",
                        Children =
                        [
                            new EnumSelector<Track1Priority>
                            {
                                Header = "Custom formatted labels",
                                DefaultValue = Track1Priority.High,
                                LabelFormatter = p => p switch
                                {
                                    Track1Priority.Low => "P3 · Low priority",
                                    Track1Priority.Medium => "P2 · Normal queue",
                                    Track1Priority.High => "P1 · Same-day SLA",
                                    Track1Priority.Urgent => "P0 · Page on-call",
                                    _ => p.ToString(),
                                },
                            },
                            new EnumSelector<Track1DemoPermissions>
                            {
                                Header = "Forced Radio mode",
                                DisplayMode = EnumSelectorDisplayMode.Radio,
                                DefaultValue = Track1DemoPermissions.Read,
                            },
                        ],
                    },
                    """
                    new EnumSelector<Track1Priority>
                    {
                        Header = "Custom formatted labels",
                        LabelFormatter = p => $"P{(int)p} · {p}",
                    };
                    """),
                new ComponentDemoSection(
                    "Multi-column grid & disabled state",
                    "Arrange dense options across Columns = 2 or 3, or lock selections with Disabled.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-[540px] flex-col gap-5",
                        Children =
                        [
                            new EnumSelector<ControlSize>
                            {
                                Header = "Density (3 columns)",
                                DefaultValue = ControlSize.Medium,
                                Columns = 3,
                            },
                            new EnumSelector<Track1DemoPermissions>
                            {
                                Header = "Locked enterprise policy",
                                DefaultValue = Track1DemoPermissions.Read | Track1DemoPermissions.Export,
                                Columns = 2,
                                Disabled = true,
                            },
                        ],
                    },
                    """
                    new EnumSelector<ControlSize> { Header = "Density", Columns = 3 };
                    new EnumSelector<Track1DemoPermissions> { Header = "Locked", Disabled = true };
                    """),
            ],
            [
                new("Value / DefaultValue", "TEnum?", "default", "Controlled or initial enum value."),
                new("DisplayMode", "EnumSelectorDisplayMode", "Auto", "Auto (Radio for plain, Check for Flags), Radio, or Check."),
                new("Columns", "int", "1", "Number of columns in the option grid."),
                new("LabelFormatter", "Func<TEnum, string>?", "null", "Optional formatter mapping enum values to display labels."),
                new("Header", "string?", "null", "Optional heading displayed above the options."),
                new("Disabled", "bool", "false", "Disables all enum options."),
            ]);

        map["billing-price"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Pricing cards with BillingToggle",
                    "Toggle between Monthly and Annual billing to watch BillingPrice roll amounts, reveal struck-through previous pricing, and swap cadence copy.",
                    _ => new Track1BillingPricePricingDemo(),
                    """
                    new BillingToggle
                    {
                        Period = period,
                        PeriodChanged = p => period = p,
                        SavingsBadge = "Save 20%",
                    };

                    new BillingPrice
                    {
                        Amount = isAnnual ? 19m : 24m,
                        WasAmount = isAnnual ? 24m : null,
                        Currency = "$",
                        Period = isAnnual ? "per seat / mo, billed annually" : "per seat / month",
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Sizes, currencies & decimals",
                    "Supports Small, Medium, and Large typography scales, custom currency prefixes, and fractional cents via Decimals.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-end justify-center gap-8",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-1",
                                Children =
                                [
                                    new UIText("Small · EUR") { Class = "text-[11px] font-medium uppercase tracking-wider text-muted" },
                                    new BillingPrice { Amount = 9.99m, Decimals = 2, Currency = "€", Size = ControlSize.Small, Period = "/ mo" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-1",
                                Children =
                                [
                                    new UIText("Medium · GBP") { Class = "text-[11px] font-medium uppercase tracking-wider text-muted" },
                                    new BillingPrice { Amount = 29m, WasAmount = 39m, Currency = "£", Size = ControlSize.Medium, Period = "per month" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-1",
                                Children =
                                [
                                    new UIText("Large · JPY") { Class = "text-[11px] font-medium uppercase tracking-wider text-muted" },
                                    new BillingPrice { Amount = 4800m, WasAmount = 6000m, Currency = "¥", Size = ControlSize.Large, Period = "/ 月" },
                                ],
                            },
                        ],
                    },
                    """
                    new BillingPrice { Amount = 9.99m, Decimals = 2, Currency = "€", Size = ControlSize.Small, Period = "/ mo" };
                    new BillingPrice { Amount = 4800m, WasAmount = 6000m, Currency = "¥", Size = ControlSize.Large, Period = "/ 月" };
                    """),
            ],
            [
                new("Amount", "decimal", "0", "Current displayed price."),
                new("WasAmount", "decimal?", "null", "Previous price shown struck through when greater than Amount."),
                new("Currency", "string", "\"$\"", "Prefix currency sign or code."),
                new("Decimals", "int", "0", "Number of fractional digits displayed."),
                new("Period", "string?", "null", "Trailing billing cadence label."),
                new("Size", "ControlSize", "Medium", "Typography scale (Small, Medium, Large)."),
            ]);

        var dateRangePlayground = new ComponentPlaygroundSpec(
            "DateRangePicker",
            [
                new PlaygroundKnob("MonthCount", PlaygroundKnobKind.Choice, "Auto", Group: "Layout", Choices: s_dateRangeMonthsChoices),
                new PlaygroundKnob("ShowPresets", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
            ],
            (values, _) => new Track1DateRangePlaygroundPreview
            {
                MonthCount = GetKnobString(values, "MonthCount", "Auto") switch
                {
                    "One" => DateRangePickerMonths.One,
                    "Two" => DateRangePickerMonths.Two,
                    _ => DateRangePickerMonths.Auto,
                },
                ShowPresets = GetKnobBool(values, "ShowPresets", true),
                Size = ParseControlSize(GetKnobString(values, "Size", "Medium")),
                Disabled = GetKnobBool(values, "Disabled", false),
            },
            values =>
            {
                var attrs = new List<(string, string)>();
                string mc = GetKnobString(values, "MonthCount", "Auto");
                if (mc != "Auto") attrs.Add(("MonthCount", "DateRangePickerMonths." + mc));
                if (!GetKnobBool(values, "ShowPresets", true)) attrs.Add(("ShowPresets", "false"));
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") attrs.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Disabled", false)) attrs.Add(("Disabled", "true"));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("DateRangePicker", attrs);
            },
            values =>
            {
                var props = new List<(string, string)>();
                string mc = GetKnobString(values, "MonthCount", "Auto");
                if (mc != "Auto") props.Add(("MonthCount", "DateRangePickerMonths." + mc));
                if (!GetKnobBool(values, "ShowPresets", true)) props.Add(("ShowPresets", "false"));
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") props.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Disabled", false)) props.Add(("Disabled", "true"));
                return FormatCSharpInitializer("DateRangePicker", props);
            });

        map["date-range-picker"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "A range picker that opens into a dual-month calendar with quick presets, live hover preview, and Apply/Cancel draft controls.",
                    _ => new Track1DateRangePlaygroundPreview(),
                    """
                    new DateRangePicker
                    {
                        DefaultRange = new DateRange(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 14)),
                        SelectedRangeChanged = range => HandleRange(range),
                    };
                    """,
                    IsHero: true,
                    Playground: dateRangePlayground),
                new ComponentDemoSection(
                    "Booking window with Min/Max bounds",
                    "Constrain selectable dates with MinDate and MaxDate and hide the preset rail for hotel stays or sprint scheduling.",
                    _ => new Track1DateRangeBookingDemo(),
                    """
                    new DateRangePicker
                    {
                        ShowPresets = false,
                        MinDate = new DateOnly(2026, 12, 1),
                        MaxDate = new DateOnly(2027, 1, 31),
                        Placeholder = "Check-in → Check-out",
                    };
                    """),
                new ComponentDemoSection(
                    "Single-month compact & custom format",
                    "Switch to MonthCount = One for narrow sidebars and format dates using any standard .NET DateOnly format string.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-4",
                        Children =
                        [
                            new DateRangePicker
                            {
                                MonthCount = DateRangePickerMonths.One,
                                ShowPresets = false,
                                Format = "yyyy-MM-dd",
                                DefaultRange = new DateRange(new DateOnly(2026, 11, 15), new DateOnly(2026, 11, 22)),
                                Size = ControlSize.Small,
                                Class = "w-[250px]",
                            },
                            new DateRangePicker
                            {
                                DefaultRange = new DateRange(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 8)),
                                Disabled = true,
                                Class = "w-[280px]",
                            },
                        ],
                    },
                    """
                    new DateRangePicker
                    {
                        MonthCount = DateRangePickerMonths.One,
                        Format = "yyyy-MM-dd",
                        Size = ControlSize.Small,
                    };
                    """),
            ],
            [
                new("SelectedRange / DefaultRange", "DateRange?", "null", "Controlled or initial applied date range."),
                new("SelectedRangeChanged", "Action<DateRange?>?", "null", "Raised when the user applies or clears a range."),
                new("Presets / ShowPresets", "IReadOnlyList<DateRangePreset>? / bool", "Default / true", "Quick range presets shown beside the calendars."),
                new("MonthCount", "DateRangePickerMonths", "Auto", "Auto, One, or Two visible calendar months."),
                new("MinDate / MaxDate", "DateOnly?", "null", "Optional inclusive date bounds."),
                new("Format", "string", "\"MMM d, yyyy\"", "DateOnly display format string."),
            ]);

        var timePickerPlayground = new ComponentPlaygroundSpec(
            "TimePicker",
            [
                new PlaygroundKnob("ClockFormat", PlaygroundKnobKind.Choice, "TwelveHour", Group: "Format", Choices: s_clockFormatChoices),
                new PlaygroundKnob("Precision", PlaygroundKnobKind.Choice, "Minute", Group: "Format", Choices: s_timePrecisionChoices),
                new PlaygroundKnob("MinuteStep", PlaygroundKnobKind.Choice, "15", Group: "Behavior", Choices: s_minuteStepChoices),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
            ],
            (values, _) => new Track1TimePickerPlaygroundPreview
            {
                ClockFormat = GetKnobString(values, "ClockFormat", "TwelveHour") switch
                {
                    "TwentyFourHour" => TimePickerClockFormat.TwentyFourHour,
                    "Auto" => TimePickerClockFormat.Auto,
                    _ => TimePickerClockFormat.TwelveHour,
                },
                Precision = GetKnobString(values, "Precision", "Minute") == "Second"
                    ? TimePickerPrecision.Second
                    : TimePickerPrecision.Minute,
                MinuteStep = int.TryParse(GetKnobString(values, "MinuteStep", "15"), out int step) ? step : 15,
                Size = ParseControlSize(GetKnobString(values, "Size", "Medium")),
                Disabled = GetKnobBool(values, "Disabled", false),
            },
            values =>
            {
                var attrs = new List<(string, string)>();
                string fmt = GetKnobString(values, "ClockFormat", "TwelveHour");
                if (fmt != "TwelveHour") attrs.Add(("ClockFormat", "TimePickerClockFormat." + fmt));
                string prec = GetKnobString(values, "Precision", "Minute");
                if (prec != "Minute") attrs.Add(("Precision", "TimePickerPrecision." + prec));
                string step = GetKnobString(values, "MinuteStep", "15");
                if (step != "15") attrs.Add(("MinuteStep", step));
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") attrs.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Disabled", false)) attrs.Add(("Disabled", "true"));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("TimePicker", attrs);
            },
            values =>
            {
                var props = new List<(string, string)>();
                string fmt = GetKnobString(values, "ClockFormat", "TwelveHour");
                if (fmt != "TwelveHour") props.Add(("ClockFormat", "TimePickerClockFormat." + fmt));
                string prec = GetKnobString(values, "Precision", "Minute");
                if (prec != "Minute") props.Add(("Precision", "TimePickerPrecision." + prec));
                string step = GetKnobString(values, "MinuteStep", "15");
                if (step != "15") props.Add(("MinuteStep", step));
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") props.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Disabled", false)) props.Add(("Disabled", "true"));
                return FormatCSharpInitializer("TimePicker", props);
            });

        map["time-picker"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "A time-of-day field picking from an evenly spaced step list or multi-column Hour / Minute / Second selector.",
                    _ => new Track1TimePickerPlaygroundPreview(),
                    """
                    new TimePicker
                    {
                        DefaultTime = new TimeOnly(9, 30),
                        MinuteStep = 15,
                        ClockFormat = TimePickerClockFormat.TwelveHour,
                    };
                    """,
                    IsHero: true,
                    Playground: timePickerPlayground),
                new ComponentDemoSection(
                    "Steps, clock formats & seconds columns",
                    "Compare 12-hour 15-minute slots, 24-hour 5-minute intervals, and multi-column Second precision.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[580px] grid-cols-1 sm:grid-cols-3 gap-4",
                        Children =
                        [
                            new Field
                            {
                                Label = "Standup (12h · 15m)",
                                Children = [new TimePicker { DefaultTime = new TimeOnly(9, 30), MinuteStep = 15, ClockFormat = TimePickerClockFormat.TwelveHour }],
                            },
                            new Field
                            {
                                Label = "Deploy window (24h · 5m)",
                                Children = [new TimePicker { DefaultTime = new TimeOnly(22, 15), MinuteStep = 5, ClockFormat = TimePickerClockFormat.TwentyFourHour }],
                            },
                            new Field
                            {
                                Label = "Exact cutover (seconds)",
                                Children = [new TimePicker { DefaultTime = new TimeOnly(14, 45, 30), Precision = TimePickerPrecision.Second, ClockFormat = TimePickerClockFormat.TwentyFourHour }],
                            },
                        ],
                    },
                    """
                    new TimePicker
                    {
                        DefaultTime = new TimeOnly(14, 45, 30),
                        Precision = TimePickerPrecision.Second,
                        ClockFormat = TimePickerClockFormat.TwentyFourHour,
                    };
                    """),
                new ComponentDemoSection(
                    "Sizes & disabled state",
                    "Available in Small, Medium, and Large heights to align with sibling date and text inputs.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new TimePicker { DefaultTime = new TimeOnly(8, 0), Size = ControlSize.Small, Class = "w-[150px]" },
                            new TimePicker { DefaultTime = new TimeOnly(12, 30), Size = ControlSize.Medium, Class = "w-[165px]" },
                            new TimePicker { DefaultTime = new TimeOnly(17, 45), Size = ControlSize.Large, Class = "w-[180px]" },
                            new TimePicker { DefaultTime = new TimeOnly(9, 0), Disabled = true, Class = "w-[165px]" },
                        ],
                    },
                    """
                    new TimePicker { DefaultTime = new TimeOnly(8, 0), Size = ControlSize.Small };
                    new TimePicker { DefaultTime = new TimeOnly(9, 0), Disabled = true };
                    """),
            ],
            [
                new("SelectedTime / DefaultTime", "TimeOnly?", "09:00", "Controlled or initial 24-hour TimeOnly value."),
                new("SelectedTimeChanged", "Action<TimeOnly>?", "null", "Raised when the user picks a new time."),
                new("MinuteStep / SecondStep", "int", "15 / 1", "Step increments between selectable slots."),
                new("Precision", "TimePickerPrecision", "Minute", "Minute or Second precision."),
                new("DropDownLayout", "TimePickerDropDownLayout", "Auto", "Auto, List, or multi-column Columns layout."),
                new("ClockFormat", "TimePickerClockFormat", "TwelveHour", "Auto, TwelveHour, or TwentyFourHour."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 3. MultiSelect, TreeSelect, Cascader, MorphSelect, TransferBox
    // -------------------------------------------------------------------------

    private static void RegisterTrack1SelectsAndTransfer(Dictionary<string, ComponentPageSpec> map)
    {
        var multiSelectPlayground = new ComponentPlaygroundSpec(
            "MultiSelect",
            [
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("Variant", PlaygroundKnobKind.Choice, "Outline", Group: "Appearance", Choices: s_fieldVariantChoices),
                new PlaygroundKnob("MaxVisibleChips", PlaygroundKnobKind.Number, 2d, Group: "Layout", Min: 1, Max: 5, Step: 1, IsInteger: true),
                new PlaygroundKnob("IsSearchable", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("IsClearable", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
            ],
            (values, _) => new Track1MultiSelectPlaygroundPreview
            {
                Size = ParseControlSize(GetKnobString(values, "Size", "Medium")),
                Variant = GetKnobString(values, "Variant", "Outline") == "Ghost" ? FieldVariant.Ghost : FieldVariant.Outline,
                MaxVisibleChips = Math.Max(1, (int)Math.Round(GetKnobDouble(values, "MaxVisibleChips", 2d))),
                IsSearchable = GetKnobBool(values, "IsSearchable", true),
                IsClearable = GetKnobBool(values, "IsClearable", true),
                Disabled = GetKnobBool(values, "Disabled", false),
            },
            values =>
            {
                var attrs = new List<(string, string)>();
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") attrs.Add(("Size", "ControlSize." + size));
                string variant = GetKnobString(values, "Variant", "Outline");
                if (variant != "Outline") attrs.Add(("Variant", "FieldVariant." + variant));
                int maxChips = Math.Max(1, (int)Math.Round(GetKnobDouble(values, "MaxVisibleChips", 2d)));
                if (maxChips != 2) attrs.Add(("MaxVisibleChips", maxChips.ToString(CultureInfo.InvariantCulture)));
                if (GetKnobBool(values, "IsSearchable", true)) attrs.Add(("IsSearchable", "true"));
                if (!GetKnobBool(values, "IsClearable", true)) attrs.Add(("IsClearable", "false"));
                if (GetKnobBool(values, "Disabled", false)) attrs.Add(("Disabled", "true"));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("MultiSelect", attrs);
            },
            values =>
            {
                var props = new List<(string, string)> { ("Options", "skillOptions") };
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") props.Add(("Size", "ControlSize." + size));
                string variant = GetKnobString(values, "Variant", "Outline");
                if (variant != "Outline") props.Add(("Variant", "FieldVariant." + variant));
                int maxChips = Math.Max(1, (int)Math.Round(GetKnobDouble(values, "MaxVisibleChips", 2d)));
                if (maxChips != 2) props.Add(("MaxVisibleChips", maxChips.ToString(CultureInfo.InvariantCulture)));
                if (GetKnobBool(values, "IsSearchable", true)) props.Add(("IsSearchable", "true"));
                if (!GetKnobBool(values, "IsClearable", true)) props.Add(("IsClearable", "false"));
                if (GetKnobBool(values, "Disabled", false)) props.Add(("Disabled", "true"));
                return FormatCSharpInitializer("MultiSelect", props);
            });

        map["multi-select"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Single-line multi-select with removable chips, +N overflow folding, clear button, and live option filtering.",
                    _ => new Track1MultiSelectPlaygroundPreview(),
                    """
                    new MultiSelect
                    {
                        IsSearchable = true,
                        MaxVisibleChips = 2,
                        DefaultValues = ["csharp", "ts", "rust"],
                        Options = skillOptions,
                    };
                    """,
                    IsHero: true,
                    Playground: multiSelectPlayground),
                new ComponentDemoSection(
                    "Chip overflow folding (+N)",
                    "Set MaxVisibleChips = 1 in compact filter toolbars to fold additional selections into a clean +N pill.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[540px] grid-cols-1 sm:grid-cols-2 gap-4",
                        Children =
                        [
                            new Field
                            {
                                Label = "MaxVisibleChips = 1",
                                Children =
                                [
                                    new MultiSelect
                                    {
                                        MaxVisibleChips = 1,
                                        DefaultValues = ["csharp", "ts", "rust", "go"],
                                        Options = s_track1SkillOptions,
                                    },
                                ],
                            },
                            new Field
                            {
                                Label = "MaxVisibleChips = 4",
                                Children =
                                [
                                    new MultiSelect
                                    {
                                        MaxVisibleChips = 4,
                                        DefaultValues = ["csharp", "ts", "rust"],
                                        Options = s_track1SkillOptions,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new MultiSelect
                    {
                        MaxVisibleChips = 1,
                        DefaultValues = ["csharp", "ts", "rust", "go"],
                        Options = skillOptions,
                    };
                    """),
                new ComponentDemoSection(
                    "Ghost variant & disabled state",
                    "Use FieldVariant.Ghost inside subtle filter strips and Disabled to show read-only assigned tags.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-4",
                        Children =
                        [
                            new MultiSelect
                            {
                                Variant = FieldVariant.Ghost,
                                DefaultValues = ["csharp", "glsl"],
                                Options = s_track1SkillOptions,
                                Class = "w-[260px]",
                            },
                            new MultiSelect
                            {
                                DefaultValues = ["csharp", "ts"],
                                Options = s_track1SkillOptions,
                                Disabled = true,
                                Class = "w-[260px]",
                            },
                        ],
                    },
                    """
                    new MultiSelect { Variant = FieldVariant.Ghost, DefaultValues = ["csharp", "glsl"], Options = skillOptions };
                    new MultiSelect { Disabled = true, DefaultValues = ["csharp", "ts"], Options = skillOptions };
                    """),
            ],
            [
                new("Options", "IReadOnlyList<SelectOption>", "[]", "Available options with optional descriptions and icons."),
                new("Values / DefaultValues", "IReadOnlyList<string>?", "null", "Controlled or initial selected option keys."),
                new("ValuesChanged", "Action<IReadOnlyList<string>>?", "null", "Raised when options are toggled or cleared."),
                new("MaxVisibleChips", "int", "2", "Maximum chips shown before folding into +N."),
                new("IsSearchable", "bool", "false", "Displays a filter input inside the dropdown."),
                new("IsClearable", "bool", "true", "Displays a one-click clear button when non-empty."),
                new("Variant / Size", "FieldVariant / ControlSize", "Outline / Medium", "Visual chrome and height."),
            ]);

        map["tree-select"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Cascading multi-select organization tree",
                    "Hierarchical selector with cascading three-state checkboxes, ancestor-preserving search, and live leaf reporting.",
                    _ => new Track1TreeSelectHeroDemo(),
                    """
                    new TreeSelect
                    {
                        SelectionMode = TreeSelectMode.Multiple,
                        CheckStrategy = TreeSelectCheckStrategy.Leaves,
                        DefaultValues = ["layout", "renderer", "tokens"],
                        Nodes = orgTree,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Single selection, LeafOnly & ShowFullPath",
                    "Require selecting a leaf node and format the trigger as the full ancestor breadcrumb path.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[580px] grid-cols-1 sm:grid-cols-2 gap-4",
                        Children =
                        [
                            new Field
                            {
                                Label = "Full ancestor path (LeafOnly)",
                                Children =
                                [
                                    new TreeSelect
                                    {
                                        SelectionMode = TreeSelectMode.Single,
                                        LeafOnly = true,
                                        ShowFullPath = true,
                                        DefaultValue = "renderer",
                                        Nodes = s_track1OrgTree,
                                    },
                                ],
                            },
                            new Field
                            {
                                Label = "Any branch selectable",
                                Children =
                                [
                                    new TreeSelect
                                    {
                                        SelectionMode = TreeSelectMode.Single,
                                        LeafOnly = false,
                                        ShowFullPath = false,
                                        DefaultValue = "platform",
                                        Nodes = s_track1OrgTree,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new TreeSelect
                    {
                        SelectionMode = TreeSelectMode.Single,
                        LeafOnly = true,
                        ShowFullPath = true,
                        DefaultValue = "renderer",
                        Nodes = orgTree,
                    };
                    """),
                new ComponentDemoSection(
                    "Check strategy comparison & disabled",
                    "Switch CheckStrategy between Leaves, Parents (collapses fully checked subtrees), and All.",
                    _ => new Track1TreeSelectStrategyDemo(),
                    """
                    new TreeSelect
                    {
                        SelectionMode = TreeSelectMode.Multiple,
                        CheckStrategy = TreeSelectCheckStrategy.Parents,
                        Nodes = orgTree,
                    };
                    """),
            ],
            [
                new("Nodes", "IReadOnlyList<TreeSelectNode>", "[]", "Root hierarchical tree nodes."),
                new("SelectionMode", "TreeSelectMode", "Single", "Single or Multiple cascading checkbox mode."),
                new("CheckStrategy", "TreeSelectCheckStrategy", "Leaves", "Leaves, Parents, or All reporting in Multiple mode."),
                new("LeafOnly", "bool", "false", "Restricts selection in Single mode to leaf nodes."),
                new("ShowFullPath", "bool", "false", "Displays the joined ancestor path in Single mode."),
                new("IsSearchable", "bool", "true", "Enables ancestor-preserving tree filtering."),
            ]);

        var cascaderPlayground = new ComponentPlaygroundSpec(
            "Cascader",
            [
                new PlaygroundKnob("ExpandTrigger", PlaygroundKnobKind.Choice, "Click", Group: "Behavior", Choices: s_cascaderTriggerChoices),
                new PlaygroundKnob("ShowFullPath", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
                new PlaygroundKnob("LeafOnly", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("IsClearable", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
            ],
            (values, _) => new Track1CascaderPlaygroundPreview
            {
                ExpandTrigger = GetKnobString(values, "ExpandTrigger", "Click") == "Hover"
                    ? CascaderExpandTrigger.Hover
                    : CascaderExpandTrigger.Click,
                ShowFullPath = GetKnobBool(values, "ShowFullPath", true),
                LeafOnly = GetKnobBool(values, "LeafOnly", true),
                IsClearable = GetKnobBool(values, "IsClearable", true),
                Size = ParseControlSize(GetKnobString(values, "Size", "Medium")),
                Disabled = GetKnobBool(values, "Disabled", false),
            },
            values =>
            {
                var attrs = new List<(string, string)>();
                if (GetKnobString(values, "ExpandTrigger", "Click") == "Hover") attrs.Add(("ExpandTrigger", "CascaderExpandTrigger.Hover"));
                if (!GetKnobBool(values, "ShowFullPath", true)) attrs.Add(("ShowFullPath", "false"));
                if (!GetKnobBool(values, "LeafOnly", true)) attrs.Add(("LeafOnly", "false"));
                if (!GetKnobBool(values, "IsClearable", true)) attrs.Add(("IsClearable", "false"));
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") attrs.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Disabled", false)) attrs.Add(("Disabled", "true"));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("Cascader", attrs);
            },
            values =>
            {
                var props = new List<(string, string)> { ("Options", "regionsTree") };
                if (GetKnobString(values, "ExpandTrigger", "Click") == "Hover") props.Add(("ExpandTrigger", "CascaderExpandTrigger.Hover"));
                if (!GetKnobBool(values, "ShowFullPath", true)) props.Add(("ShowFullPath", "false"));
                if (!GetKnobBool(values, "LeafOnly", true)) props.Add(("LeafOnly", "false"));
                if (!GetKnobBool(values, "IsClearable", true)) props.Add(("IsClearable", "false"));
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") props.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Disabled", false)) props.Add(("Disabled", "true"));
                return FormatCSharpInitializer("Cascader", props);
            });

        map["cascader"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Multi-column level-by-level hierarchical picker for structured paths such as Region / Country / Availability Zone.",
                    _ => new Track1CascaderPlaygroundPreview(),
                    """
                    new Cascader
                    {
                        DefaultValue = "ap-tokyo",
                        Options = regionsTree,
                        SelectedPathChanged = path => HandlePath(path),
                    };
                    """,
                    IsHero: true,
                    Playground: cascaderPlayground),
                new ComponentDemoSection(
                    "Hover expand & parent-selectable branches",
                    "Set ExpandTrigger = Hover to browse levels smoothly, or LeafOnly = false to allow selecting continent/country scopes.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[580px] grid-cols-1 sm:grid-cols-2 gap-4",
                        Children =
                        [
                            new Field
                            {
                                Label = "Expand on hover",
                                Children =
                                [
                                    new Cascader
                                    {
                                        ExpandTrigger = CascaderExpandTrigger.Hover,
                                        DefaultValue = "eu-zurich",
                                        Options = s_track1RegionsTree,
                                    },
                                ],
                            },
                            new Field
                            {
                                Label = "Parent selectable · leaf name only",
                                Children =
                                [
                                    new Cascader
                                    {
                                        LeafOnly = false,
                                        ShowFullPath = false,
                                        DefaultValue = "eu",
                                        Options = s_track1RegionsTree,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Cascader { ExpandTrigger = CascaderExpandTrigger.Hover, Options = regionsTree };
                    new Cascader { LeafOnly = false, ShowFullPath = false, Options = regionsTree };
                    """),
                new ComponentDemoSection(
                    "Custom separator & disabled state",
                    "Customize PathSeparator to match breadcrumb typography.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-4",
                        Children =
                        [
                            new Cascader
                            {
                                DefaultValue = "us-west-2",
                                PathSeparator = " › ",
                                Options = s_track1RegionsTree,
                                Class = "w-[300px]",
                            },
                            new Cascader
                            {
                                DefaultValue = "ap-sg",
                                Options = s_track1RegionsTree,
                                Disabled = true,
                                Class = "w-[260px]",
                            },
                        ],
                    },
                    """
                    new Cascader { DefaultValue = "us-west-2", PathSeparator = " › ", Options = regionsTree };
                    """),
            ],
            [
                new("Options", "IReadOnlyList<CascaderOption>", "[]", "Hierarchical options tree."),
                new("Value / DefaultValue", "string?", "null", "Controlled or default selected option key."),
                new("SelectedPathChanged", "Action<IReadOnlyList<CascaderOption>>?", "null", "Raised with the full path from root to selected node."),
                new("LeafOnly", "bool", "true", "Requires selecting a leaf node before committing."),
                new("ExpandTrigger", "CascaderExpandTrigger", "Click", "Expand child columns on Click or Hover."),
                new("ShowFullPath / PathSeparator", "bool / string", "true / \" / \"", "Formats the trigger label as full path or leaf name."),
            ]);

        map["morph-select"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Grouped AI model selector",
                    "Compact trigger opening a grouped option surface with icons, trailing context-window metadata, and automatic search.",
                    toasts => new Track1MorphSelectHeroDemo { Toasts = toasts },
                    """
                    new MorphSelect
                    {
                        Label = "Model",
                        DefaultValue = "gemini-pro",
                        Options = modelOptions,
                        ValueChanged = id => HandleModel(id),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Compact toolbar alignment",
                    "Use Size = Small and PanelAlignment = End when placing MorphSelect at the right edge of a dense editor bar.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-[480px] items-center justify-between rounded-panel border border-border bg-surface px-4 py-2.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    BatchAGlyph(ArcIcons.Terminal, "size-4 text-muted"),
                                    new UIText("Runtime target") { Class = "text-sm font-medium text-foreground" },
                                ],
                            },
                            new MorphSelect
                            {
                                Size = ControlSize.Small,
                                PanelAlignment = MorphSelectAlignment.End,
                                DefaultValue = "prod-eu",
                                Options =
                                [
                                    new("prod-us", "Production · US", "Production", "99.99%", ArcIcons.Globe),
                                    new("prod-eu", "Production · EU", "Production", "99.98%", ArcIcons.Server),
                                    new("staging", "Staging", "Pre-release", "Active", ArcIcons.Layers),
                                    new("local", "Local dev", "Sandbox", "localhost", ArcIcons.Monitor),
                                ],
                            },
                        ],
                    },
                    """
                    new MorphSelect
                    {
                        Size = ControlSize.Small,
                        PanelAlignment = MorphSelectAlignment.End,
                        DefaultValue = "prod-eu",
                        Options = environmentOptions,
                    };
                    """),
                new ComponentDemoSection(
                    "Forced search & disabled",
                    "Enable SearchMode = On for fast keyboard filtering even on shorter lists, or lock with Disabled.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-4",
                        Children =
                        [
                            new MorphSelect
                            {
                                Label = "Timezone",
                                SearchMode = MorphSelectSearchMode.On,
                                SearchPlaceholder = "Filter zones...",
                                DefaultValue = "utc",
                                Options =
                                [
                                    new("utc", "UTC", "Universal", "+00:00", ArcIcons.Clock),
                                    new("pst", "America / Los Angeles", "Americas", "-08:00", ArcIcons.Clock),
                                    new("est", "America / New York", "Americas", "-05:00", ArcIcons.Clock),
                                    new("cet", "Europe / Zurich", "Europe", "+01:00", ArcIcons.Clock),
                                    new("jst", "Asia / Tokyo", "Asia", "+09:00", ArcIcons.Clock),
                                    new("cst", "Asia / Shanghai", "Asia", "+08:00", ArcIcons.Clock),
                                ],
                            },
                            new MorphSelect
                            {
                                Label = "Locked tier",
                                DefaultValue = "ent",
                                Disabled = true,
                                Options = [new("ent", "Enterprise", Meta: "Contract", Icon: ArcIcons.ShieldCheck)],
                            },
                        ],
                    },
                    """
                    new MorphSelect
                    {
                        Label = "Timezone",
                        SearchMode = MorphSelectSearchMode.On,
                        Options = timezoneOptions,
                    };
                    """),
            ],
            [
                new("Options", "IReadOnlyList<MorphSelectOption>", "[]", "Options with optional Group, Meta, Icon, and IsEnabled."),
                new("Value / DefaultValue", "string?", "null", "Controlled or default selected option value."),
                new("SearchMode", "MorphSelectSearchMode", "Auto", "Auto (>8 options), On, or Off."),
                new("PanelWidth", "double", "272", "Minimum expanded surface width in logical pixels."),
                new("PanelAlignment", "MorphSelectAlignment", "Start", "Horizontal anchor alignment (Start or End)."),
            ]);

        var transferBoxPlayground = new ComponentPlaygroundSpec(
            "TransferBox",
            [
                new PlaygroundKnob("IsSearchable", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("IsMoveAllVisible", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("IsSelectAllVisible", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
            ],
            (values, toasts) => new Track1TransferBoxPlaygroundPreview
            {
                IsSearchable = GetKnobBool(values, "IsSearchable", true),
                IsMoveAllVisible = GetKnobBool(values, "IsMoveAllVisible", true),
                IsSelectAllVisible = GetKnobBool(values, "IsSelectAllVisible", true),
                Disabled = GetKnobBool(values, "Disabled", false),
                Toasts = toasts,
            },
            values =>
            {
                var attrs = new List<(string, string)>
                {
                    ("SourceHeader", "Available capabilities"),
                    ("TargetHeader", "Enabled on workspace"),
                };
                if (GetKnobBool(values, "IsSearchable", true)) attrs.Add(("IsSearchable", "true"));
                if (GetKnobBool(values, "IsMoveAllVisible", true)) attrs.Add(("IsMoveAllVisible", "true"));
                if (!GetKnobBool(values, "IsSelectAllVisible", true)) attrs.Add(("IsSelectAllVisible", "false"));
                if (GetKnobBool(values, "Disabled", false)) attrs.Add(("Disabled", "true"));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("TransferBox", attrs);
            },
            values =>
            {
                var props = new List<(string, string)>
                {
                    ("SourceHeader", "\"Available capabilities\""),
                    ("TargetHeader", "\"Enabled on workspace\""),
                    ("Items", "workspaceModules"),
                };
                if (GetKnobBool(values, "IsSearchable", true)) props.Add(("IsSearchable", "true"));
                if (GetKnobBool(values, "IsMoveAllVisible", true)) props.Add(("IsMoveAllVisible", "true"));
                if (!GetKnobBool(values, "IsSelectAllVisible", true)) props.Add(("IsSelectAllVisible", "false"));
                if (GetKnobBool(values, "Disabled", false)) props.Add(("Disabled", "true"));
                return FormatCSharpInitializer("TransferBox", props);
            });

        map["transfer-box"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Dual-pane shuttle box with select-all checkboxes, live per-pane search, move/move-all actions, and transfer telemetry.",
                    toasts => new Track1TransferBoxPlaygroundPreview { Toasts = toasts },
                    """
                    new TransferBox
                    {
                        SourceHeader = "Available capabilities",
                        TargetHeader = "Enabled on workspace",
                        IsSearchable = true,
                        IsMoveAllVisible = true,
                        Items = workspaceModules,
                        DefaultTargetKeys = ["telemetry", "rbac"],
                    };
                    """,
                    IsHero: true,
                    Playground: transferBoxPlayground),
                new ComponentDemoSection(
                    "Disabled items & minimal shuttle",
                    "Lock mandatory items via IsEnabled = false and omit search when lists are short.",
                    _ => new TransferBox
                    {
                        SourceHeader = "Optional add-ons",
                        TargetHeader = "Active plan",
                        IsSearchable = false,
                        IsMoveAllVisible = false,
                        DefaultTargetKeys = ["core", "backup"],
                        Items =
                        [
                            new("core", "Core hosting", "Included · cannot remove", IsEnabled: false),
                            new("backup", "Hourly snapshots", "30-day point-in-time recovery"),
                            new("cdn", "Global Edge CDN", "240 PoPs with Brotli"),
                            new("waf", "Managed WAF", "DDoS & OWASP rules"),
                        ],
                        Class = "w-full max-w-[620px]",
                    },
                    """
                    new TransferBox
                    {
                        SourceHeader = "Optional add-ons",
                        TargetHeader = "Active plan",
                        Items =
                        [
                            new("core", "Core hosting", "Included", IsEnabled: false),
                            new("backup", "Hourly snapshots", "30-day recovery"),
                        ],
                        DefaultTargetKeys = ["core", "backup"],
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<TransferBoxItem>", "[]", "All transferable items with Key, Label, Description, and IsEnabled."),
                new("TargetKeys / DefaultTargetKeys", "IReadOnlyList<string>?", "null", "Controlled or initial keys assigned to the target pane."),
                new("TargetKeysChanged", "Action<IReadOnlyList<string>>?", "null", "Raised whenever items move between panes."),
                new("OnTransfer", "Action<TransferBoxDirection, IReadOnlyList<string>>?", "null", "Reports direction and moved keys."),
                new("SourceHeader / TargetHeader", "string", "Available / Selected", "Pane header titles."),
                new("IsSearchable / IsMoveAllVisible / IsSelectAllVisible", "bool", "false / false / true", "Feature flags for pane search and bulk actions."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 4. MoneyInput, PhoneInput, MentionInput, ScrubInput, TokenTextEditor, OnScreenKeyboard
    // -------------------------------------------------------------------------

    private static void RegisterTrack1SpecialInputs(Dictionary<string, ComponentPageSpec> map)
    {
        var moneyInputPlayground = new ComponentPlaygroundSpec(
            "MoneyInput",
            [
                new PlaygroundKnob("Currency", PlaygroundKnobKind.Choice, "USD", Group: "Format", Choices: s_currencyChoices),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("ShowQuickAdd", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("EnforceLimits", PlaygroundKnobKind.Switch, true, Group: "Validation"),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
            ],
            (values, _) => new Track1MoneyInputPlaygroundPreview
            {
                Currency = GetKnobString(values, "Currency", "USD"),
                Size = ParseControlSize(GetKnobString(values, "Size", "Medium")),
                ShowQuickAdd = GetKnobBool(values, "ShowQuickAdd", true),
                EnforceLimits = GetKnobBool(values, "EnforceLimits", true),
                Disabled = GetKnobBool(values, "Disabled", false),
            },
            values =>
            {
                var attrs = new List<(string, string)>
                {
                    ("Label", "Transfer amount"),
                    ("DefaultCurrency", GetKnobString(values, "Currency", "USD")),
                };
                if (GetKnobBool(values, "EnforceLimits", true))
                {
                    attrs.Add(("Minimum", "5"));
                    attrs.Add(("Maximum", "2500"));
                }
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") attrs.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Disabled", false)) attrs.Add(("Disabled", "true"));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("MoneyInput", attrs);
            },
            values =>
            {
                var props = new List<(string, string)>
                {
                    ("Label", "\"Transfer amount\""),
                    ("DefaultValue", "250.00m"),
                    ("DefaultCurrency", "\"" + GetKnobString(values, "Currency", "USD") + "\""),
                };
                if (GetKnobBool(values, "EnforceLimits", true))
                {
                    props.Add(("Minimum", "5m"));
                    props.Add(("Maximum", "2500m"));
                }
                if (!GetKnobBool(values, "ShowQuickAdd", true))
                {
                    props.Add(("QuickAddAmounts", "[]"));
                }
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") props.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Disabled", false)) props.Add(("Disabled", "true"));
                return FormatCSharpInitializer("MoneyInput", props);
            });

        map["money-input"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Currency input with ISO 4217 currency selector, quick-add chips, live USD estimate, range limits, and arrow stepping.",
                    _ => new Track1MoneyInputPlaygroundPreview(),
                    """
                    new MoneyInput
                    {
                        Label = "Transfer amount",
                        DefaultValue = 250.00m,
                        DefaultCurrency = "USD",
                        Minimum = 5m,
                        Maximum = 2500m,
                    };
                    """,
                    IsHero: true,
                    Playground: moneyInputPlayground),
                new ComponentDemoSection(
                    "Single currency & zero-decimal JPY",
                    "Restrict Currencies to a single code to hide the switcher, or use JPY where minor decimals are automatically suppressed.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[580px] grid-cols-1 sm:grid-cols-2 gap-4",
                        Children =
                        [
                            new MoneyInput
                            {
                                Label = "Invoice total (EUR only)",
                                DefaultValue = 420.50m,
                                DefaultCurrency = "EUR",
                                Currencies = ["EUR"],
                                QuickAddAmounts = [50m, 100m, 500m],
                            },
                            new MoneyInput
                            {
                                Label = "Tokyo stipend (JPY)",
                                DefaultValue = 15000m,
                                DefaultCurrency = "JPY",
                                Currencies = ["JPY", "USD"],
                                QuickAddAmounts = [1000m, 5000m, 10000m],
                            },
                        ],
                    },
                    """
                    new MoneyInput { Label = "Invoice total", DefaultCurrency = "EUR", Currencies = ["EUR"], DefaultValue = 420.50m };
                    new MoneyInput { Label = "Tokyo stipend", DefaultCurrency = "JPY", QuickAddAmounts = [1000m, 5000m, 10000m] };
                    """),
                new ComponentDemoSection(
                    "Description, error & disabled states",
                    "Pair with Description and ErrorMessage for payout forms and disable when funds are locked.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[580px] grid-cols-1 sm:grid-cols-2 gap-4",
                        Children =
                        [
                            new MoneyInput
                            {
                                Label = "Payout request",
                                DefaultValue = 5000m,
                                DefaultCurrency = "USD",
                                QuickAddAmounts = [],
                                ErrorMessage = "Exceeds available balance ($3,420.00).",
                            },
                            new MoneyInput
                            {
                                Label = "Reserved escrow",
                                DefaultValue = 1200m,
                                DefaultCurrency = "USD",
                                QuickAddAmounts = [],
                                Description = "Released automatically on milestone sign-off.",
                                Disabled = true,
                            },
                        ],
                    },
                    """
                    new MoneyInput
                    {
                        Label = "Payout request",
                        DefaultValue = 5000m,
                        ErrorMessage = "Exceeds available balance ($3,420.00).",
                    };
                    """),
            ],
            [
                new("Value / DefaultValue", "decimal?", "null", "Controlled or default amount in major units."),
                new("Currency / DefaultCurrency", "string?", "\"USD\"", "Controlled or initial ISO 4217 currency code."),
                new("Currencies", "IReadOnlyList<string>?", "DefaultCodes", "Allowed currency codes; single item locks currency."),
                new("QuickAddAmounts", "IReadOnlyList<decimal>?", "[10, 50, 100]", "Quick-add chip increments; pass empty list to hide."),
                new("Minimum / Maximum", "decimal?", "null", "Validation and range hint bounds."),
                new("Description / ErrorMessage", "string?", "null", "Helper and validation alert copy."),
            ]);

        var phoneInputPlayground = new ComponentPlaygroundSpec(
            "PhoneInput",
            [
                new PlaygroundKnob("Country", PlaygroundKnobKind.Choice, "US", Group: "Format", Choices: s_phoneCountryChoices),
                new PlaygroundKnob("IsValidationEnabled", PlaygroundKnobKind.Switch, true, Group: "Validation"),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
            ],
            (values, _) => new Track1PhoneInputPlaygroundPreview
            {
                Country = GetKnobString(values, "Country", "US"),
                IsValidationEnabled = GetKnobBool(values, "IsValidationEnabled", true),
                Size = ParseControlSize(GetKnobString(values, "Size", "Medium")),
                Disabled = GetKnobBool(values, "Disabled", false),
            },
            values =>
            {
                var attrs = new List<(string, string)>
                {
                    ("Label", "Phone number"),
                    ("DefaultCountry", GetKnobString(values, "Country", "US")),
                };
                if (!GetKnobBool(values, "IsValidationEnabled", true)) attrs.Add(("IsValidationEnabled", "false"));
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") attrs.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Disabled", false)) attrs.Add(("Disabled", "true"));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("PhoneInput", attrs);
            },
            values =>
            {
                var props = new List<(string, string)>
                {
                    ("Label", "\"Phone number\""),
                    ("DefaultCountry", "\"" + GetKnobString(values, "Country", "US") + "\""),
                };
                if (!GetKnobBool(values, "IsValidationEnabled", true)) props.Add(("IsValidationEnabled", "false"));
                string size = GetKnobString(values, "Size", "Medium");
                if (size != "Medium") props.Add(("Size", "ControlSize." + size));
                if (GetKnobBool(values, "Disabled", false)) props.Add(("Disabled", "true"));
                return FormatCSharpInitializer("PhoneInput", props);
            });

        map["phone-input"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "International phone field with searchable country picker, as-you-type national formatting, and live E.164 output.",
                    _ => new Track1PhoneInputPlaygroundPreview(),
                    """
                    new PhoneInput
                    {
                        Label = "Phone number",
                        DefaultCountry = "US",
                        DefaultValue = "+14155550132",
                        ValueChanged = e164 => HandlePhone(e164),
                    };
                    """,
                    IsHero: true,
                    Playground: phoneInputPlayground),
                new ComponentDemoSection(
                    "Preferred countries & international presets",
                    "Pin frequent regions to the top of the country picker via PreferredCountries.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[580px] grid-cols-1 sm:grid-cols-2 gap-4",
                        Children =
                        [
                            new PhoneInput
                            {
                                Label = "London office",
                                DefaultCountry = "GB",
                                DefaultValue = "+442079460958",
                                PreferredCountries = ["GB", "US", "DE", "FR"],
                            },
                            new PhoneInput
                            {
                                Label = "Tokyo support desk",
                                DefaultCountry = "JP",
                                DefaultValue = "+81355550199",
                                PreferredCountries = ["JP", "SG", "CN", "US"],
                            },
                        ],
                    },
                    """
                    new PhoneInput
                    {
                        Label = "London office",
                        DefaultCountry = "GB",
                        DefaultValue = "+442079460958",
                        PreferredCountries = ["GB", "US", "DE", "FR"],
                    };
                    """),
                new ComponentDemoSection(
                    "Validation, error & disabled states",
                    "Show server-side error messages or disable verified 2FA numbers.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[580px] grid-cols-1 sm:grid-cols-2 gap-4",
                        Children =
                        [
                            new PhoneInput
                            {
                                Label = "SMS recovery",
                                DefaultCountry = "US",
                                DefaultValue = "+1415",
                                ErrorMessage = "Enter a complete 10-digit US number.",
                            },
                            new PhoneInput
                            {
                                Label = "Verified 2FA device",
                                DefaultCountry = "US",
                                DefaultValue = "+16505550188",
                                Description = "Contact security admin to change.",
                                Disabled = true,
                            },
                        ],
                    },
                    """
                    new PhoneInput
                    {
                        Label = "SMS recovery",
                        ErrorMessage = "Enter a complete 10-digit US number.",
                    };
                    """),
            ],
            [
                new("Value / DefaultValue", "string?", "\"\"", "Controlled or initial E.164 phone number."),
                new("Country / DefaultCountry", "string?", "\"US\"", "Controlled or initial ISO 3166-1 alpha-2 country code."),
                new("PreferredCountries", "IReadOnlyList<string>?", "null", "Country ISO codes pinned to the top of the picker."),
                new("IsValidationEnabled", "bool", "true", "Validates national digit length on blur."),
                new("Description / ErrorMessage", "string?", "null", "Helper and validation alert copy."),
            ]);

        map["mention-input"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Incident reply composer & structured Mentions",
                    "Type @ for people or # for channels. The inspector beneath mirrors every structured Mention span in real time.",
                    toasts => new Track1MentionInputHeroDemo { Toasts = toasts },
                    """
                    new MentionInput
                    {
                        People = teamMembers,
                        Channels = workspaceChannels,
                        Value = mentionValue,
                        ValueChanged = v => mentionValue = v,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Submit on Enter chat thread",
                    "Enable IsSubmitOnEnter = true to build an instant chat composer with Shift+Enter newlines.",
                    _ => new Track1MentionSubmitThreadDemo(),
                    """
                    new MentionInput
                    {
                        IsSubmitOnEnter = true,
                        MinLines = 1,
                        MaxLines = 4,
                        People = teamMembers,
                        Channels = workspaceChannels,
                        OnSubmit = val => PostComment(val),
                    };
                    """),
                new ComponentDemoSection(
                    "Disabled state",
                    "Lock threads while preserving prefilled mention tokens.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[460px]",
                        Children =
                        [
                            new MentionInput
                            {
                                Disabled = true,
                                People = s_track1People,
                                Channels = s_track1Channels,
                                DefaultValue = new MentionValue("Thread locked by @Priya Nair — follow up in #releases",
                                [
                                    new Mention(MentionKind.Person, "u-priya", "Priya Nair", 17, 28),
                                    new Mention(MentionKind.Channel, "c-releases", "releases", 44, 53),
                                ]),
                            },
                        ],
                    },
                    """
                    new MentionInput { Disabled = true, DefaultValue = lockedMentionValue };
                    """),
            ],
            [
                new("Value / DefaultValue", "MentionValue?", "Empty", "Plain text paired with structured Mention spans."),
                new("People", "IReadOnlyList<MentionPerson>", "[]", "People suggested after typing @."),
                new("Channels", "IReadOnlyList<MentionChannel>", "[]", "Channels suggested after typing #."),
                new("IsSubmitOnEnter", "bool", "false", "Submits on Enter (Shift+Enter inserts newline)."),
                new("OnMentionAdded / OnSubmit", "Action<...>?", "null", "Callbacks for inserted mentions and submission."),
                new("MinLines / MaxLines", "int", "2 / 6", "Auto-grow line bounds."),
            ]);

        map["scrub-input"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Transform Inspector",
                    "Drag any label horizontally to scrub values, double-click a label to reset, or type arithmetic expressions like 320/2 or 45+15.",
                    _ => new Track1ScrubInspectorDemo(),
                    """
                    new ScrubInput { Label = "W", Value = width, ValueChanged = v => width = v, Minimum = 40, Maximum = 360, Unit = "px", ResetValue = 180 };
                    new ScrubInput { Label = "R", Value = rot, ValueChanged = v => rot = v, Minimum = 0, Maximum = 360, IsWrapping = true, Unit = "°", ResetValue = 0 };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Cycling units & commit telemetry",
                    "Provide Units to click-cycle suffixes (px → % → rem) and observe live ValueChanged vs settled OnCommit callbacks.",
                    toasts => new Track1ScrubUnitsDemo { Toasts = toasts },
                    """
                    new ScrubInput
                    {
                        Label = "Pad",
                        DefaultValue = 24,
                        Minimum = 0,
                        Units = ["px", "%", "rem"],
                        DefaultUnit = "px",
                        OnCommit = (val, src) => Log(val, src),
                    };
                    """),
                new ComponentDemoSection(
                    "Sizes & disabled state",
                    "Compare Small and Medium inspector densities alongside a locked field.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[440px] grid-cols-3 gap-2.5",
                        Children =
                        [
                            new ScrubInput { Label = "Sm", Size = ControlSize.Small, DefaultValue = 12, Unit = "px" },
                            new ScrubInput { Label = "Md", Size = ControlSize.Medium, DefaultValue = 16, Unit = "px" },
                            new ScrubInput { Label = "Lock", DefaultValue = 64, Unit = "px", Disabled = true },
                        ],
                    },
                    """
                    new ScrubInput { Label = "Sm", Size = ControlSize.Small, DefaultValue = 12, Unit = "px" };
                    new ScrubInput { Label = "Lock", DefaultValue = 64, Unit = "px", Disabled = true };
                    """),
            ],
            [
                new("Label", "string", "\"X\"", "Draggable handle label (double-click resets to ResetValue)."),
                new("Value / DefaultValue", "double?", "0", "Controlled or initial numeric value."),
                new("Minimum / Maximum / Step", "double", "-∞ / +∞ / 1", "Bounds and increment step."),
                new("Units / DefaultUnit", "IReadOnlyList<string>? / string", "null / \"\"", "Cycleable unit suffixes."),
                new("IsWrapping", "bool", "false", "Wraps modulo [Minimum, Maximum] (ideal for 0..360° angles)."),
                new("OnCommit", "Action<double, ScrubInputChangeSource>?", "null", "Fires when a scrub drag or edit settles."),
            ]);

        map["token-text-editor"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Command & variable token composer",
                    "Tracks structured TokenSpans with atomic deletion, trigger query detection ('/' commands and '$' variables), and quick-insert suggestions.",
                    toasts => new Track1TokenTextEditorHeroDemo { Toasts = toasts },
                    """
                    new TokenTextEditor
                    {
                        Triggers = [new TokenTrigger('/', "Command"), new TokenTrigger('$', "Variable")],
                        TriggerChanged = state => activeTrigger = state,
                        OnSubmit = (text, tokens) => Execute(text, tokens),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Read-only & disabled states",
                    "Render captured templates in ReadOnly mode or lock the editor during execution.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[580px] grid-cols-1 sm:grid-cols-2 gap-4",
                        Children =
                        [
                            new Field
                            {
                                Label = "Read-only template",
                                Children =
                                [
                                    new TokenTextEditor
                                    {
                                        ReadOnly = true,
                                        DefaultText = "Notify @oncall when $LATENCY > 250ms",
                                        DefaultTokens =
                                        [
                                            new TokenSpan("Team", "oncall", "oncall", 7, 14),
                                            new TokenSpan("Metric", "latency", "LATENCY", 20, 28),
                                        ],
                                    },
                                ],
                            },
                            new Field
                            {
                                Label = "Disabled while running",
                                Children =
                                [
                                    new TokenTextEditor
                                    {
                                        Disabled = true,
                                        DefaultText = "Running /build for $BRANCH...",
                                        DefaultTokens =
                                        [
                                            new TokenSpan("Command", "build", "build", 8, 14),
                                            new TokenSpan("Variable", "branch", "BRANCH", 19, 26),
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new TokenTextEditor { ReadOnly = true, DefaultText = text, DefaultTokens = tokens };
                    new TokenTextEditor { Disabled = true, DefaultText = text, DefaultTokens = tokens };
                    """),
            ],
            [
                new("Text / DefaultText", "string?", "\"\"", "Controlled or initial plain text."),
                new("Tokens / DefaultTokens", "IReadOnlyList<TokenSpan>?", "[]", "Structured token spans synchronized with Text."),
                new("Triggers", "IReadOnlyList<TokenTrigger>", "[]", "Trigger symbols that emit live TokenTriggerState queries."),
                new("ShowTokenBar", "bool", "true", "Shows removable token pills synchronized with spans."),
                new("SubmitOnEnter / OnSubmit", "bool / Action<string, IReadOnlyList<TokenSpan>>?", "true / null", "Submits text and spans on Enter."),
            ]);

        map["on-screen-keyboard"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive touch keyboard & preset switcher",
                    "Switch between QWERTY, Numeric, SignedNumeric, and Digits presets and type directly into the live kiosk preview without stealing input focus.",
                    _ => new Track1OnScreenKeyboardHeroDemo(),
                    """
                    new OnScreenKeyboard
                    {
                        Preset = OnScreenKeyboardPreset.Qwerty,
                        OnKeyInvoked = (key, text) => AppendInput(key, text),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Numeric keypad & PIN entry",
                    "Pair Digits or SignedNumeric presets with POS kiosks, calculators, or verification code dialogs.",
                    _ => new Track1OnScreenKeyboardPinDemo(),
                    """
                    new OnScreenKeyboard
                    {
                        Preset = OnScreenKeyboardPreset.Digits,
                        OnKeyInvoked = (key, text) => HandlePinKey(key, text),
                    };
                    """),
                new ComponentDemoSection(
                    "Disabled state",
                    "Disable key presses while verifying a PIN or awaiting kiosk hardware.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[340px]",
                        Children =
                        [
                            new OnScreenKeyboard
                            {
                                Preset = OnScreenKeyboardPreset.Numeric,
                                Disabled = true,
                            },
                        ],
                    },
                    """
                    new OnScreenKeyboard { Preset = OnScreenKeyboardPreset.Numeric, Disabled = true };
                    """),
            ],
            [
                new("Preset", "OnScreenKeyboardPreset", "Qwerty", "Built-in layout preset: Qwerty, Numeric, SignedNumeric, or Digits."),
                new("Layout", "OnScreenKeyboardLayout?", "null", "Custom multi-page key layout overriding Preset."),
                new("ShiftState", "OnScreenKeyboardShiftState?", "Off", "Off, On (one-shot), or Locked (Caps Lock)."),
                new("OnKeyInvoked", "Action<OnScreenKeyboardKey, string?>?", "null", "Callback fired on every key press."),
                new("OnHideRequested", "Action?", "null", "Raised when the dismiss key is pressed."),
            ]);
    }

    // -------------------------------------------------------------------------
    // Stateful Track 1 Interactive Demo Components
    // -------------------------------------------------------------------------

    private sealed partial class Track1SearchBoxLiveDemo : Component
    {
        private static readonly (string Title, string Group, string Meta)[] s_items =
        [
            ("Design tokens overview", "Docs", "OKLCH light & dark ramps"),
            ("Release notes 2.4", "Docs", "Updated 10m ago"),
            ("Workspace settings", "Settings", "Slug, domains & billing"),
            ("Keyboard shortcuts", "Commands", "⌘K · ⌘/ · G then C"),
            ("Team permissions", "Settings", "RBAC & SAML roles"),
            ("Spring motion curves", "Docs", "Smooth, Snappy, Morph"),
        ];

        private readonly State<string> _query = new("");
        private readonly State<string> _selected = new("");

        public string Placeholder { get; set; } = "Search files, commands or people...";
        public string ShortcutHint { get; set; } = "⌘K";
        public ControlSize Size { get; set; } = ControlSize.Medium;
        public bool OpenOnFocus { get; set; } = true;
        public bool OpenOnInput { get; set; } = true;
        public bool Disabled { get; set; }
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            string q = _query.Value.Trim();
            var matches = s_items
                .Where(it => string.IsNullOrEmpty(q)
                    || it.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || it.Group.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || it.Meta.Contains(q, StringComparison.OrdinalIgnoreCase))
                .ToArray();

            var list = new NodeList();
            list.Add(new UIText(string.IsNullOrEmpty(q) ? "Recent items" : $"{matches.Length} matching result(s)")
            {
                Class = "text-[11px] font-medium uppercase tracking-wider text-muted px-2 pb-1",
            });

            if (matches.Length == 0)
            {
                list.Add(new UIText($"No matches for \"{q}\"") { Class = "px-2 py-2 text-xs text-muted" });
            }
            else
            {
                foreach (var item in matches)
                {
                    var captured = item;
                    var row = new UIButton
                    {
                        Class = "flex w-full items-center justify-between gap-3 rounded-control px-2.5 py-1.5 text-left text-xs hover:bg-surface-muted transition-colors cursor-pointer outline-none",
                        OnClick = _ =>
                        {
                            _selected.Value = captured.Title;
                            _query.Value = captured.Title;
                            Toasts?.Show("Selected", captured.Title, ToastTone.Info, 1800);
                        },
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col",
                                Children =
                                [
                                    new UIText(captured.Title) { Class = "font-medium text-foreground" },
                                    new UIText(captured.Meta) { Class = "text-[11px] text-muted" },
                                ],
                            },
                            new Badge { Key = captured.Title, Variant = BadgeVariant.Default, Children = [new UIText(captured.Group)] },
                        ],
                    };
                    row.Attributes["type"] = "button";
                    list.Add(row);
                }
            }

            return new Div
            {
                Class = "flex w-full max-w-[380px] flex-col items-center gap-3",
                Children =
                [
                    new SearchBox
                    {
                        Value = _query.Value,
                        ValueChanged = v => _query.Value = v,
                        OnSubmit = v =>
                        {
                            _selected.Value = string.IsNullOrWhiteSpace(v) ? "All items" : v;
                            Toasts?.Show("Search submitted", _selected.Value, ToastTone.Success, 1800);
                        },
                        Placeholder = Placeholder,
                        ShortcutHint = string.IsNullOrWhiteSpace(ShortcutHint) ? null : ShortcutHint,
                        Size = Size,
                        OpenOnFocus = OpenOnFocus,
                        OpenOnInput = OpenOnInput,
                        Disabled = Disabled,
                        PopupContent = new Div { Class = "flex flex-col gap-0.5 py-1", Children = list },
                        Class = "w-full",
                    },
                    string.IsNullOrEmpty(_selected.Value)
                        ? new UIText("Focus or type to filter live without stealing caret focus.") { Class = "text-xs text-muted" }
                        : new UIText($"Last opened: {_selected.Value}") { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track1ExpandingSearchHeaderDemo : Component
    {
        private readonly State<string> _lastSelected = new("");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[520px] flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-4 rounded-[18px] border border-border bg-surface px-4 py-2.5 shadow-resting",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    BatchAGlyph(ArcIcons.Layers, "size-4 text-accent"),
                                    new UIText("Workspace Console") { Class = "text-sm font-semibold text-foreground" },
                                ],
                            },
                            new ExpandingSearch
                            {
                                Label = "Search projects and docs",
                                Anchor = ExpandingSearchAnchor.End,
                                ExpandedWidth = 300,
                                Suggestions = [s_track1ConsoleItems[0], s_track1ConsoleItems[3], s_track1ConsoleItems[5]],
                                Items = s_track1ConsoleItems,
                                OnSelect = item =>
                                {
                                    _lastSelected.Value = $"{item.Title} ({item.Group})";
                                    Toasts?.Show("Navigated", item.Title, ToastTone.Info, 2000);
                                },
                            },
                        ],
                    },
                    new UIText(string.IsNullOrEmpty(_lastSelected.Value)
                        ? "Click the search icon to expand, browse Recent suggestions, or type 'billing' / 'latency'."
                        : $"Selected: {_lastSelected.Value}")
                    {
                        Class = "text-xs text-secondary px-1",
                    },
                ],
            };
        }
    }

    private sealed partial class Track1ToggleGroupPlaygroundPreview : Component
    {
        private readonly State<string> _single = new("grid");
        private readonly State<IReadOnlyList<string>> _multi = new(["bold", "italic"]);

        public ToggleGroupMode Mode { get; set; } = ToggleGroupMode.Single;
        public ControlSize Size { get; set; } = ControlSize.Medium;
        public bool Disabled { get; set; }
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            if (Mode == ToggleGroupMode.Multiple)
            {
                string summary = _multi.Value.Count == 0 ? "None" : string.Join(" + ", _multi.Value);
                return new Div
                {
                    Class = "flex flex-col items-center gap-3",
                    Children =
                    [
                        new ToggleGroup
                        {
                            Label = "Text style",
                            Mode = ToggleGroupMode.Multiple,
                            Size = Size,
                            Disabled = Disabled,
                            SelectedValues = _multi.Value,
                            SelectedValuesChanged = v => _multi.Value = v,
                            Options =
                            [
                                new("bold", "Bold", ArcIcons.Bold),
                                new("italic", "Italic", ArcIcons.Italic),
                                new("underline", "Underline", ArcIcons.Underline),
                                new("code", "Code", ArcIcons.Code),
                            ],
                        },
                        new UIText($"Active flags: {summary}") { Class = "text-xs text-secondary" },
                    ],
                };
            }

            return new Div
            {
                Class = "flex flex-col items-center gap-3",
                Children =
                [
                    new ToggleGroup
                    {
                        Label = "Layout view",
                        Mode = ToggleGroupMode.Single,
                        Size = Size,
                        Disabled = Disabled,
                        Value = _single.Value,
                        ValueChanged = v =>
                        {
                            _single.Value = v;
                            Toasts?.Show("View switched", v, ToastTone.Info, 1500);
                        },
                        Options =
                        [
                            new("list", "List", ArcIcons.List),
                            new("grid", "Grid", ArcIcons.LayoutGrid),
                            new("columns", "Board", ArcIcons.Columns2),
                        ],
                    },
                    new UIText($"Selected view: {_single.Value}") { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track1ToggleGroupFormattingDemo : Component
    {
        private readonly State<IReadOnlyList<string>> _styles = new(["bold", "italic"]);
        private readonly State<string> _align = new("left");

        protected override Node Build()
        {
            bool bold = _styles.Value.Contains("bold");
            bool italic = _styles.Value.Contains("italic");
            bool underline = _styles.Value.Contains("underline");
            string alignClass = _align.Value switch
            {
                "center" => "text-center",
                "right" => "text-right",
                _ => "text-left",
            };

            return new Div
            {
                Class = "flex w-full max-w-[460px] flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new ToggleGroup
                            {
                                Mode = ToggleGroupMode.Multiple,
                                SelectedValues = _styles.Value,
                                SelectedValuesChanged = v => _styles.Value = v,
                                Options =
                                [
                                    new("bold", Icon: ArcIcons.Bold, AriaLabel: "Bold"),
                                    new("italic", Icon: ArcIcons.Italic, AriaLabel: "Italic"),
                                    new("underline", Icon: ArcIcons.Underline, AriaLabel: "Underline"),
                                ],
                            },
                            new ToggleGroup
                            {
                                Mode = ToggleGroupMode.Single,
                                Value = _align.Value,
                                ValueChanged = v => _align.Value = v,
                                Options =
                                [
                                    new("left", "Left"),
                                    new("center", "Center"),
                                    new("right", "Right"),
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "rounded-panel border border-border-subtle bg-surface px-4 py-3",
                        Children =
                        [
                            new UIText("Every surface in Arc responds with spring-damped physical weight.")
                            {
                                Class = $"text-sm text-foreground {alignClass}"
                                    + (bold ? " font-bold" : "")
                                    + (italic ? " italic" : "")
                                    + (underline ? " underline" : ""),
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track1EnumSelectorHeroDemo : Component
    {
        private readonly State<Track1Priority> _priority = new(Track1Priority.High);
        private readonly State<Track1DemoPermissions> _perms = new(Track1DemoPermissions.Read | Track1DemoPermissions.Write);

        protected override Node Build()
        {
            return new Div
            {
                Class = "grid w-full max-w-[560px] grid-cols-1 sm:grid-cols-2 gap-6",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-3 rounded-panel border border-border-subtle bg-surface p-4",
                        Children =
                        [
                            new EnumSelector<Track1Priority>
                            {
                                Header = "Issue priority (plain enum)",
                                Value = _priority.Value,
                                ValueChanged = v => _priority.Value = v,
                            },
                            new UIText($"Value: Track1Priority.{_priority.Value}") { Class = "font-mono text-[11px] text-secondary" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-3 rounded-panel border border-border-subtle bg-surface p-4",
                        Children =
                        [
                            new EnumSelector<Track1DemoPermissions>
                            {
                                Header = "API token scopes ([Flags])",
                                Value = _perms.Value,
                                ValueChanged = v => _perms.Value = v,
                                Columns = 2,
                            },
                            new UIText($"Bitmask: {_perms.Value} ({(int)_perms.Value})") { Class = "font-mono text-[11px] text-secondary" },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track1BillingPricePricingDemo : Component
    {
        private readonly State<BillingPeriod> _period = new(BillingPeriod.Annual);

        protected override Node Build()
        {
            bool annual = _period.Value == BillingPeriod.Annual;

            Node PlanCard(string name, string tagline, decimal monthly, decimal annualPrice, bool featured) => new Div
            {
                Class = featured
                    ? "flex flex-col gap-3 rounded-panel border border-accent bg-surface p-4 shadow-floating"
                    : "flex flex-col gap-3 rounded-panel border border-border-subtle bg-surface p-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between",
                        Children =
                        [
                            new UIText(name) { Class = "text-sm font-semibold text-foreground" },
                            featured ? new Badge { Variant = BadgeVariant.Accent, Children = [new UIText("Popular")] } : new Fragment([]),
                        ],
                    },
                    new UIText(tagline) { Class = "text-xs text-secondary" },
                    new BillingPrice
                    {
                        Amount = annual ? annualPrice : monthly,
                        WasAmount = annual ? monthly : null,
                        Currency = "$",
                        Period = annual ? "/ seat / mo, billed yearly" : "/ seat / month",
                    },
                ],
            };

            return new Div
            {
                Class = "flex w-full max-w-[640px] flex-col items-center gap-5",
                Children =
                [
                    new BillingToggle
                    {
                        Period = _period.Value,
                        PeriodChanged = p => _period.Value = p,
                        SavingsBadge = "Save 20%",
                    },
                    new Div
                    {
                        Class = "grid w-full grid-cols-1 md:grid-cols-3 gap-3",
                        Children =
                        [
                            PlanCard("Starter", "For small studios shipping fast.", 15m, 12m, false),
                            PlanCard("Pro", "Full component kit & priority SLA.", 29m, 23m, true),
                            PlanCard("Scale", "SSO, audit logs, and dedicated SRE.", 79m, 64m, false),
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track1DateRangePlaygroundPreview : Component
    {
        private readonly State<DateRange?> _range = new(new DateRange(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 14)));

        public DateRangePickerMonths MonthCount { get; set; } = DateRangePickerMonths.Auto;
        public bool ShowPresets { get; set; } = true;
        public ControlSize Size { get; set; } = ControlSize.Medium;
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            string summary = _range.Value is { } r
                ? $"{r.Start:MMM d, yyyy} → {r.End:MMM d, yyyy} ({r.Days} days)"
                : "No range selected";

            return new Div
            {
                Class = "flex w-full max-w-[340px] flex-col items-center gap-3",
                Children =
                [
                    new DateRangePicker
                    {
                        SelectedRange = _range.Value,
                        SelectedRangeChanged = r => _range.Value = r,
                        MonthCount = MonthCount,
                        ShowPresets = ShowPresets,
                        Size = Size,
                        Disabled = Disabled,
                        Class = "w-full",
                    },
                    new UIText(summary) { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track1DateRangeBookingDemo : Component
    {
        private readonly State<DateRange?> _stay = new(new DateRange(new DateOnly(2026, 12, 18), new DateOnly(2026, 12, 22)));

        protected override Node Build()
        {
            int nights = _stay.Value is { } r ? Math.Max(0, r.Days - 1) : 0;
            decimal total = nights * 240m;

            return new Div
            {
                Class = "flex w-full max-w-[420px] flex-col gap-3 rounded-panel border border-border-subtle bg-surface p-4",
                Children =
                [
                    new Field
                    {
                        Label = "Hotel stay dates (Dec 2026 – Jan 2027)",
                        Description = "$240 / night · Free cancellation up to 48 hours prior.",
                        Children =
                        [
                            new DateRangePicker
                            {
                                SelectedRange = _stay.Value,
                                SelectedRangeChanged = r => _stay.Value = r,
                                ShowPresets = false,
                                MinDate = new DateOnly(2026, 12, 1),
                                MaxDate = new DateOnly(2027, 1, 31),
                                Placeholder = "Check-in → Check-out",
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between border-t border-border-subtle pt-2.5 text-xs",
                        Children =
                        [
                            new UIText($"{nights} night(s)") { Class = "text-secondary" },
                            new UIText($"Estimated total: ${total:N0}") { Class = "font-semibold text-foreground" },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track1TimePickerPlaygroundPreview : Component
    {
        private readonly State<TimeOnly?> _time = new(new TimeOnly(9, 30, 0));

        public TimePickerClockFormat ClockFormat { get; set; } = TimePickerClockFormat.TwelveHour;
        public TimePickerPrecision Precision { get; set; } = TimePickerPrecision.Minute;
        public int MinuteStep { get; set; } = 15;
        public ControlSize Size { get; set; } = ControlSize.Medium;
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            string iso = _time.Value is { } t ? t.ToString("HH:mm:ss", CultureInfo.InvariantCulture) : "—";
            return new Div
            {
                Class = "flex w-full max-w-[240px] flex-col items-center gap-3",
                Children =
                [
                    new TimePicker
                    {
                        SelectedTime = _time.Value,
                        SelectedTimeChanged = t => _time.Value = t,
                        ClockFormat = ClockFormat,
                        Precision = Precision,
                        MinuteStep = MinuteStep,
                        Size = Size,
                        Disabled = Disabled,
                        Class = "w-full",
                    },
                    new UIText($"ISO 24h value: {iso}") { Class = "font-mono text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track1MultiSelectPlaygroundPreview : Component
    {
        private readonly State<IReadOnlyList<string>> _selected = new(["csharp", "ts", "rust"]);

        public ControlSize Size { get; set; } = ControlSize.Medium;
        public FieldVariant Variant { get; set; } = FieldVariant.Outline;
        public int MaxVisibleChips { get; set; } = 2;
        public bool IsSearchable { get; set; } = true;
        public bool IsClearable { get; set; } = true;
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            string readout = _selected.Value.Count == 0
                ? "None selected"
                : $"{_selected.Value.Count} selected: {string.Join(", ", _selected.Value)}";

            return new Div
            {
                Class = "flex w-full max-w-[360px] flex-col items-center gap-3",
                Children =
                [
                    new MultiSelect
                    {
                        Options = s_track1SkillOptions,
                        Values = _selected.Value,
                        ValuesChanged = v => _selected.Value = v,
                        Size = Size,
                        Variant = Variant,
                        MaxVisibleChips = MaxVisibleChips,
                        IsSearchable = IsSearchable,
                        IsClearable = IsClearable,
                        Disabled = Disabled,
                        Placeholder = "Pick stack technologies...",
                        Class = "w-full",
                    },
                    new UIText(readout) { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track1TreeSelectHeroDemo : Component
    {
        private readonly State<IReadOnlyList<string>> _values = new(["layout", "renderer", "tokens"]);

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[380px] flex-col items-center gap-3",
                Children =
                [
                    new TreeSelect
                    {
                        SelectionMode = TreeSelectMode.Multiple,
                        CheckStrategy = TreeSelectCheckStrategy.Leaves,
                        Values = _values.Value,
                        ValuesChanged = v => _values.Value = v,
                        Nodes = s_track1OrgTree,
                        Placeholder = "Select owning teams...",
                        Class = "w-full",
                    },
                    new UIText(_values.Value.Count == 0
                        ? "No teams selected"
                        : $"Selected leaves ({_values.Value.Count}): {string.Join(", ", _values.Value)}")
                    {
                        Class = "text-xs text-secondary",
                    },
                ],
            };
        }
    }

    private sealed partial class Track1TreeSelectStrategyDemo : Component
    {
        private readonly State<string> _strategy = new("parents");
        private readonly State<IReadOnlyList<string>> _vals = new(["tokens", "motion"]);

        protected override Node Build()
        {
            var strat = _strategy.Value switch
            {
                "leaves" => TreeSelectCheckStrategy.Leaves,
                "all" => TreeSelectCheckStrategy.All,
                _ => TreeSelectCheckStrategy.Parents,
            };

            return new Div
            {
                Class = "flex w-full max-w-[440px] flex-col gap-3",
                Children =
                [
                    new SegmentedControl
                    {
                        Size = ControlSize.Small,
                        Value = _strategy.Value,
                        ValueChanged = v => _strategy.Value = v,
                        Options = [new("leaves", "Leaves"), new("parents", "Parents"), new("all", "All")],
                    },
                    new TreeSelect
                    {
                        SelectionMode = TreeSelectMode.Multiple,
                        CheckStrategy = strat,
                        Values = _vals.Value,
                        ValuesChanged = v => _vals.Value = v,
                        Nodes = s_track1OrgTree,
                    },
                    new UIText($"Reported keys: [{string.Join(", ", _vals.Value)}]") { Class = "font-mono text-[11px] text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track1CascaderPlaygroundPreview : Component
    {
        private readonly State<string> _val = new("ap-tokyo");
        private readonly State<string> _pathLabel = new("Asia-Pacific / Japan / Tokyo (ap-northeast-1)");

        public CascaderExpandTrigger ExpandTrigger { get; set; } = CascaderExpandTrigger.Click;
        public bool ShowFullPath { get; set; } = true;
        public bool LeafOnly { get; set; } = true;
        public bool IsClearable { get; set; } = true;
        public ControlSize Size { get; set; } = ControlSize.Medium;
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[360px] flex-col items-center gap-3",
                Children =
                [
                    new Cascader
                    {
                        Value = _val.Value,
                        ValueChanged = v => _val.Value = v,
                        SelectedPathChanged = path =>
                        {
                            _pathLabel.Value = path.Count == 0
                                ? "Cleared"
                                : string.Join(" / ", path.Select(p => p.Label));
                        },
                        Options = s_track1RegionsTree,
                        ExpandTrigger = ExpandTrigger,
                        ShowFullPath = ShowFullPath,
                        LeafOnly = LeafOnly,
                        IsClearable = IsClearable,
                        Size = Size,
                        Disabled = Disabled,
                        Class = "w-full",
                    },
                    new UIText($"Selected key: \"{_val.Value}\" · {_pathLabel.Value}") { Class = "text-xs text-secondary text-center" },
                ],
            };
        }
    }

    private sealed partial class Track1MorphSelectHeroDemo : Component
    {
        private static readonly MorphSelectOption[] s_models =
        [
            new("gemini-pro", "Gemini 3 Pro", "Flagship", "2M ctx · Reasoning", ArcIcons.Sparkles),
            new("gemini-flash", "Gemini 3 Flash", "Fast", "1M ctx · Low latency", ArcIcons.Zap),
            new("claude-sonnet", "Arc Coder 4", "Code", "200k ctx · Tools", ArcIcons.Code),
            new("local-qwen", "Local Runner", "Offline", "128k · Metal GPU", ArcIcons.Cpu),
        ];

        private readonly State<string> _model = new("gemini-pro");
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            var current = s_models.FirstOrDefault(m => m.Value == _model.Value) ?? s_models[0];
            return new Div
            {
                Class = "flex flex-col items-center gap-3",
                Children =
                [
                    new MorphSelect
                    {
                        Label = "AI Model",
                        Value = _model.Value,
                        ValueChanged = v =>
                        {
                            _model.Value = v;
                            Toasts?.Show("Model switched", v, ToastTone.Info, 1600);
                        },
                        Options = s_models,
                    },
                    new UIText($"{current.Label} · {current.Group} · {current.Meta}") { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track1TransferBoxPlaygroundPreview : Component
    {
        private readonly State<IReadOnlyList<string>> _targets = new(["telemetry", "rbac"]);
        private readonly State<string> _lastMove = new("Move items between panes or use the search filter.");

        public bool IsSearchable { get; set; } = true;
        public bool IsMoveAllVisible { get; set; } = true;
        public bool IsSelectAllVisible { get; set; } = true;
        public bool Disabled { get; set; }
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[660px] flex-col gap-3",
                Children =
                [
                    new TransferBox
                    {
                        SourceHeader = "Available capabilities",
                        TargetHeader = "Enabled on workspace",
                        Items = s_track1WorkspaceModules,
                        TargetKeys = _targets.Value,
                        TargetKeysChanged = keys => _targets.Value = keys,
                        OnTransfer = (dir, moved) =>
                        {
                            string arrow = dir == TransferBoxDirection.ToTarget ? "→ Enabled" : "← Removed";
                            _lastMove.Value = $"{arrow}: {string.Join(", ", moved)} ({_targets.Value.Count} active)";
                            Toasts?.Show(arrow, $"{moved.Count} module(s)", ToastTone.Info, 1600);
                        },
                        IsSearchable = IsSearchable,
                        IsMoveAllVisible = IsMoveAllVisible,
                        IsSelectAllVisible = IsSelectAllVisible,
                        Disabled = Disabled,
                        Class = "w-full",
                    },
                    new UIText(_lastMove.Value) { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track1MoneyInputPlaygroundPreview : Component
    {
        private readonly State<decimal?> _amount = new(250.00m);
        private readonly State<string> _currency = new("USD");
        private string _lastPropCurrency = "USD";

        public string Currency { get; set; } = "USD";
        public ControlSize Size { get; set; } = ControlSize.Medium;
        public bool ShowQuickAdd { get; set; } = true;
        public bool EnforceLimits { get; set; } = true;
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            if (_lastPropCurrency != Currency)
            {
                _lastPropCurrency = Currency;
                _currency.Value = Currency;
            }

            decimal rate = _currency.Value switch
            {
                "EUR" => 1.08m,
                "GBP" => 1.27m,
                "JPY" => 0.0066m,
                "CNY" => 0.14m,
                _ => 1.0m,
            };
            decimal usdEquiv = (_amount.Value ?? 0m) * rate;

            return new Div
            {
                Class = "flex w-full max-w-[380px] flex-col gap-3",
                Children =
                [
                    new MoneyInput
                    {
                        Label = "Transfer amount",
                        Value = _amount.Value,
                        ValueChanged = v => _amount.Value = v,
                        Currency = _currency.Value,
                        CurrencyChanged = c => _currency.Value = c,
                        Minimum = EnforceLimits ? 5m : null,
                        Maximum = EnforceLimits ? 2500m : null,
                        QuickAddAmounts = ShowQuickAdd ? null : Array.Empty<decimal>(),
                        Size = Size,
                        Disabled = Disabled,
                    },
                    new UIText($"Settlement value: {(_amount.Value ?? 0m):N2} {_currency.Value} (≈ ${usdEquiv:N2} USD)")
                    {
                        Class = "text-xs text-secondary",
                    },
                ],
            };
        }
    }

    private sealed partial class Track1PhoneInputPlaygroundPreview : Component
    {
        private readonly State<string> _phone = new("+14155550132");
        private readonly State<string> _country = new("US");
        private string _lastPropCountry = "US";

        public string Country { get; set; } = "US";
        public bool IsValidationEnabled { get; set; } = true;
        public ControlSize Size { get; set; } = ControlSize.Medium;
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            if (_lastPropCountry != Country)
            {
                _lastPropCountry = Country;
                _country.Value = Country;
            }

            return new Div
            {
                Class = "flex w-full max-w-[380px] flex-col gap-3",
                Children =
                [
                    new PhoneInput
                    {
                        Label = "Phone number",
                        Value = _phone.Value,
                        ValueChanged = v => _phone.Value = v,
                        Country = _country.Value,
                        CountryChanged = c => _country.Value = c,
                        IsValidationEnabled = IsValidationEnabled,
                        Size = Size,
                        Disabled = Disabled,
                    },
                    new UIText($"E.164 output: {(string.IsNullOrEmpty(_phone.Value) ? "—" : _phone.Value)} · Country: {_country.Value}")
                    {
                        Class = "font-mono text-xs text-secondary",
                    },
                ],
            };
        }
    }

    private sealed partial class Track1MentionInputHeroDemo : Component
    {
        private readonly State<MentionValue> _val = new(
            new MentionValue("Hey @Maya Chen, can we review the #arc-design tokens before #releases?",
            [
                new Mention(MentionKind.Person, "u-maya", "Maya Chen", 4, 14),
                new Mention(MentionKind.Channel, "c-arc", "arc-design", 34, 45),
                new Mention(MentionKind.Channel, "c-releases", "releases", 60, 69),
            ]));

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            var chips = new NodeList();
            if (_val.Value.Mentions.Count == 0)
            {
                chips.Add(new UIText("No mentions yet — type @ or #.") { Class = "text-xs text-muted" });
            }
            else
            {
                foreach (var m in _val.Value.Mentions)
                {
                    chips.Add(new Badge
                    {
                        Key = $"{m.Kind}-{m.Id}-{m.Start}",
                        Variant = m.Kind == MentionKind.Person ? BadgeVariant.Accent : BadgeVariant.Default,
                        Children = [new UIText($"{m.Text} [{m.Start}..{m.End}]")],
                    });
                }
            }

            return new Div
            {
                Class = "flex w-full max-w-[500px] flex-col gap-3",
                Children =
                [
                    new MentionInput
                    {
                        People = s_track1People,
                        Channels = s_track1Channels,
                        Value = _val.Value,
                        ValueChanged = v => _val.Value = v,
                        OnMentionAdded = m => Toasts?.Show("Mention inserted", m.Text, ToastTone.Info, 1500),
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-1.5 rounded-control border border-border-subtle bg-surface px-3 py-2",
                        Children = chips,
                    },
                ],
            };
        }
    }

    private sealed partial class Track1MentionSubmitThreadDemo : Component
    {
        private readonly State<MentionValue> _draft = new(MentionValue.Empty);
        private readonly State<IReadOnlyList<string>> _messages = new([
            "Alex Rivera: Deployed v2.4.1 to #releases — latency down 14%.",
        ]);

        protected override Node Build()
        {
            var feed = new NodeList();
            foreach (var msg in _messages.Value)
            {
                feed.Add(new Div
                {
                    Class = "rounded-control bg-surface-muted/70 px-3 py-2 text-xs text-foreground",
                    Children = [new UIText(msg)],
                });
            }

            return new Div
            {
                Class = "flex w-full max-w-[500px] flex-col gap-2.5 rounded-panel border border-border-subtle bg-surface p-4",
                Children =
                [
                    new Div { Class = "flex flex-col gap-1.5", Children = feed },
                    new MentionInput
                    {
                        People = s_track1People,
                        Channels = s_track1Channels,
                        Value = _draft.Value,
                        ValueChanged = v => _draft.Value = v,
                        IsSubmitOnEnter = true,
                        MinLines = 1,
                        MaxLines = 3,
                        Placeholder = "Reply with @person or #channel (Enter to post)...",
                        OnSubmit = val =>
                        {
                            if (string.IsNullOrWhiteSpace(val.Text)) return;
                            var next = _messages.Value.ToList();
                            next.Add("You: " + val.Text.Trim());
                            if (next.Count > 4) next.RemoveAt(0);
                            _messages.Value = next;
                            _draft.Value = MentionValue.Empty;
                        },
                    },
                ],
            };
        }
    }

    private sealed partial class Track1ScrubInspectorDemo : Component
    {
        private readonly State<double> _x = new(24);
        private readonly State<double> _y = new(16);
        private readonly State<double> _w = new(160);
        private readonly State<double> _h = new(84);
        private readonly State<double> _rot = new(8);
        private readonly State<double> _opacity = new(90);

        protected override Node Build()
        {
            double clampedW = Math.Clamp(_w.Value, 48, 220);
            double clampedH = Math.Clamp(_h.Value, 36, 130);
            double op = Math.Clamp(_opacity.Value / 100.0, 0.1, 1.0);

            return new Div
            {
                Class = "grid w-full max-w-[600px] grid-cols-1 md:grid-cols-[260px_minmax(0,1fr)] gap-4 items-center",
                Children =
                [
                    new Div
                    {
                        Class = "grid grid-cols-2 gap-2 rounded-panel border border-border-subtle bg-surface p-3",
                        Children =
                        [
                            new ScrubInput { Label = "X", Value = _x.Value, ValueChanged = v => _x.Value = v, Minimum = -60, Maximum = 60, Unit = "px", ResetValue = 24 },
                            new ScrubInput { Label = "Y", Value = _y.Value, ValueChanged = v => _y.Value = v, Minimum = -40, Maximum = 40, Unit = "px", ResetValue = 16 },
                            new ScrubInput { Label = "W", Value = _w.Value, ValueChanged = v => _w.Value = v, Minimum = 48, Maximum = 220, Unit = "px", ResetValue = 160 },
                            new ScrubInput { Label = "H", Value = _h.Value, ValueChanged = v => _h.Value = v, Minimum = 36, Maximum = 130, Unit = "px", ResetValue = 84 },
                            new ScrubInput { Label = "R", Value = _rot.Value, ValueChanged = v => _rot.Value = v, Minimum = 0, Maximum = 360, IsWrapping = true, Unit = "°", ResetValue = 0 },
                            new ScrubInput { Label = "O", Value = _opacity.Value, ValueChanged = v => _opacity.Value = v, Minimum = 10, Maximum = 100, Unit = "%", ResetValue = 100 },
                        ],
                    },
                    new Div
                    {
                        Class = "flex h-[170px] items-center justify-center overflow-hidden rounded-panel border border-border-subtle bg-surface",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col items-center justify-center rounded-control border border-accent bg-accent/15 text-xs font-medium text-foreground",
                                Style = string.Create(
                                    CultureInfo.InvariantCulture,
                                    $"width:{clampedW:0}px;height:{clampedH:0}px;opacity:{op:0.##};transform:translate({_x.Value * 0.4:0.#}px,{_y.Value * 0.4:0.#}px) rotate({_rot.Value:0.#}deg);"),
                                Children =
                                [
                                    new UIText($"{clampedW:0}×{clampedH:0}"),
                                    new UIText($"{_rot.Value:0}° · {_opacity.Value:0}%") { Class = "text-[10px] text-secondary" },
                                ],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track1ScrubUnitsDemo : Component
    {
        private readonly State<double> _val = new(24);
        private readonly State<string> _unit = new("px");
        private readonly State<string> _lastCommit = new("Drag or type e.g. 16*2, or click the unit badge.");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[360px] flex-col items-center gap-3",
                Children =
                [
                    new ScrubInput
                    {
                        Label = "Pad",
                        Value = _val.Value,
                        ValueChanged = v => _val.Value = v,
                        Unit = _unit.Value,
                        UnitChanged = u => _unit.Value = u,
                        Units = ["px", "%", "rem"],
                        Minimum = 0,
                        ResetValue = 24,
                        OnCommit = (v, src) =>
                        {
                            _lastCommit.Value = $"Committed {v:0.##}{_unit.Value} via {src}";
                            Toasts?.Show("Committed", _lastCommit.Value, ToastTone.Info, 1400);
                        },
                        Class = "w-full",
                    },
                    new UIText(_lastCommit.Value) { Class = "text-xs text-secondary text-center" },
                ],
            };
        }
    }

    private sealed partial class Track1TokenTextEditorHeroDemo : Component
    {
        private readonly State<string> _text = new("Run /deploy on $CLUSTER with $REGION");
        private readonly State<IReadOnlyList<TokenSpan>> _tokens = new([
            new TokenSpan("Command", "deploy", "deploy", 4, 11),
            new TokenSpan("Variable", "cluster", "CLUSTER", 15, 23),
            new TokenSpan("Variable", "region", "REGION", 29, 36),
        ]);
        private readonly State<string> _triggerStatus = new("Type / or $ to open a live trigger query.");
        private readonly State<string> _submitted = new("");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[500px] flex-col gap-3",
                Children =
                [
                    new TokenTextEditor
                    {
                        Text = _text.Value,
                        TextChanged = t => _text.Value = t,
                        Tokens = _tokens.Value,
                        TokensChanged = ts => _tokens.Value = ts,
                        Triggers = [new TokenTrigger('/', "Command"), new TokenTrigger('$', "Variable")],
                        TriggerChanged = state =>
                        {
                            _triggerStatus.Value = state is null
                                ? "No active trigger — type / or $."
                                : $"Active trigger: {state.Trigger.Kind} ('{state.Trigger.Symbol}') query=\"{state.Query}\"";
                        },
                        OnSubmit = (text, tokens) =>
                        {
                            _submitted.Value = $"Submitted \"{text}\" with {tokens.Count} token(s)";
                            Toasts?.Show("Workflow queued", $"{tokens.Count} structured token(s)", ToastTone.Success, 1800);
                        },
                        Class = "w-full",
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2 text-xs text-secondary",
                        Children =
                        [
                            new UIText(_triggerStatus.Value),
                            string.IsNullOrEmpty(_submitted.Value)
                                ? new Fragment([])
                                : new UIText(_submitted.Value) { Class = "font-medium text-accent" },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track1OnScreenKeyboardHeroDemo : Component
    {
        private readonly State<string> _preset = new("qwerty");
        private readonly State<string> _buffer = new("Arc Studio");
        private readonly State<OnScreenKeyboardShiftState> _shift = new(OnScreenKeyboardShiftState.Off);

        protected override Node Build()
        {
            var preset = _preset.Value switch
            {
                "numeric" => OnScreenKeyboardPreset.Numeric,
                "signed" => OnScreenKeyboardPreset.SignedNumeric,
                "digits" => OnScreenKeyboardPreset.Digits,
                _ => OnScreenKeyboardPreset.Qwerty,
            };

            return new Div
            {
                Class = "flex w-full max-w-[560px] flex-col gap-3",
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
                                Value = _preset.Value,
                                ValueChanged = v => _preset.Value = v,
                                Options =
                                [
                                    new("qwerty", "QWERTY"),
                                    new("numeric", "Numeric"),
                                    new("signed", "Signed"),
                                    new("digits", "Digits"),
                                ],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => _buffer.Value = "",
                                Children = [new UIText("Clear")],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between rounded-control border border-border bg-surface px-3.5 py-2.5 font-mono text-sm text-foreground",
                        Children =
                        [
                            new UIText(string.IsNullOrEmpty(_buffer.Value) ? "Tap keys below…" : _buffer.Value)
                            {
                                Class = string.IsNullOrEmpty(_buffer.Value) ? "text-muted" : "text-foreground",
                            },
                            new Badge { Variant = BadgeVariant.Default, Children = [new UIText($"Shift: {_shift.Value}")] },
                        ],
                    },
                    new OnScreenKeyboard
                    {
                        Preset = preset,
                        ShiftState = _shift.Value,
                        ShiftStateChanged = s => _shift.Value = s,
                        OnKeyInvoked = (key, text) =>
                        {
                            if (key.Kind == OnScreenKeyboardKeyKind.Backspace)
                            {
                                if (_buffer.Value.Length > 0) _buffer.Value = _buffer.Value[..^1];
                            }
                            else if (key.Kind == OnScreenKeyboardKeyKind.Space)
                            {
                                _buffer.Value += " ";
                            }
                            else if (!string.IsNullOrEmpty(text))
                            {
                                _buffer.Value += text;
                            }
                        },
                    },
                ],
            };
        }
    }

    private sealed partial class Track1OnScreenKeyboardPinDemo : Component
    {
        private readonly State<string> _pin = new("42");

        protected override Node Build()
        {
            var dots = new NodeList();
            for (int i = 0; i < 6; i++)
            {
                bool filled = i < _pin.Value.Length;
                dots.Add(new Div
                {
                    Class = filled
                        ? "flex size-9 items-center justify-center rounded-control border border-accent bg-accent/10 font-mono text-sm font-semibold text-foreground"
                        : "flex size-9 items-center justify-center rounded-control border border-border bg-surface font-mono text-sm text-muted",
                    Children = [new UIText(filled ? _pin.Value[i].ToString() : "•")],
                });
            }

            return new Div
            {
                Class = "flex w-full max-w-[320px] flex-col items-center gap-3",
                Children =
                [
                    new Div { Class = "flex items-center gap-2", Children = dots },
                    new OnScreenKeyboard
                    {
                        Preset = OnScreenKeyboardPreset.Digits,
                        OnKeyInvoked = (key, text) =>
                        {
                            if (key.Kind == OnScreenKeyboardKeyKind.Backspace)
                            {
                                if (_pin.Value.Length > 0) _pin.Value = _pin.Value[..^1];
                            }
                            else if (!string.IsNullOrEmpty(text) && _pin.Value.Length < 6)
                            {
                                _pin.Value += text;
                            }
                        },
                    },
                ],
            };
        }
    }
}
