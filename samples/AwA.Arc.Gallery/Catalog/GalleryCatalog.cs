using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Blocks;

namespace AwA.Arc.Gallery.Catalog;

/// <summary>
/// Complete catalog of AwA.Arc organized into uiarc.dev's top-level sidebar sections
/// (Docs, Components, Blocks, Screens, Special components) and sub-categories, with every
/// individual component, AI widget, special component, block, and full-page screen exposed as its own menu item.
/// </summary>
public static class GalleryCatalog
{
    public static IReadOnlyList<GalleryEntry> Docs { get; } =
    [
        new("getting-started", "GettingStarted", "Getting started", "Docs", "Docs",
            "Install AwA.Arc, register the Tailwind v4 theme sheet, and attach ArcTheme to your UIRoot.",
            IsDoc: true, IsArc: false, SectionCode: "Docs", SectionTitle: "Docs"),
        new("design-tokens", "DesignTokens", "Design tokens", "Docs", "Docs",
            "Semantic OKLCH color ramps, 8 accent presets, elevation shadows, radii, and density scales.",
            IsDoc: true, IsArc: false, SectionCode: "Docs", SectionTitle: "Docs"),
        new("motion-and-corners", "MotionAndCorners", "Motion & corners", "Docs", "Docs",
            "Physical damped-harmonic springs, CSS linear() curves, Full/Reduced/Off levels, and AwA.Arc.Themes.Corners.",
            Package: "AwA.Arc.Themes.Corners", IsDoc: true, IsArc: false, SectionCode: "Docs", SectionTitle: "Docs"),
        new("pixel-theme", "ArcPixelPresets", "Pixel theme", "Docs", "Docs",
            "Retro Sweetie-16 light/dark pixel palettes, square corners, zero-blur hard shadows, and crisp pixel rendering via AwA.Arc.Themes.Pixel.",
            Package: "AwA.Arc.Themes.Pixel", IsDoc: true, IsArc: false, SectionCode: "Docs", SectionTitle: "Docs"),
        new("localization", "ArcLocalization", "Localization", "Docs", "Docs",
            "Per-package embedded en/zh-Hans JSON catalogs via ArcLocalization.AddArcLocalization and InvariantGlobalization-safe culture fallback.",
            Package: "AwA.Arc.Core", IsDoc: true, IsArc: false, SectionCode: "Docs", SectionTitle: "Docs"),
    ];

    public static IReadOnlyList<GallerySection> Sections { get; } = BuildSections();

    public static IReadOnlyList<GalleryCategory> Categories { get; } =
        Sections.SelectMany(s => s.Categories).ToArray();

    private static GallerySection[] BuildSections()
    {
        // 1. Components section (uiarc.dev's 23 core groups + AwA.Arc desktop & mobile ecosystem groups)
        GalleryCategory[] componentCategories =
        [
            Cat("Buttons", "Buttons", "Components", "Components", "Components",
                E("button", "Button", "Button", "Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state."),
                E("action-button", "ActionButton", "Action button", "Stateful action trigger that transitions smoothly through idle, loading, success and error feedback."),
                E("action-swap", "ActionSwap", "Action swap", "Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold."),
                E("confirm-morph", "ConfirmMorph", "Confirm morph", "In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts."),
                E("cart-fly", "CartFly", "Cart fly", "Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits."),
                E("button-group", "ButtonGroup", "Button group", "Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight."),
                E("floating-button-group", "FloatingButtonGroup", "Floating button group", "Quiet floating toolbar tray with one P7 morphing highlight gliding between actions and shortcut tooltips."),
                E("expanding-button-group", "ExpandingButtonGroup", "Expanding button group", "Compact icon pill where the hovered or focused action expands its label on a morph spring and confirms in place."),
                E("copy-button", "CopyButton", "Copy button", "Copies text to the clipboard and morphs its glyph into a check confirmation."),
                E("icon-morph", "IconMorph", "Icon morph", "Crossfades and rotates cleanly between two Lucide icons when toggled."),
                E("split-button", "SplitButton", "Split button", "Pairs a primary action with a secondary chevron menu for alternate commands."),
                E("theme-switcher", "ThemeSwitcher", "Theme switcher", "Toggles light and dark appearance via ArcThemeManager with an animated sun/moon icon.")),

            Cat("Gestures", "Gestures", "Components", "Components", "Components",
                E("hold-to-confirm", "HoldToConfirm", "Hold to confirm", "Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release."),
                E("reactions", "Reactions", "Reactions", "Pill reaction counters that toggle active accent state and update counts interactively."),
                E("swipe-actions", "SwipeActions", "Swipe actions", "Coordinated swipeable rows revealing leading and trailing contextual action trays."),
                E("card-stack", "CardStack", "Card stack", "Layered swipeable card deck with Pass/Keep stamps, Undo history and Reset.")),

            Cat("Menus", "Menus", "Components", "Components", "Components",
                E("dropdown-menu", "DropdownMenu", "Dropdown menu", "Elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions."),
                E("context-menu", "ContextMenu", "Context menu", "Right-click contextual action surface anchored cleanly to the pointer position."),
                E("user-menu", "UserMenu", "User menu", "Compact avatar trigger with presence dot, account header block and profile actions."),
                E("radial-menu", "RadialMenu", "Radial menu", "Circular pie command menu with self-drawn sector plate and keyboard navigation.")),

            Cat("TextFields", "Text fields", "Components", "Components", "Components",
                E("field", "Field", "Field & frame", "Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts."),
                E("form-field", "FormField", "Form field", "Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts."),
                E("input", "Input", "Input", "Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots."),
                E("textarea", "Textarea", "Textarea", "Multi-line text editor with optional max-length clamping and live character counter."),
                E("password-field", "PasswordField", "Password field", "Masked credential input with an inline show/hide eye toggle."),
                E("password-strength", "PasswordStrength", "Password strength", "Four-segment strength meter that scores complexity live with semantic status colors."),
                E("search-field", "SearchField", "Search field", "Search input with leading magnifying glass, shortcut badge and instant clear button."),
                E("search-box", "SearchBox", "Search box", "Search input paired with a non-focus-stealing anchored popup surface."),
                E("expanding-search", "ExpandingSearch", "Expanding search", "Icon button that expands into a ranked, grouped search field with match highlighting."),
                E("inline-edit", "InlineEdit", "Inline edit", "Click-to-edit text display that swaps into an inline input and commits on Enter or blur."),
                E("mention-input", "MentionInput", "Mention input", "Multi-line composer with @people and #channel suggestion popovers and structured MentionValue.")),

            Cat("SpecialInputs", "Special inputs", "Components", "Components", "Components",
                E("number-field", "NumberField", "Number field", "Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping."),
                E("quantity-morph", "QuantityMorph", "Quantity morph", "Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit."),
                E("tag-input", "TagInput", "Tag input", "Multi-value pill token editor with Enter/comma creation and Backspace removal."),
                E("shortcut-recorder", "ShortcutRecorder", "Shortcut recorder", "Captures keyboard modifier combinations and renders Arc Kbd keycap badges."),
                E("money-input", "MoneyInput", "Money input", "Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation."),
                E("phone-input", "PhoneInput", "Phone input", "International phone input with searchable country picker, national formatting and E.164 output."),
                E("scrub-input", "ScrubInput", "Scrub input", "Figma-style drag-to-scrub number field with arithmetic expression evaluation and unit cycling."),
                E("on-screen-keyboard", "OnScreenKeyboard", "On-screen keyboard", "Touch virtual keyboard with QWERTY, Numeric, SignedNumeric and Digits presets.")),

            Cat("Selects", "Selects", "Components", "Components", "Components",
                E("select", "Select", "Select", "Popover option picker with outline/ghost trigger chrome, descriptions and check indicators."),
                E("combobox", "Combobox", "Combobox", "Searchable dropdown picker with live filtering and keyboard selection."),
                E("chip-group", "ChipGroup", "Chip group", "Single or multi-select Arc pill filter chips with active accent fill."),
                E("multi-select", "MultiSelect", "Multi select", "Single-line multi-select with removable chips, +N overflow folding and optional live search."),
                E("tree-select", "TreeSelect", "Tree select", "Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search."),
                E("cascader", "Cascader", "Cascader", "Multi-column level-by-level hierarchical picker with path display and clear button."),
                E("morph-select", "MorphSelect", "Morph select", "Grouped option selector with icons, trailing metadata and automatic search."),
                E("transfer-box", "TransferBox", "Transfer box", "Dual-pane shuttle box with select-all checkboxes, filtering and move/move-all controls."),
                E("lookup", "Lookup", "Lookup", "Multi-column dropdown and modal table picker with code/name/mnemonic search, pagination, recent items, favorites and quick-create.", IsArc: false)),

            Cat("Toggles", "Toggles", "Components", "Components", "Components",
                E("switch", "Switch", "Switch", "Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch."),
                Pkg("eclipse-toggle", "EclipseToggle", "Eclipse toggle", "Cinematic solar-eclipse dark/light toggle with a 3D cratered moon sphere, recessed porcelain track, volumetric corona, and bidirectional swirling spiral particle vortex.", "AwA.Arc.EclipseToggle"),
                E("checkbox", "Checkbox", "Checkbox", "Rounded checkbox supporting checked, unchecked and indeterminate mixed states."),
                E("radio-group", "RadioGroup", "Radio group", "Mutually exclusive option list with crisp accent indicator dots."),
                E("radio-cards", "RadioCards", "Radio cards", "Rich selectable option cards with titles, descriptions, badges and active accent rings."),
                E("segmented-control", "SegmentedControl", "Segmented control", "Compact pill/rounded mode selector with an elevated active thumb."),
                E("toggle-group", "ToggleGroup", "Toggle group", "Flat toggle row supporting single-selection gliding fill and multi-selection fused pills."),
                E("enum-selector", "EnumSelector", "Enum selector", "AOT-safe enum radio and [Flags] bitmask three-state checkbox selector."),
                E("billing-toggle", "BillingToggle", "Billing toggle", "Monthly vs. annual pricing switcher with an inline savings badge."),
                E("billing-price", "BillingPrice", "Billing price", "Rolling price display with struck-through previous amount and period swap."),
                E("rating", "Rating", "Rating", "Interactive star rating control with hover preview and keyboard arrow stepping.")),

            Cat("Sliders", "Sliders", "Components", "Components", "Components",
                E("slider", "Slider", "Slider", "Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow."),
                E("elastic-slider", "ElasticSlider", "Elastic slider", "Signature Arc slider with rubber-band overscroll past ends and snappy spring return."),
                E("lens-range", "LensRange", "Lens range", "Dual-thumb dock-magnified tick range slider with fusing bubbles and presets."),
                E("range-histogram-slider", "RangeHistogramSlider", "Range histogram slider", "Binned distribution histogram integrated directly above a dual-thumb range slider."),
                E("ruler-slider", "RulerSlider", "Ruler slider", "Precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.")),

            Cat("Pickers", "Pickers", "Components", "Components", "Components",
                E("calendar", "Calendar", "Calendar", "Interactive month grid with month navigation, today highlight and accent selection pill."),
                E("date-picker", "DatePicker", "Date picker", "Formatted date trigger paired with a floating Calendar popover."),
                E("date-range-picker", "DateRangePicker", "Date range picker", "Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow."),
                E("date-period-picker", "DatePeriodPicker", "Date period picker", "Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.", IsArc: false),
                E("time-picker", "TimePicker", "Time picker", "12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts."),
                E("color-picker", "ColorPicker", "Color picker", "Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout."),
                Pkg("emoji-picker", "EmojiPicker", "Emoji picker", "Searchable 9-column emoji grid with 6 skin-tone modifiers, category tabs, recents and live preview footer.", "AwA.Arc.Pro")),

            Cat("Editors", "Editors", "Components", "Components", "Components",
                Pkg("markdown", "Markdown", "Markdown", "Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.", "AwA.Arc.Markdown"),
                Pkg("chat-thread", "ChatThread", "Chat thread", "Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.", "AwA.Arc.Chat"),
                Pkg("code-editor", "CodeEditor", "Code editor", "Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.", "AwA.Arc.Editor.Controls"),
                Pkg("diff-editor", "DiffEditor", "Diff editor", "Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.", "AwA.Arc.Editor.Controls"),
                E("token-text-editor", "TokenTextEditor", "Token text editor", "Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal."),
                E("attachment-panel", "AttachmentPanel", "Attachment panel", "Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.", IsArc: false),
                AppPkg("rich-text-viewer", "RichTextViewer", "Rich text viewer", "Lightweight read-only renderer for RichTextDocument, Markdown, HTML, and JSON with zero editing engine overhead.", "AwA.Arc.RichTextEditor"),
                AppPkg("formula-editor", "FormulaEditor", "Formula editor", "Excel-style formula editor powered by CodeEditor with live preview, variable/function picker, diagnostics, autocomplete and signature help.", "AwA.Arc.Editor.Controls"),
                E("property-grid", "PropertyGrid", "Property grid", "Categorized AOT-safe property inspector with typed inline editors and description bar."),
                E("file-dropzone", "FileDropzone", "File dropzone", "Dashed upload target with browse trigger and removable file list formatted with ArcFormatting.Bytes."),
                E("signature-pad", "SignaturePad", "Signature pad", "Freehand vector drawing pad rendered via PaintSurface + DrawingContext with undo and clear."),
                Pkg("avatar-upload", "AvatarUpload", "Avatar upload", "Circular profile photo uploader with upload progress ring and interactive 256px drag-pan & zoom crop editor.", "AwA.Arc.Pro")),

            Cat("Navigation", "Navigation", "Components", "Components", "Components",
                E("tabs", "Tabs", "Tabs", "Pill and Line tab strips coordinating active triggers and tab panels."),
                E("fluid-tab-control", "FluidTabControl", "Fluid tab control", "Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation."),
                E("breadcrumb", "Breadcrumb", "Breadcrumb", "Hierarchical path trail with chevron separators and current-page emphasis."),
                E("pagination", "Pagination", "Pagination", "Smart page selector with ellipsis collapsing and prev/next navigation."),
                Pkg("mega-menu-morph", "MegaMenuMorph", "Mega menu morph", "Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.", "AwA.Arc.Pro")),

            Cat("Expand", "Expand", "Components", "Components", "Components",
                E("accordion", "Accordion", "Accordion", "Single or multi-open disclosure sections with rotating chevrons and clean dividers."),
                E("expandable-card", "ExpandableCard", "Expandable card", "Arc surface card whose detail body toggles cleanly on header click."),
                E("expandable-text", "ExpandableText", "Expandable text", "Long copy preview with inline Show more / Show less expansion."),
                E("expandable-content", "ExpandableContent", "Expandable content", "Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle."),
                E("scroll-area", "ScrollArea", "Scroll area", "Bounded overflow scroll viewport for vertical, horizontal or dual-axis content."),
                E("resizable-panels", "ResizablePanels", "Resizable panels", "Draggable two-pane split layout with keyboard-accessible Arc grip handle.")),

            Cat("Overlays", "Overlays", "Components", "Components", "Components",
                E("dialog", "Dialog", "Dialog", "Centered modal surface with scrim backdrop, Arc surface radius and spring entrance."),
                E("drawer", "Drawer", "Drawer", "Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides."),
                E("bottom-sheet", "BottomSheet", "Bottom sheet", "Bottom-docked modal sheet with a drag handle pill and backdrop dismissal."),
                E("popover", "Popover", "Popover", "Anchored floating panel with collision flipping and directional popup animation."),
                E("hover-card", "HoverCard", "Hover card", "Rich preview card triggered on hover/focus with configurable open and close delays."),
                E("hover-card-profile", "HoverCardProfile", "Hover card profile", "Rich user profile card with avatar, role badge, bio, stats and follow toggle."),
                E("tooltip", "Tooltip", "Tooltip", "High-contrast pill hint displayed on pointer hover or keyboard focus."),
                E("splash-screen", "SplashScreen", "Splash screen", "Launch splash overlay with brand emblem, progress bar and optional auto-close."),
                Pkg("share-access", "ShareAccess", "Share access", "Collaborative sharing panel with email invites, per-member role cycling, link scope control and Copy link.", "AwA.Arc.Pro")),

            Cat("Messages", "Messages", "Components", "Components", "Components",
                E("alert", "Alert", "Alert", "Semantic status banner supporting Neutral, Info, Success, Warning and Danger tones."),
                E("toast", "ToastStack", "Toast & stack", "FIFO reactive notification queue with auto-dismiss clock, tones and inline action buttons."),
                E("toast-card", "Toast", "Toast", "Standalone presentational and dismissible Arc toast notification card."),
                E("announcement-bar", "AnnouncementBar", "Announcement bar", "Top-level release banner with accent pill badge, CTA link and dismiss control."),
                E("cookie-consent", "CookieConsent", "Cookie consent", "Privacy consent banner with Accept all, Reject optional and granular category toggles.")),

            Cat("Progress", "Progress", "Components", "Components", "Components",
                E("progress", "Progress", "Progress", "Determinate and indeterminate linear progress track with semantic tone colors."),
                E("progress-ring", "ProgressRing", "Progress ring", "Circular progress indicator with spring sweep and indeterminate spinner mode."),
                E("skeleton", "Skeleton", "Skeleton", "Shimmering loading placeholders in rectangle, circle and multi-line text shapes."),
                E("stepper", "Stepper", "Stepper", "Horizontal or vertical multi-step workflow indicator with completed, active and error states."),
                E("wizard", "Wizard", "Wizard", "Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.", IsArc: false),
                E("onboarding-checklist", "OnboardingChecklist", "Onboarding checklist", "Collapsible onboarding progress card with ProgressRing and interactive steps."),
                E("countdown", "Countdown", "Countdown", "Live UIClock-driven countdown display with tabular digit tiles and playback controls."),
                E("usage-meter", "UsageMeter", "Usage meter", "Quota bar that shifts automatically through normal, warning and danger thresholds.")),

            Cat("Avatars", "Avatars", "Components", "Components", "Components",
                E("avatar", "Avatar", "Avatar", "Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot."),
                E("avatar-group", "AvatarGroup", "Avatar group", "Overlapping bordered avatar stack with automatic +N overflow indicator."),
                E("badge", "Badge", "Badge", "Compact pill label supporting 7 semantic variants and optional live status dots."),
                E("status-dot", "StatusDot", "Status dot", "Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph."),
                E("kbd", "Kbd", "Kbd", "Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used."),
                Pkg("presence-stack", "PresenceStack", "Presence stack", "Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.", "AwA.Arc.Pro")),

            Cat("Cards", "Cards", "Components", "Components", "Components",
                E("card", "Card", "Card", "Modular Arc surface container with Header, Title, Description, Content and Footer slots."),
                E("metric-card", "MetricCard", "Metric card", "KPI showcase tile with display metric, trend delta pill and optional sparkline footer."),
                E("metric-ticker", "MetricTicker", "Metric ticker", "Horizontal KPI telemetry strip with colored delta pills and optional auto-rotation."),
                E("empty-state", "EmptyState", "Empty state", "Centered zero-data placeholder with muted icon badge, guidance and primary CTA.")),

            Cat("Charts", "Charts", "Components", "Components", "Components",
                E("animated-counter", "AnimatedCounter", "Animated counter", "Spring-driven numeric readout powered by MotionValue and ArcFormatting."),
                E("sparkline", "Sparkline", "Sparkline", "Compact inline vector polyline with translucent area wash and accent end dot."),
                E("bar-chart", "BarChart", "Bar chart", "Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts."),
                E("line-chart", "LineChart", "Line chart", "Multi-series polyline and area chart with interactive legend toggles and hover readout."),
                E("donut-chart", "DonutChart", "Donut chart", "Segmented circular ring chart with centered metric summary and legend."),
                E("gauge", "Gauge", "Gauge", "220-degree radial arc gauge with smooth track and centered value readout."),
                E("activity-heatmap", "ActivityHeatmap", "Activity heatmap", "GitHub-style 7-row calendar contribution matrix with 5 intensity levels, legend filtering and day selection."),
                E("heatmap", "Heatmap", "Heatmap", "Generic 2D category matrix heatmap with dense/sparse data, sequential/diverging/OKLCH scales, legend band filtering and SVG/PNG export.", IsArc: false),
                E("brush-chart", "BrushChart", "Brush chart", "Focus + overview time-series chart with draggable range brush window, event annotations and zoom reset."),
                E("ridgeline", "Ridgeline", "Ridgeline", "Overlapping Gaussian KDE distribution curves with Silverman bandwidth, median markers and ridge lifting."),
                E("slope-chart", "SlopeChart", "Slope chart", "Two-period before/after slopegraph with collision-relaxed labels, directional delta tinting and isolation."),
                E("streamgraph", "Streamgraph", "Streamgraph", "Flowing stacked streamgraph supporting Wiggle, Silhouette and Zero baselines with interactive legend."),
                E("treemap", "Treemap", "Treemap", "Squarified hierarchical treemap with drill-down navigation, breadcrumb trail and proportional tiles."),
                E("waffle-chart", "WaffleChart", "Waffle chart", "Proportional unit-grid waffle chart using largest-remainder allocation and interactive legend isolation."),
                Pkg("split-bar", "SplitBar", "Split bar", "44px proportional split bar with tinted segments, 3px solid caps, hover widening and synchronized legend.", "AwA.Arc.Pro")),

            Cat("AdvancedCharts", "Advanced charts", "Components", "Components", "Components",
                Pkg("sunburst-chart", "SunburstChart", "Sunburst", "Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.", "AwA.Arc.AdvancedCharts", arcSlug: "sunburst"),
                Pkg("sankey-flow", "SankeyFlow", "Sankey flow", "Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.", "AwA.Arc.AdvancedCharts"),
                Pkg("funnel-chart", "FunnelChart", "Funnel chart", "Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.", "AwA.Arc.AdvancedCharts"),
                Pkg("radar-chart", "RadarChart", "Radar chart", "Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.", "AwA.Arc.AdvancedCharts"),
                Pkg("realtime-stream", "RealtimeStream", "Realtime stream", "Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.", "AwA.Arc.AdvancedCharts"),
                Pkg("race-bar-chart", "RaceBarChart", "Race bar chart", "Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.", "AwA.Arc.AdvancedCharts"),
                Pkg("beeswarm", "Beeswarm", "Beeswarm", "Deterministic collision-free dot distribution plot with linear/log scales, row grouping and drag brushing.", "AwA.Arc.AdvancedCharts"),
                Pkg("chord-diagram", "ChordDiagram", "Chord diagram", "Circular bilateral flow matrix diagram with quadratic-Bézier ribbons, spotlighting and group isolation.", "AwA.Arc.AdvancedCharts"),
                Pkg("wind-rose-chart", "WindRoseChart", "Wind rose chart", "Meteorological polar frequency rose with stacked speed-bin petals, calm disc and percent/count rings.", "AwA.Arc.AdvancedCharts"),
                Pkg("data-grid", "DataGrid", "Data grid", "Interactive data grid with live filtering, multi-column sorting, column visibility, density and bulk actions.", "AwA.Arc.AdvancedCharts")),

            Cat("Tables", "Tables", "Components", "Components", "Components",
                E("table", "Table", "Table", "Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.", arcSlug: "sortable-data-table"),
                E("tree-table", "TreeTable", "Tree table", "Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation."),
                E("reorderable-list", "ReorderableList", "Reorderable list", "Drag-and-drop and keyboard reorderable list with grip handles and move controls."),
                E("filter-toolbar", "FilterToolbar", "Filter toolbar", "Active filter chips paired with a two-step FilterMenu, search input and Clear all."),
                E("text-filter-box", "TextFilterBox", "Text filter box", "Compact text filter input with cycling string comparison operator pill."),
                E("number-filter-box", "NumberFilterBox", "Number filter box", "Numeric comparison filter supporting single values and Between (a..b) ranges."),
                E("code-block", "CodeBlock", "Code block", "Monospace code viewer with filename/language header, line numbers and copy confirmation."),
                E("json-viewer", "JsonViewer", "JSON viewer", "Interactive collapsible JSON tree with syntax-colored primitives and item counts."),
                E("tree-view", "TreeView", "Tree view", "Hierarchical collapsible tree with rotating chevrons and accent selection highlight.")),

            Cat("Activity", "Activity", "Components", "Components", "Components",
                E("timeline", "Timeline", "Timeline", "Vertical chronological feed with tone-colored milestones, rail lines and timestamps."),
                E("comment-thread", "CommentThread", "Comment thread", "Nested discussion feed with avatars, timestamps and inline reply composer."),
                E("activity-notification-center", "AwA.Arc.NotificationCenter", "Notification center", "Persistent inbox-style notification center with category tabs, unread badge, popover bell mode, pagination and batch read actions.", IsArc: false)),

            Cat("Media", "Media", "Components", "Components", "Components",
                E("carousel", "Carousel", "Carousel", "Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators."),
                E("image-compare", "ImageCompare", "Image compare", "Interactive draggable before/after split comparison frame."),
                E("page-viewer", "PageViewer", "Page viewer", "Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper."),
                E("image-annotator", "ImageAnnotator", "Image annotator", "Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.", IsArc: false),
                Pkg("qr-code", "QrCode", "QR code", "Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.", "AwA.Arc.QrCode"),
                AppPkg("barcode", "Barcode", "Barcode", "Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.", "AwA.Arc.QrCode"),
                AppPkg("data-matrix", "DataMatrix", "Data Matrix", "ISO/IEC 16022 Data Matrix (ECC 200) 2D barcode generator with vector DrawingSurface rendering, quiet zone, SVG and PNG export.", "AwA.Arc.QrCode"),
                AppPkg("barcode-scanner-input", "BarcodeScannerInput", "Barcode scanner input", "HID wedge burst scanner input with prefix/suffix stripping, symbology validation, duplicate cooldown, camera provider hook and scan history.", "AwA.Arc.QrCode"),
                Pkg("gradient-mesh", "GradientMesh", "Gradient mesh", "Interactive linear-light mesh gradient surface with draggable points, Lissajous drift, film grain and CSS/PNG export.", "AwA.Arc.GradientMesh")),

            Cat("TextEffects", "Text effects", "Components", "Components", "Components",
                E("text-shimmer", "TextShimmer", "Text shimmer", "Subtle animated shimmer treatment for AI status and loading headlines."),
                E("text-reveal", "TextReveal", "Text reveal", "Staggered word-by-word reveal timed by UIClock and honoring MotionLevel."),
                E("text-morph", "TextMorph", "Text morph", "Highlights and smoothly transitions changed words using WordDiff."),
                E("in-view-title", "InViewTitle", "In-view title", "Staggered word-by-word kinetic display title reveal."),
                E("slot-text", "SlotText", "Slot text", "Odometer / slot-machine rolling glyph text readout."),
                E("wave-text", "WaveText", "Wave text", "Interactive sine-wave kinetic typography with hover boost.")),

            Cat("Forms", "Forms", "Components", "Components", "Components",
                E("form", "Form", "Form & item", "Structured form container and FormItem wrapper with labels, required markers and validation errors.", IsArc: false),
                E("record-editor", "RecordEditor", "Record editor", "Master-detail record editor with object binding, editable detail lines, calculated totals, dirty tracking and async save lifecycle.", IsArc: false)),

            Cat("Layout", "Layout", "Components", "Components", "Components",
                E("back-to-top", "BackToTop", "Back to top", "Floating return-to-top trigger that appears once scroll offset passes a threshold."),
                E("cyclic-panel", "CyclicPanel", "Cyclic panel", "Seamless looping panel cycling items end-to-end across fixed viewport slots."),
                E("full-screen-panel", "FullScreenPanel", "Full screen panel", "Container that expands into a full-viewport portal overlay with Escape exit."),
                E("sticky", "Sticky", "Sticky", "Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation."),
                E("tile-panel", "TilePanel", "Tile panel", "Bento dashboard grid supporting per-tile column and row spans."),
                E("waterfall-panel", "WaterfallPanel", "Waterfall panel", "Multi-column masonry layout placing variable-height items into the shortest column.")),

            Cat("Content", "Content & window", "Components", "Components", "Components",
                E("arc-window", "ArcWindow", "Arc window", "Desktop window shell combining TitleBar, sidebar, viewport body and status bar."),
                E("title-bar", "TitleBar", "Title bar", "Custom window header bar with icon, subtitle, actions and caption buttons."),
                E("window-caption-buttons", "WindowCaptionButtons", "Window caption buttons", "Minimize, maximize/restore and close controls in Windows or macOS style.")),

            Cat("Illustrations", "Illustrations", "Components", "Components", "Components",
                E("illustration", "Illustration", "Illustration", "Reusable retained DrawingSurface host for animated Arc architectural illustrations."),
                E("data-flow", "DataFlow", "Data flow", "Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations."),
                E("multi-region-failover", "MultiRegionFailover", "Multi-region failover", "2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber."),
                E("payment-flow", "PaymentFlow", "Payment flow", "Two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction."),
                E("vector-search", "VectorSearch", "Vector search", "Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.")),

            Cat("Applications", "Applications", "Components", "Components", "Components",
                AppPkg("dock-layout", "DockLayout", "Dock layout", "IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.", "AwA.Arc.Dock"),
                AppPkg("ribbon", "Ribbon", "Ribbon", "Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.", "AwA.Arc.Ribbon"),
                AppPkg("workflow-canvas", "WorkflowCanvas", "Workflow canvas", "Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.", "AwA.Arc.Workflow"),
                AppPkg("rich-text-editor", "RichTextEditor", "Rich text editor", "Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.", "AwA.Arc.RichTextEditor"),
                AppPkg("spreadsheet-grid", "AwA.Arc.DataGrid.DataGrid", "DataGrid (Spreadsheet)", "Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.", "AwA.Arc.DataGrid"),
                AppPkg("a2ui-surface", "A2UISurfaceView", "A2UI surface", "Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.", "AwA.Arc.A2UI")),

            Cat("MediaAnd3D", "Media & 3D", "Components", "Components", "Components",
                AppPkg("terminal-view", "TerminalView", "Terminal", "High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.", "AwA.Arc.Terminal"),
                AppPkg("pdf-viewer", "PdfViewer", "PDF viewer", "Full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy.", "AwA.Arc.Pdf"),
                AppPkg("audio-player", "AudioPlayer", "Audio player", "Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.", "AwA.Arc.Audio"),
                AppPkg("video-player", "VideoPlayer", "Video player", "Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.", "AwA.Arc.Video"),
                AppPkg("graphics-3d", "ModelViewer", "Graphics 3D", "GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.", "AwA.Arc.Graphics3D")),

            Cat("Spreadsheet", "Spreadsheet", "Components", "Components", "Components",
                AppPkg("spreadsheet", "AwA.Arc.Spreadsheet.Spreadsheet", "Spreadsheet", "Calculable multi-sheet workbook grid with Excel-compatible formula engine, dependency graph, cycle detection, merged cells, freeze panes, undo/redo, XLSX/CSV/TSV and JSON snapshots.", "AwA.Arc.Spreadsheet")),

            Cat("Reporting", "Reporting", "Components", "Components", "Components",
                AppPkg("report-viewer", "ReportViewer", "Report viewer", "Multi-page band report previewer with zoom, fit-width/page, pre-printed form overlay calibration, print settings and PDF/HTML/CSV/XLSX export.", "AwA.Arc.Reporting"),
                AppPkg("report-designer", "ReportDesigner", "Report designer", "Visual band-and-element report designer with snap-to-grid drag/resize, property inspector, overlay calibration, undo/redo, JSON save/load and live preview.", "AwA.Arc.Reporting")),

            Cat("Planning", "Planning", "Components", "Components", "Components",
                AppPkg("gantt-chart", "GanttChart", "Gantt chart", "Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.", "AwA.Arc.Planning"),
                AppPkg("scheduler", "Scheduler", "Scheduler", "Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.", "AwA.Arc.Planning"),
                AppPkg("kanban-view", "KanbanView", "Kanban view", "Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.", "AwA.Arc.Planning"),
                AppPkg("pivot-grid", "PivotGrid", "Pivot grid", "Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.", "AwA.Arc.Planning"),
                AppPkg("dashboard-host", "DashboardHost", "Dashboard host", "Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.", "AwA.Arc.Planning"),
                AppPkg("org-chart", "OrgChart", "Org chart", "Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.", "AwA.Arc.Planning"),
                AppPkg("mind-map", "MindMap", "Mind map", "Interactive mind map supporting Radial/Balanced/Tree layouts, inline editing, undo/redo, cycle-guarded reparenting, JSON persistence and SVG export.", "AwA.Arc.Planning"),
                AppPkg("geo-map", "GeoMap", "Geo map", "2D Web Mercator map with pluggable tile providers, offline graticule fallback, marker clustering, polylines/polygons, GeoJSON parsing and toggleable layers.", "AwA.Arc.Planning")),

            Cat("Mobile", "Mobile", "Components", "Components", "Components",
                AppPkg("mobile-shell", "Mobile.Shell", "Shell & navigation", "6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.", "AwA.Arc.Mobile"),
                AppPkg("mobile-actions", "Mobile.Actions", "Touch actions", "2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.", "AwA.Arc.Mobile"),
                AppPkg("mobile-text-fields", "Mobile.TextFields", "Mobile text fields", "5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.", "AwA.Arc.Mobile"),
                AppPkg("mobile-selection", "Mobile.Selection", "Selection & wheels", "10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.", "AwA.Arc.Mobile"),
                AppPkg("mobile-lists", "Mobile.Lists", "Lists & gestures", "7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.", "AwA.Arc.Mobile"),
                AppPkg("mobile-overlays", "Mobile.Overlays", "Overlays & sheets", "6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.", "AwA.Arc.Mobile")),
        ];

        // 2. Blocks section (uiarc.dev's 21 Block groups — each individual block is its own menu item!)
        var blockCategories = new List<GalleryCategory>(BlockCatalog.Groups.Length);
        foreach (var group in BlockCatalog.Groups)
        {
            string package = ResolveBlockPackage(group.Code);
            var entries = BlockCatalog.AllBlocks
                .Where(b => string.Equals(b.Group, group.Code, StringComparison.Ordinal))
                .Select(b => AppPkg(
                    b.Slug,
                    b.ClassName,
                    b.Title,
                    b.Description,
                    package))
                .ToArray();
            if (entries.Length > 0)
            {
                blockCategories.Add(Cat(
                    $"Blocks.{group.Code}",
                    group.Title,
                    "Blocks",
                    "Blocks",
                    "Blocks",
                    entries));
            }
        }

        // 3. Screens section (uiarc.dev's 6 Screen groups — each individual full-page screen is its own menu item!)
        var screenCategories = new List<GalleryCategory>(BlockCatalog.ScreenGroups.Length);
        foreach (var group in BlockCatalog.ScreenGroups)
        {
            string package = ResolveBlockPackage(group.Code);
            var entries = BlockCatalog.AllBlocks
                .Where(b => string.Equals(b.Group, group.Code, StringComparison.Ordinal))
                .Select(b => AppPkg(
                    b.Slug,
                    b.ClassName,
                    b.Title,
                    b.Description,
                    package))
                .ToArray();
            if (entries.Length > 0)
            {
                screenCategories.Add(Cat(
                    $"Screens.{group.Code}",
                    group.Title,
                    "Screens",
                    "Screens",
                    "Screens",
                    entries));
            }
        }

        // 4. Special components section (uiarc.dev's exact 12+ subcategories — every Special & AI component is its own menu item!)
        GalleryCategory[] specialCategories =
        [
            BuildSpecialCategory("Special.DocksTabs", "Docks and tabs", "special-docks-tabs"),
            BuildSpecialCategory("Special.Glass", "Glass", "special-glass"),
            BuildSpecialCategory("Special.Surfaces", "Surfaces", "special-surfaces"),
            BuildSpecialCategory("Special.Galleries", "Galleries", "special-galleries"),
            BuildSpecialCategory("Special.AudioVideo", "Audio and video", "special-audio-video"),
            BuildSpecialCategory("Special.Data", "Data", "special-data"),
            BuildSpecialCategory("Special.Type", "Type", "special-type"),
            BuildSpecialCategory("Special.Loaders", "Loaders", "special-loaders"),
            BuildSpecialCategory("Special.Playful", "Playful", "special-playful"),
            BuildSpecialCategory("Special.Cursor", "Cursor", "special-cursor"),
            BuildSpecialAiCategory(),
            BuildSpecialCategory("Special.Illustrations", "Illustrations", "special-illustrations"),
            BuildSpecialCategory("Special.Controls", "Controls", "special-controls"),
        ];

        return
        [
            new("Components", "Components", componentCategories),
            new("Blocks", "Blocks", blockCategories),
            new("Screens", "Screens", screenCategories),
            new("Special", "Special components", specialCategories),
        ];
    }

    private static GalleryCategory BuildSpecialCategory(string code, string title, string groupSlug)
    {
        var items = SpecialCatalogMetadata.SpecialGroups[groupSlug];
        var entries = new GalleryEntry[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            entries[i] = AppPkg(
                ToKebabCase(item.Name),
                item.Name,
                FormatComponentTitle(item.Name),
                item.Description,
                "AwA.Arc.Special");
        }
        return Cat(code, title, "Special", "Special", "Special components", entries);
    }

    private static GalleryCategory BuildSpecialAiCategory()
    {
        // Exact uiarc.dev sidebar order for Special -> AI. A local (not a static field) so it is
        // available while the static constructor is still running BuildSections().
        string[] displayOrder =
        [
            "AgentStatus", "ToolCall", "AgentPlan", "AgentTimeline", "ContextWindow",
            "ReasoningBlock", "SourceCards", "ModelCard", "AiWorkflow", "CodeSuggestion",
            "GhostText", "ImageGeneration", "DictationButton", "SpeechPlayer", "MeetingSummary",
            "ReplyDraft", "AgentHandoff", "PiiRedaction", "ResponseFeedback", "LlmCostCalculator",
            "ProviderKeys", "GenerationStats", "AiTranslate", "TldrToggle", "ConnectorSetup",
            "SmartFormFill", "EnrichColumn", "TicketRouter", "AskYourData", "AgentCursor",
            "ProviderStatus", "TrainingRun", "DesignToCode", "AiCommandPalette", "StarterPrompts",
            "AiMascot", "ImageReveal", "AiSpark", "SketchToImage", "BuildingBlocks",
            "PixelMascot", "GhostMascot", "CubeMascot", "ToneTuner", "UpgradePrompt",
            "ReferralCard", "TrialBanner", "TeamSwitcher", "LiveVisitors", "SocialProofToast",
            "InstallSnippet",
        ];

        var byName = new Dictionary<string, SpecialCatalogItem>(StringComparer.Ordinal);
        foreach (var items in SpecialCatalogMetadata.SpecialAiGroups.Values)
        {
            foreach (var item in items)
            {
                byName[item.Name] = item;
            }
        }

        var ordered = new List<GalleryEntry>(byName.Count);
        var added = new HashSet<string>(StringComparer.Ordinal);
        foreach (string name in displayOrder)
        {
            if (byName.TryGetValue(name, out var item) && added.Add(name))
            {
                ordered.Add(AppPkg(
                    ToKebabCase(item.Name),
                    item.Name,
                    FormatComponentTitle(item.Name),
                    item.Description,
                    "AwA.Arc.Special.Ai"));
            }
        }
        foreach (var item in byName.Values)
        {
            if (added.Add(item.Name))
            {
                ordered.Add(AppPkg(
                    ToKebabCase(item.Name),
                    item.Name,
                    FormatComponentTitle(item.Name),
                    item.Description,
                    "AwA.Arc.Special.Ai"));
            }
        }

        return Cat("Special.Ai", "AI", "Special", "Special", "Special components", ordered.ToArray());
    }

    private static string FormatComponentTitle(string pascalName) => pascalName switch
    {
        "AiWorkflow" => "AI workflow",
        "AiCommandPalette" => "AI command",
        "AiSpark" => "AI spark",
        "AiTranslate" => "AI translate",
        "AiMascot" => "AI mascot",
        "PiiRedaction" => "PII redaction",
        "LlmCostCalculator" => "LLM cost calculator",
        "TldrToggle" => "TL;DR toggle",
        "DnsResolution" => "DNS resolution",
        "TocProgress" => "ToC progress",
        _ => SplitCamelToSentenceCase(pascalName),
    };

    private static string SplitCamelToSentenceCase(string pascal)
    {
        if (string.IsNullOrEmpty(pascal)) return pascal;
        var chars = new List<char>(pascal.Length + 6) { pascal[0] };
        for (int i = 1; i < pascal.Length; i++)
        {
            char c = pascal[i];
            if (char.IsUpper(c))
            {
                chars.Add(' ');
                chars.Add(char.ToLowerInvariant(c));
            }
            else
            {
                chars.Add(c);
            }
        }
        return new string(chars.ToArray());
    }

    public static IReadOnlyList<GalleryEntry> AllComponents { get; } =
        Categories.SelectMany(c => c.Entries).ToArray();

    private static readonly Dictionary<string, GalleryEntry> s_bySlugOrClass = BuildIndex();

    private static Dictionary<string, GalleryEntry> BuildIndex()
    {
        var map = new Dictionary<string, GalleryEntry>(StringComparer.OrdinalIgnoreCase);
        // Canonical slugs take precedence over class aliases in either order.
        // In particular, the Toast class belongs to toast-card, not /toast.
        foreach (var d in Docs)
        {
            map[d.Slug] = d;
            map.TryAdd(d.ClassName, d);
        }
        foreach (var c in AllComponents)
        {
            map[c.Slug] = c;
            map.TryAdd(c.ClassName, c);
        }
        // uiarc.dev slug alias
        if (map.TryGetValue("ai-command-palette", out var aiCmd))
        {
            map.TryAdd("ai-command", aiCmd);
        }
        return map;
    }

    public static int TotalComponentCount { get; } = AllComponents.Count;
    public static int ImplementedCount { get; } = AllComponents.Count(e => e.Implemented);

    public static GalleryEntry? FindBySlug(string? slug)
        => string.IsNullOrWhiteSpace(slug) ? null : s_bySlugOrClass.GetValueOrDefault(slug);

    private static GalleryCategory Cat(
        string code,
        string title,
        string atlasGroup,
        string sectionCode,
        string sectionTitle,
        params GalleryEntry[] entries)
    {
        var stamped = entries
            .Select(e => e with
            {
                CategoryCode = code,
                CategoryTitle = title,
                SectionCode = sectionCode,
                SectionTitle = sectionTitle,
            })
            .ToArray();
        return new GalleryCategory(code, title, atlasGroup, stamped, sectionCode, sectionTitle);
    }

    private static GalleryEntry E(string slug, string className, string title, string summary, bool IsArc = true, string? arcSlug = null)
        => new(slug, className, title, "", "", summary, "AwA.Arc", IsDoc: false, Implemented: true, IsArc: IsArc, ArcSlug: IsArc ? (arcSlug ?? slug) : null);

    private static GalleryEntry Pkg(string slug, string className, string title, string summary, string package, string? arcSlug = null)
        => new(slug, className, title, "", "", summary, package, IsDoc: false, Implemented: true, IsArc: true, ArcSlug: arcSlug ?? slug);

    private static GalleryEntry AppPkg(string slug, string className, string title, string summary, string package)
        => new(slug, className, title, "", "", summary, package, IsDoc: false, Implemented: true, IsArc: false, ArcSlug: null);

    internal static string ToKebabCase(string pascal)
    {
        var chars = new List<char>(pascal.Length + 4);
        for (int i = 0; i < pascal.Length; i++)
        {
            char c = pascal[i];
            if (i > 0 && char.IsUpper(c))
            {
                chars.Add('-');
            }
            chars.Add(char.ToLowerInvariant(c));
        }
        return new string(chars.ToArray());
    }

    private static string ResolveBlockPackage(string groupCode) => groupCode switch
    {
        "Analytics" or "Finance" or "LineCharts" or "Showpieces" => "AwA.Arc.Blocks.Analytics",
        "Ai" or "Agents" => "AwA.Arc.Blocks.Ai",
        "AppShell" or "Auth" or "Settings" or "People" or "Developer" or "Support" or "Projects" => "AwA.Arc.Blocks.App",
        "Pricing" or "Commerce" or "Media" or "Heroes" or "Features" or "SocialProof" or "Content" or "HeadersFooters" => "AwA.Arc.Blocks.Marketing",
        "Dashboards" or "ScreenProjects" or "Calendars" or "PeopleCustomers" or "InboxSupport" or "ScreenCommerce" => "AwA.Arc.Blocks.Screens",
        _ => "AwA.Arc.Blocks",
    };
}
