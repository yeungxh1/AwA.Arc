using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    private static void RegisterHeadersFootersPages(Dictionary<string, ComponentPageSpec> map)
    {
        // 1. SiteHeader
        map["site-header"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Site header",
                    "Switch between Mega menu, Simple, and Centered layouts. Hover Product or Resources to open the spring-height mega panel, scroll the sample page below to trigger the solid header transition, and click destinations to move the morphing active indicator.",
                    _ => new SiteHeaderPreviewDemo(),
                    """
                    using AwA.Arc.Blocks;

                    new SiteHeader
                    {
                        Variant = SiteHeaderVariant.Mega,
                        BrandName = "Arc",
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Simple · Custom brand & links",
                    "Minimal top bar with custom brand name, three flat links, and primary CTA.",
                    _ => new Div
                    {
                        Class = "rounded-[20px] border border-border bg-background overflow-hidden",
                        Children =
                        [
                            new SiteHeader
                            {
                                Variant = SiteHeaderVariant.Simple,
                                BrandName = "Northwind Docs",
                                PrimaryActionLabel = "Open app",
                                IsSecondaryActionVisible = false,
                                InitialCurrent = "guides",
                                Items =
                                [
                                    new("guides", "Guides", "https://example.com/guides"),
                                    new("reference", "Reference", "https://example.com/reference"),
                                    new("blog", "Blog", "https://example.com/blog"),
                                ],
                            },
                        ],
                    },
                    """
                    new SiteHeader
                    {
                        Variant = SiteHeaderVariant.Simple,
                        BrandName = "Northwind Docs",
                        Items = docsItems,
                    };
                    """),
                new ComponentDemoSection(
                    "Events",
                    "Subscribe to OnNavigate to handle brand clicks, panel destinations, featured cards, and actions.",
                    _ => new SiteHeaderEventsDemo(),
                    """
                    new SiteHeader
                    {
                        OnNavigate = e => Log($"Opened {e.Label} ({e.Kind})"),
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow container",
                    "Below 760px the navigation collapses into a 40×40 menu toggle that reveals the accordion sheet.",
                    _ => new Div
                    {
                        Class = "max-w-[420px] mx-auto w-full rounded-[20px] border border-border bg-background overflow-hidden min-h-[420px]",
                        Children = [new SiteHeader { CompactLayout = true }],
                    },
                    """
                    new SiteHeader
                    {
                        CompactLayout = true,
                    };
                    """),
            ],
            [
                new("Variant", "SiteHeaderVariant", "Mega", "Mega (spring panels), Simple (flat links), or Centered (pill nav)."),
                new("BrandName", "string", "\"Arc\"", "Brand name beside the Arc arch mark."),
                new("Items", "IReadOnlyList<SiteHeaderItem>?", "DefaultItems (4)", "Top-level items with optional mega-panel links and 16:10 feature card."),
                new("PrimaryActionLabel", "string", "\"Get Arc\"", "Primary action label on the right."),
                new("SecondaryActionLabel", "string", "\"Sign in\"", "Secondary action label (wide layout)."),
                new("Scroller", "ScrollController?", "null", "Optional external scroll container to follow for the solid-on-scroll transition."),
                new("CollapseBelow", "double", "760", "Width below which navigation automatically folds into the menu sheet (0 disables)."),
                new("CompactLayout", "bool", "false", "Forces the mobile Menu/X accordion sheet regardless of container width."),
                new("OnNavigate", "Action<SiteHeaderNavigateEventArgs>?", "null", "Raised on brand, nav item, panel link, feature card, or action click."),
            ]);

        // 2. SiteFooter
        map["site-footer"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Site footer",
                    "Switch between Columns (with inline validated newsletter), Minimal (quiet two-row bar), and Logo (closing with the oversized, bottom-cropped, vertically fading Arc brand arch).",
                    _ => new SiteFooterPreviewDemo(),
                    """
                    using AwA.Arc.Blocks;

                    new SiteFooter
                    {
                        Variant = SiteFooterVariant.Columns,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom brand & status",
                    "Replace columns, tagline, links, and status tone (Success / Warning / Danger).",
                    _ => new Div
                    {
                        Class = "rounded-[20px] border border-border bg-background overflow-hidden",
                        Children =
                        [
                            new SiteFooter
                            {
                                Variant = SiteFooterVariant.Columns,
                                ShowTopBorder = false,
                                BrandName = "Northwind",
                                Tagline = "Dispatch and routing infrastructure built for real-world fleets.",
                                StatusLabel = "EU-West degraded",
                                StatusTone = SiteStatusTone.Warning,
                                IsNewsletterVisible = false,
                                Columns =
                                [
                                    new("Platform", [new("Dispatch"), new("Fleet telemetry"), new("Route API")]),
                                    new("Company", [new("About"), new("Security"), new("Status", IsExternal: true)]),
                                ],
                            },
                        ],
                    },
                    """
                    new SiteFooter
                    {
                        BrandName = "Northwind",
                        StatusLabel = "EU-West degraded",
                        StatusTone = SiteStatusTone.Warning,
                        Columns = customColumns,
                    };
                    """),
                new ComponentDemoSection(
                    "Subscribe handler (fail then succeed)",
                    "Attach SubscribeAsync to control server validation: the first submission fails with an error message, and retrying succeeds.",
                    _ => new SiteFooterSubscribeDemo(),
                    """
                    new SiteFooter
                    {
                        SubscribeAsync = async (email, ct) =>
                        {
                            await Task.Delay(700, ct);
                            if (firstAttempt) throw new InvalidOperationException();
                        },
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow container",
                    "Below 520px the link columns wrap into a clean two-column grid and the legal bar stacks.",
                    _ => new Div
                    {
                        Class = "max-w-[440px] mx-auto w-full rounded-[20px] border border-border bg-background overflow-hidden",
                        Children = [new SiteFooter { CompactLayout = true, ShowTopBorder = false }],
                    },
                    """
                    new SiteFooter
                    {
                        CompactLayout = true,
                    };
                    """),
            ],
            [
                new("Variant", "SiteFooterVariant", "Columns", "Columns (with newsletter), Minimal (two rows), or Logo (oversized fading arch)."),
                new("BrandName", "string", "\"Arc\"", "Brand name in the intro and copyright line."),
                new("Columns", "IReadOnlyList<SiteFooterColumn>?", "DefaultColumns (3)", "Product, Resources, and Company columns."),
                new("IsNewsletterVisible", "bool", "true", "Shows the inline validated newsletter form in Columns variant."),
                new("SubscribeAsync", "Func<string, CancellationToken, Task>?", "null", "Optional async handler (defaults to 900ms simulated subscribe)."),
                new("StatusTone", "SiteStatusTone", "Success", "Success (green), Warning (amber), or Danger (red) dot with 3px halo."),
            ]);

        // 3. CtaSection
        map["cta-section"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "CTA section",
                    "Switch between Centered (tinted closing card with overlapping portraits), Split (two-column layout beside the self-completing Northwind workspace setup card), and Banner (single-line dismissible strip with smooth spring height collapse).",
                    _ => new CtaSectionPreviewDemo(),
                    """
                    using AwA.Arc.Blocks;

                    new CtaSection
                    {
                        Variant = CtaVariant.Centered,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Split · Self-completing setup card",
                    "Watch Northwind create the workspace, import 214 issues, and invite 4 teammates automatically (or click Replay).",
                    _ => new CtaSectionSplitReplayDemo(),
                    """
                    new CtaSection
                    {
                        Variant = CtaVariant.Split,
                        SetupWorkspace = "Northwind",
                    };
                    """),
                new ComponentDemoSection(
                    "Custom visual",
                    "Pass any custom Node into Visual to replace the default setup card inside the Split stage.",
                    _ => new Div
                    {
                        Class = "rounded-[20px] border border-border bg-background overflow-hidden",
                        Children =
                        [
                            new CtaSection
                            {
                                Variant = CtaVariant.Split,
                                Title = "Deploy straight from your branch",
                                Description = "Preview links, instant rollbacks, and zero-downtime cuts built into every pull request.",
                                Visual = new Div
                                {
                                    Class = "w-full max-w-[340px] rounded-[20px] border border-border bg-surface-raised p-5 shadow-raised flex flex-col gap-3",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex items-center justify-between",
                                            Children =
                                            [
                                                new UIText("main · 4a8f12c") { Class = "text-xs font-medium text-foreground tabular-nums" },
                                                new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("Live")] },
                                            ],
                                        },
                                        new Div
                                        {
                                            Class = "grid grid-cols-3 gap-2 pt-1",
                                            Children =
                                            [
                                                StatTile("P95", "18 ms"),
                                                StatTile("Regions", "24"),
                                                StatTile("Uptime", "99.99%"),
                                            ],
                                        },
                                    ],
                                },
                            },
                        ],
                    },
                    """
                    new CtaSection
                    {
                        Variant = CtaVariant.Split,
                        Visual = deploymentStatusCard,
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow container",
                    "Stacks actions full-width and tightens padding below 560px.",
                    _ => new Div
                    {
                        Class = "max-w-[420px] mx-auto w-full rounded-[20px] border border-border bg-background overflow-hidden",
                        Children = [new CtaSection { Variant = CtaVariant.Centered, CompactLayout = true }],
                    },
                    """
                    new CtaSection
                    {
                        Variant = CtaVariant.Centered,
                        CompactLayout = true,
                    };
                    """),
            ],
            [
                new("Variant", "CtaVariant", "Centered", "Centered, Split (with self-completing setup card), or Banner (dismissible)."),
                new("PrimaryAction / SecondaryAction", "CtaAction?", "Variant defaults", "In-place confirmation toggle when Href is null."),
                new("SetupWorkspace", "string", "\"Northwind\"", "Workspace name & initial mark on the Split setup card."),
                new("Visual", "Node?", "null (setup card)", "Optional custom Node replacing the Split setup card."),
                new("IsDismissible", "bool", "false", "Shows dismiss button on Banner with smooth spring height collapse."),
                new("Dismiss() / Show() / ReplaySetup()", "methods", "—", "Programmatic control of banner visibility and setup card replay."),
            ]);

        // 4. NewsletterSignup
        map["newsletter-signup"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Newsletter signup",
                    "Switch between Inline and Card layouts, toggle 'Fail the next send' to test the 360ms capsule shake and retry state, or enter any email to watch personalized Issue 149 of Margins drop onto the front of the stack and bump the reader count to 12,481.",
                    _ => new NewsletterSignupPreviewDemo(),
                    """
                    using AwA.Arc.Blocks;

                    new NewsletterSignup
                    {
                        Variant = NewsletterVariant.Inline,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Card variant",
                    "Self-contained 460px card with a cropped Margins issue-stack tray at the top and reader count below.",
                    _ => new Div
                    {
                        Class = "rounded-[20px] border border-border bg-background overflow-hidden",
                        Children = [new NewsletterSignup { Variant = NewsletterVariant.Card }],
                    },
                    """
                    new NewsletterSignup
                    {
                        Variant = NewsletterVariant.Card,
                    };
                    """),
                new ComponentDemoSection(
                    "Form only",
                    "Hide both the publication stack and reader row for a focused single-column signup band.",
                    _ => new Div
                    {
                        Class = "rounded-[20px] border border-border bg-background overflow-hidden",
                        Children =
                        [
                            new NewsletterSignup
                            {
                                IsPublicationVisible = false,
                                IsReadersVisible = false,
                            },
                        ],
                    },
                    """
                    new NewsletterSignup
                    {
                        IsPublicationVisible = false,
                        IsReadersVisible = false,
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow container",
                    "Stacks the email input and submit pill vertically at full width below 520px.",
                    _ => new Div
                    {
                        Class = "max-w-[380px] mx-auto w-full rounded-[20px] border border-border bg-background overflow-hidden",
                        Children = [new NewsletterSignup { CompactLayout = true }],
                    },
                    """
                    new NewsletterSignup
                    {
                        CompactLayout = true,
                    };
                    """),
            ],
            [
                new("Variant", "NewsletterVariant", "Inline", "Inline (two-column with issue stack) or Card (460px card with top tray)."),
                new("Publication", "NewsletterPublication?", "DefaultPublication (Margins)", "Margins issues 146–149 with procedural story thumbnails."),
                new("ReaderCount", "int", "12480", "Displayed reader count; increments to +1 with ', including you' on signup."),
                new("SubscribeAsync", "Func<string, CancellationToken, Task>?", "null", "Optional async handler; throwing triggers 360ms shake and 'Try again'."),
                new("Reset()", "method", "—", "Resets back to Idle ('Use a different email')."),
            ]);

        // 5. FooterMarquee
        map["footer-marquee"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Footer marquee",
                    "Northwind editorial footer with live Zurich clock, 4 navigation columns with badges, Pause/Play & Back-to-top controls, and a full-bleed kinetic wordmark strip with rotating 4-point stars—hover to slow down, drag & fling horizontally with momentum, or scroll over the strip to accelerate and lean.",
                    _ => new Div
                    {
                        Class = "rounded-[20px] border border-border bg-background overflow-hidden",
                        Children = [new FooterMarquee { ShowTopBorder = false }],
                    },
                    """
                    using AwA.Arc.Blocks;

                    new FooterMarquee();
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom brand · Solstice (Tokyo)",
                    "Customize wordmark, tagline, live Tokyo clock, custom dot separator, cruise speed, and event logging.",
                    _ => new FooterMarqueeCustomBrandDemo(),
                    """
                    new FooterMarquee
                    {
                        Wordmark = "SOLSTICE",
                        Tagline = "Design systems and runtime tools for calm desktop applications.",
                        Company = "Solstice Systems",
                        Location = new("Tokyo", "Asia/Tokyo"),
                        SeparatorText = " · ",
                        BaseSpeed = 54,
                        IsBackToTopVisible = false,
                    };
                    """),
                new ComponentDemoSection(
                    "Reduced motion",
                    "Under Reduced motion the strip settles into a single centered upright wordmark with zero idle timers and hides the Pause button.",
                    _ => new Div
                    {
                        Class = "rounded-[20px] border border-border bg-background overflow-hidden",
                        Children =
                        [
                            new FooterMarquee
                            {
                                ShowTopBorder = false,
                                MotionLevel = ArcMotionLevel.Reduced,
                            },
                        ],
                    },
                    """
                    new FooterMarquee
                    {
                        MotionLevel = ArcMotionLevel.Reduced,
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow container",
                    "Stacks brand intro above a two-column link grid with a compact marquee strip.",
                    _ => new Div
                    {
                        Class = "max-w-[440px] mx-auto w-full rounded-[20px] border border-border bg-background overflow-hidden",
                        Children = [new FooterMarquee { CompactLayout = true, ShowTopBorder = false }],
                    },
                    """
                    new FooterMarquee
                    {
                        CompactLayout = true,
                    };
                    """),
            ],
            [
                new("Wordmark", "string", "\"Northwind\"", "Oversized kinetic wordmark repeated across the full-bleed strip."),
                new("Location", "FooterMarqueeLocation?", "Zurich (Europe/Zurich)", "Headquarters city and live local time zone clock."),
                new("Columns", "IReadOnlyList<FooterMarqueeColumn>?", "DefaultColumns (4)", "Product, Solutions, Resources, and Company columns with badges."),
                new("BaseSpeed / HoverSpeedFactor", "double", "68 / 0.18", "Cruise speed (px/s) and smooth hover slowdown multiplier."),
                new("MaxSkewDegrees / ScrollBoost", "double", "12 / 1.8", "Velocity-coupled horizontal lean angle and scroll acceleration gain."),
                new("IsDraggable", "bool", "true", "Enables 1:1 horizontal drag scrub and momentum fling."),
            ]);
    }

    private static Node StatTile(string label, string value) => new Div
    {
        Class = "rounded-[12px] border border-border-subtle bg-surface-muted/60 px-3 py-2 flex flex-col gap-0.5",
        Children =
        [
            new UIText(label) { Class = "text-[11px] text-muted" },
            new UIText(value) { Class = "text-[14px] font-semibold text-foreground tabular-nums" },
        ],
    };

    private sealed partial class SiteHeaderPreviewDemo : Component
    {
        private static readonly SegmentedOption[] s_variants =
        [
            new("mega", "Mega menu"),
            new("simple", "Simple"),
            new("centered", "Centered"),
        ];

        private readonly State<string> _variant = new("mega");
        private readonly State<string> _sectionTitle = new("Product");
        private readonly State<string> _status = new("Hover Product or Resources, or scroll the frame below.");
        private readonly State<bool> _scrolledDown = new(false);
        private readonly ScrollController _scroller = new();

        protected override void OnMount()
        {
            base.OnMount();
            _scroller.Scrolled += OnDemoScrolled;
        }

        protected override void OnUnmount()
        {
            _scroller.Scrolled -= OnDemoScrolled;
            base.OnUnmount();
        }

        private void OnDemoScrolled(ScrollEvent _)
        {
            bool next = _scroller.OffsetY > 8.0;
            if (next != _scrolledDown.Peek()) _scrolledDown.Value = next;
        }

        protected override Node Build()
        {
            string v = _variant.Value;
            var variantEnum = v switch
            {
                "simple" => SiteHeaderVariant.Simple,
                "centered" => SiteHeaderVariant.Centered,
                _ => SiteHeaderVariant.Mega,
            };
            bool scrolled = _scrolledDown.Value;

            var scrollToggle = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border bg-surface hover:bg-surface-muted text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    bool next = _scroller.OffsetY <= 8.0;
                    _scroller.JumpTo(0, next ? 96 : 0);
                },
                Children = [new UIText(scrolled ? "Scroll to top (transparent)" : "Scroll down (solid header)")],
            };
            scrollToggle.Attributes["type"] = "button";

            var blockRows = new NodeList(5);
            for (int r = 0; r < 5; r++)
            {
                blockRows.Add(new Div
                {
                    Class = "grid grid-cols-3 gap-3",
                    Children =
                    [
                        new Div { Class = "h-[88px] rounded-[16px] bg-surface-muted" },
                        new Div { Class = "h-[88px] rounded-[16px] bg-surface-muted" },
                        new Div { Class = "h-[88px] rounded-[16px] bg-surface-muted" },
                    ],
                });
            }

            return new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Options = s_variants,
                                Value = v,
                                OnValueChange = next => _variant.Value = next,
                            },
                            scrollToggle,
                        ],
                    },
                    new Div
                    {
                        Class = "rounded-[20px] border border-border bg-background overflow-y-auto flex flex-col h-[420px]",
                        ScrollController = _scroller,
                        Children =
                        [
                            new SiteHeader
                            {
                                Variant = variantEnum,
                                OnNavigate = e =>
                                {
                                    _status.Value = $"Opened {e.Label} ({e.Kind})";
                                    if (!string.IsNullOrEmpty(e.Section))
                                        _sectionTitle.Value = char.ToUpperInvariant(e.Section[0]) + e.Section[1..];
                                },
                            },
                            new Div
                            {
                                Class = "px-6 pt-12 pb-10 flex flex-col items-center justify-center bg-surface-muted/35 border-b border-border-subtle shrink-0",
                                Children =
                                [
                                    new UIText(_sectionTitle.Value) { Class = "text-[32px] font-medium tracking-[-0.03em] text-foreground" },
                                    new UIText(_status.Value) { Class = "mt-2 text-xs text-muted" },
                                ],
                            },
                            new Div
                            {
                                Class = "p-6 flex flex-col gap-3 shrink-0",
                                Children = blockRows,
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class SiteHeaderEventsDemo : Component
    {
        private readonly State<string> _log = new("Click any brand, nav item, panel link, or action button.");

        protected override Node Build() => new Div
        {
            Class = "flex flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "rounded-[20px] border border-border bg-background overflow-hidden min-h-[380px] flex flex-col",
                    Children =
                    [
                        new SiteHeader
                        {
                            BrandName = "Studio",
                            OnNavigate = e => _log.Value = $"Navigate → Label=\"{e.Label}\", Section=\"{e.Section ?? "—"}\", Kind={e.Kind}",
                        },
                    ],
                },
                new UIText(_log.Value) { Class = "text-xs text-muted text-center" },
            ],
        };
    }

    private sealed partial class SiteFooterPreviewDemo : Component
    {
        private static readonly SegmentedOption[] s_variants =
        [
            new("columns", "Columns"),
            new("minimal", "Minimal"),
            new("logo", "Logo"),
        ];

        private readonly State<string> _variant = new("columns");
        private readonly State<string> _log = new("Click any footer link or try the inline newsletter signup.");

        protected override Node Build()
        {
            string v = _variant.Value;
            var variantEnum = v switch
            {
                "minimal" => SiteFooterVariant.Minimal,
                "logo" => SiteFooterVariant.Logo,
                _ => SiteFooterVariant.Columns,
            };

            return new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Options = s_variants,
                                Value = v,
                                OnValueChange = next => _variant.Value = next,
                            },
                            new UIText(_log.Value) { Class = "text-xs text-muted" },
                        ],
                    },
                    new Div
                    {
                        Class = "rounded-[20px] border border-border bg-background overflow-hidden",
                        Children =
                        [
                            new SiteFooter
                            {
                                Key = v,
                                Variant = variantEnum,
                                ShowTopBorder = false,
                                OnNavigate = e => _log.Value = $"Opened {e.Link.Label} ({e.Kind})",
                                OnSubscribed = email => _log.Value = $"Subscribed {email}",
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class SiteFooterSubscribeDemo : Component
    {
        private int _attempt;
        private readonly State<string> _log = new("First submit simulates a server failure; submit again to succeed.");

        protected override Node Build() => new Div
        {
            Class = "flex flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "rounded-[20px] border border-border bg-background overflow-hidden",
                    Children =
                    [
                        new SiteFooter
                        {
                            Variant = SiteFooterVariant.Columns,
                            ShowTopBorder = false,
                            SubscribeAsync = async (email, ct) =>
                            {
                                await Task.Delay(700, ct);
                                if (++_attempt % 2 == 1)
                                {
                                    _log.Value = $"Attempt #{_attempt} failed for {email} — try submitting again.";
                                    throw new InvalidOperationException("Simulated failure");
                                }
                                _log.Value = $"Attempt #{_attempt} succeeded for {email}.";
                            },
                        },
                    ],
                },
                new UIText(_log.Value) { Class = "text-xs text-muted text-center" },
            ],
        };
    }

    private sealed partial class CtaSectionPreviewDemo : Component
    {
        private static readonly SegmentedOption[] s_variants =
        [
            new("centered", "Centered"),
            new("split", "Split"),
            new("banner", "Banner"),
        ];

        private readonly State<string> _variant = new("centered");
        private readonly State<bool> _bannerDismissed = new(false);

        protected override Node Build()
        {
            string v = _variant.Value;
            var variantEnum = v switch
            {
                "split" => CtaVariant.Split,
                "banner" => CtaVariant.Banner,
                _ => CtaVariant.Centered,
            };

            Node frameChild;
            if (variantEnum == CtaVariant.Banner && _bannerDismissed.Value)
            {
                var restoreBtn = new UIButton
                {
                    Class = "h-9 px-4 rounded-control border border-border bg-surface text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => _bannerDismissed.Value = false,
                    Children = [new UIText("Show the banner again")],
                };
                restoreBtn.Attributes["type"] = "button";
                frameChild = new Div
                {
                    Class = "min-h-[104px] p-6 flex items-center justify-center",
                    Children = [restoreBtn],
                };
            }
            else
            {
                frameChild = new CtaSection
                {
                    Key = $"{v}-{_bannerDismissed.Value}",
                    Variant = variantEnum,
                    IsDismissible = variantEnum == CtaVariant.Banner,
                    OnDismiss = () => _bannerDismissed.Value = true,
                };
            }

            return new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new SegmentedControl
                    {
                        Options = s_variants,
                        Value = v,
                        OnValueChange = next => { _variant.Value = next; _bannerDismissed.Value = false; },
                    },
                    new Div
                    {
                        Class = "rounded-[20px] border border-border bg-background overflow-hidden",
                        Children = [frameChild],
                    },
                ],
            };
        }
    }

    private sealed partial class CtaSectionSplitReplayDemo : Component
    {
        private CtaSection? _cta;

        protected override Node Build()
        {
            var replayBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border bg-surface hover:bg-surface-muted text-xs font-medium text-foreground cursor-pointer",
                OnClick = _ => _cta?.ReplaySetup(),
                Children = [new UIText("↻ Replay setup timeline")],
            };
            replayBtn.Attributes["type"] = "button";

            return new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText("Setup steps complete automatically at 520ms, 1140ms, and 1760ms.") { Class = "text-xs text-muted" },
                            replayBtn,
                        ],
                    },
                    new Div
                    {
                        Class = "rounded-[20px] border border-border bg-background overflow-hidden",
                        Children =
                        [
                            new CtaSection
                            {
                                Variant = CtaVariant.Split,
                                OnReady = c => _cta = c,
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class NewsletterSignupPreviewDemo : Component
    {
        private static readonly SegmentedOption[] s_variants =
        [
            new("inline", "Inline"),
            new("card", "Card"),
        ];

        private readonly State<string> _variant = new("inline");
        private readonly State<bool> _failNext = new(false);

        protected override Node Build()
        {
            string v = _variant.Value;
            bool failNext = _failNext.Value;

            var failToggle = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex items-center gap-2 h-8 px-3 rounded-full border text-xs font-medium cursor-pointer transition-colors",
                    failNext
                        ? "border-danger/50 bg-danger/10 text-danger"
                        : "border-border bg-surface text-secondary hover:bg-surface-muted"),
                OnClick = _ => _failNext.Value = !_failNext.Peek(),
                Children =
                [
                    new Div { Class = failNext ? "size-2 rounded-full bg-danger" : "size-2 rounded-full bg-border-strong" },
                    new UIText("Fail the next send"),
                ],
            };
            failToggle.Attributes["type"] = "button";

            return new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Options = s_variants,
                                Value = v,
                                OnValueChange = next => _variant.Value = next,
                            },
                            failToggle,
                        ],
                    },
                    new Div
                    {
                        Class = "rounded-[20px] border border-border bg-background overflow-hidden",
                        Children =
                        [
                            new NewsletterSignup
                            {
                                Key = v,
                                Variant = v == "card" ? NewsletterVariant.Card : NewsletterVariant.Inline,
                                SubscribeAsync = async (_, ct) =>
                                {
                                    await Task.Delay(900, ct);
                                    if (_failNext.Peek())
                                    {
                                        _failNext.Value = false;
                                        throw new InvalidOperationException("Simulated send failure");
                                    }
                                },
                            },
                        ],
                    },
                    new UIText("Subscribing is simulated in this preview. Nothing is sent.") { Class = "text-xs text-muted text-center" },
                ],
            };
        }
    }

    private sealed partial class FooterMarqueeCustomBrandDemo : Component
    {
        private readonly State<string> _log = new("Click any link or drag and fling the wordmark strip.");

        protected override Node Build() => new Div
        {
            Class = "flex flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "rounded-[20px] border border-border bg-background overflow-hidden",
                    Children =
                    [
                        new FooterMarquee
                        {
                            ShowTopBorder = false,
                            Wordmark = "SOLSTICE",
                            Tagline = "Design systems and runtime tools for calm desktop applications.",
                            Company = "Solstice Systems",
                            Location = new("Tokyo", "Asia/Tokyo"),
                            SeparatorText = " · ",
                            BaseSpeed = 54,
                            IsBackToTopVisible = false,
                            OnNavigate = e => _log.Value = $"Opened {e.Link.Label} ({e.Section})",
                        },
                    ],
                },
                new UIText(_log.Value) { Class = "text-xs text-muted text-center" },
            ],
        };
    }
}
