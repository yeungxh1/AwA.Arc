using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using AwA.Arc.Audio;
using AwA.Arc.DataGrid;
using AwA.Arc.Dock;
using AwA.Arc.Graphics3D;
using AwA.Arc.Pdf;
using AwA.Arc.Ribbon;
using AwA.Arc.Terminal;
using AwA.Arc.Video;
using AwA.Arc.Workflow;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcDataGrid = AwA.Arc.DataGrid.DataGrid;
using ArcRibbon = AwA.Arc.Ribbon.Ribbon;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    static partial void RegisterApplications(Dictionary<string, ComponentPageSpec> map)
    {
        // 1. AwA.Arc.Dock — DockLayout
        map["dock-layout"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive IDE Workspace",
                    "Full IDE docking workspace with Explorer, Search, multi-tab Document Area, Terminal, Output, auto-hide Outline, floating panels, Ctrl+Tab MRU switcher and AOT JSON layout persistence.",
                    toasts => new DockLayoutGalleryDemo { Toasts = toasts },
                    """
                    var explorer = new DockPane("explorer", "Explorer", () => new Text("src/")) { Icon = ArcIcons.Folder, PreferredEdge = DockEdge.Left };
                    var mainDoc = new DockPane("doc-main", "Program.cs", () => new Text("Console.WriteLine();")) { Icon = ArcIcons.FileCode, IsDirty = true };
                    var terminal = new DockPane("terminal", "Terminal", () => new Text("$ dotnet build")) { Icon = ArcIcons.Terminal, PreferredEdge = DockEdge.Bottom };

                    var ws = new DockWorkspace
                    {
                        Root = new DockSplit(DockOrientation.Horizontal,
                            new DockGroup(DockGroupKind.Tool, explorer),
                            new DockSplit(DockOrientation.Vertical,
                                new DockDocumentArea(new DockGroup(DockGroupKind.Document, mainDoc)),
                                new DockGroup(DockGroupKind.Tool, terminal))),
                    };
                    new DockLayout { Workspace = ws, Class = "w-full h-[460px]" };
                    """,
                    IsHero: true),
            ],
            [
                new("Workspace", "DockWorkspace?", "null", "Root docking model owning splits, groups, floats, auto-hide strips and MRU stack."),
                new("OpenPaneSwitcher()", "void", "—", "Opens the Ctrl+Tab MRU pane switcher overlay."),
                new("DockLayoutSerializer.Serialize", "string", "—", "AOT-safe JSON snapshot of splits, weights, floats and auto-hide entries."),
                new("DockLayoutLoader.TryLoad", "bool", "—", "Restores a serialized workspace using a pane factory callback."),
            ]);

        // 2. AwA.Arc.Ribbon — Ribbon
        map["ribbon"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Responsive Office Command Ribbon",
                    "Complete Office-style command ribbon with Home / Insert / View tabs, toggleable contextual Table Tools tab, Quick Access Toolbar and an interactive width slider demonstrating live progressive collapse.",
                    toasts => new RibbonGalleryDemo { Toasts = toasts },
                    """
                    new Ribbon
                    {
                        Tabs = tabs,
                        ApplicationButtonLabel = "File",
                        ShowQuickAccessToolBar = true,
                        DefaultPinnedCommandIds = ["paste", "copy", "run"],
                        AvailableWidth = 880,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Tabs", "IReadOnlyList<RibbonTab>", "[]", "Standard and contextual tabs rendered in the tab strip."),
                new("ApplicationButtonLabel", "string?", "null", "Optional leading application menu button label (e.g. File)."),
                new("ShowQuickAccessToolBar", "bool", "true", "Displays the Quick Access Toolbar above or below the ribbon."),
                new("DefaultPinnedCommandIds", "IReadOnlyList<string>?", "null", "Command IDs pinned into the Quick Access Toolbar."),
                new("AvailableWidth", "double?", "null", "Viewport width driving RibbonResponsiveLayout progressive collapse priorities."),
                new("IsMinimized", "bool?", "null", "Collapses the command band down to the tab strip header."),
            ]);

        // 3. AwA.Arc.Workflow — WorkflowCanvas
        map["workflow-canvas"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "AI Agent Orchestration Pipeline",
                    "Interactive node-graph workflow editor with typed ports, Bézier/orthogonal routing, layered auto-layout, zoom controls, minimap and live execution pulse simulation.",
                    toasts => new WorkflowGalleryDemo { Toasts = toasts },
                    """
                    var canvas = new WorkflowCanvas
                    {
                        Graph = graph,
                        GridStyle = WorkflowGridStyle.Dots,
                        EdgeStyle = WorkflowEdgeStyle.Bezier,
                    };
                    canvas.Overlay =
                    [
                        new WorkflowZoomControls { Target = canvas },
                        new WorkflowMinimap { Target = canvas },
                    ];
                    """,
                    IsHero: true),
            ],
            [
                new("Graph", "WorkflowGraph?", "null", "Mutable graph model with typed ports, cycle checks, clipboard and transaction history."),
                new("GridStyle", "WorkflowGridStyle", "Dots", "Background grid pattern: Dots, Lines or None."),
                new("EdgeStyle", "WorkflowEdgeStyle", "Bezier", "Edge path routing style: Bezier, Orthogonal or Straight."),
                new("WorkflowAutoLayout.Apply", "WorkflowAutoLayoutResult", "—", "Layered DAG layout supporting LeftToRight and TopToBottom."),
            ]);

        // 5. AwA.Arc.DataGrid — DataGrid (Spreadsheet edition)
        map["spreadsheet-grid"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Virtualized Spreadsheet DataGrid",
                    "High-density 8-column enterprise revenue ledger with pinned Account/Status columns, Region/Tier grouping, quick filters, formula recalculation (=Seats×Price×12), totals and CSV/TSV/JSON/XLSX export.",
                    toasts => new SpreadsheetGridGalleryDemo { Toasts = toasts },
                    """
                    var store = new DataGridStore(columns, rows);
                    new AwA.Arc.DataGrid.DataGrid
                    {
                        Store = store,
                        Title = "Enterprise ARR Ledger",
                        ShowToolbar = true,
                        ShowTotals = true,
                        ShowStatusBar = true,
                        Height = 460f,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Store", "DataGridStore?", "null", "Column/row data store with validation, undo/redo, TSV paste and fill-series."),
                new("ShowToolbar", "bool", "true", "Shows search, filter, grouping, density and export toolbar."),
                new("ShowTotals", "bool", "true", "Displays bottom aggregation footer (Sum/Avg/Min/Max/Count)."),
                new("SetLayoutState", "void", "—", "Programmatically applies grouping, filtering, sorting, column order and density."),
                new("DataGridColumn.CellTemplate", "Func<DataGridCellRenderContext, Node?>?", "null", "Custom non-editing cell renderer hook; returning null falls back to built-in typed rendering."),
                new("DataGridColumn.CellEditorTemplate", "Func<DataGridCellEditorContext, Node?>?", "null", "Custom inline cell editor factory reusing DataGridEditSession, validation, undo/redo, and focus restoration."),
                new("DataGridExporter", "static", "—", "AOT-safe CSV, TSV, JSON and OOXML .xlsx exporters."),
            ]);

        // 7. AwA.Arc.Terminal — TerminalView
        map["terminal-view"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "VT100 / xterm Terminal Emulator",
                    "Managed virtual terminal supporting TrueColor SGR, Unicode box drawing, curly underlines, OSC 8 hyperlinks, CJK wide glyphs, scrollback search and quick CLI command injection.",
                    toasts => new TerminalGalleryDemo { Toasts = toasts },
                    """
                    var vt = new ManagedVtBackend(columns: 78, rows: 16);
                    vt.Feed("\x1b]2;AwA Terminal\x07\x1b[32mPASS\x1b[0m Ready\r\n");
                    new TerminalView { Backend = vt, ShowHeader = true, Width = 760f, Height = 340f };
                    """,
                    IsHero: true),
            ],
            [
                new("Backend", "ITerminalBackend?", "null", "Terminal engine (e.g. ManagedVtBackend or PTY bridge)."),
                new("ShowHeader", "bool", "false", "Displays the OSC 2 terminal title bar and status chrome."),
                new("OnData", "Action<byte[]>?", "null", "Callback receiving encoded VT keystrokes and committed IME text."),
                new("RowCache", "TerminalRowCache", "—", "Per-row dirty-check cache minimizing software/GPU repaints."),
            ]);

        // 8. AwA.Arc.Pdf — PdfViewer
        map["pdf-viewer"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive PDF Document Viewer",
                    "Multi-page PDF viewer with thumbnails & outline sidebar, full-document search highlights, quick page jumps, zoom/rotation controls and safe external link policy.",
                    toasts => new PdfViewerGalleryDemo { Toasts = toasts },
                    """
                    var doc = new SimulatedPdfDocument(pageCount: 6);
                    new PdfViewer
                    {
                        Document = doc,
                        ShowToolbar = true,
                        ShowSidebar = true,
                        Width = 760f,
                        Height = 520f,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Document", "PdfDocument?", "null", "Opened PDF document instance (SimulatedPdfDocument or native PDFium backend)."),
                new("ShowToolbar", "bool", "true", "Displays page navigation, zoom, rotation and search toolbar."),
                new("ShowSidebar", "bool", "true", "Displays collapsible Thumbnails / Outline navigation pane."),
                new("OnExternalLinkClick", "Action<Uri>?", "null", "Invoked when a safe-scheme external URI link is activated."),
            ]);

        // 9. AwA.Arc.Audio — AudioPlayer
        map["audio-player"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Night Ferry Playlist — Audible AudioPlayer",
                    "Three 24-second synthesized loops from TKCode Arc ('Harbor lights', 'Paper kites', 'Slow orbit') with custom vector album covers, real PCM WAV waveform peak scrubbing, prev/next navigation, volume bar, mute, loop and native AVFoundation audio playback.",
                    toasts => new AudioPlayerGalleryDemo { Toasts = toasts },
                    """
                    new AudioPlayer
                    {
                        Source = AudioSource.FromBytes(track.WavBytes),
                        Title = "Harbor lights",
                        Subtitle = "Low Static · Night ferry",
                        DrawCover = track.DrawCover,
                        OnPrevious = PrevTrack,
                        OnNext = NextTrack,
                        Width = 580f,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Compact Scrubber Bar",
                    "Minimal audio player with ShowWaveform = false and DefaultLoop = true for compact inline playback rows.",
                    _ => new CompactAudioPlayerGalleryDemo(),
                    """
                    new AudioPlayer
                    {
                        Source = AudioSource.FromBytes(wavBytes),
                        Title = "Slow orbit",
                        Subtitle = "Low Static · Compact bar",
                        ShowWaveform = false,
                        DefaultLoop = true,
                        Width = 520f,
                    };
                    """),
            ],
            [
                new("Source", "AudioSource?", "null", "Audio source loaded from memory bytes, local file or URI."),
                new("Title / Subtitle", "string?", "null", "Track title and artist/album metadata shown in the header."),
                new("DrawCover / Cover", "Action / Bitmap?", "null", "Optional vector callback or bitmap rendered as the 48×48 cover tile."),
                new("ShowWaveform", "bool", "true", "Renders real PCM WAV amplitude peak bars with drag-to-scrub support."),
                new("OnPrevious / OnNext", "Action?", "null", "Optional playlist navigation callbacks showing previous/next transport buttons."),
                new("ActivePlayer", "IAudioPlayer", "—", "Underlying playback engine (AVFoundation on macOS, SimulatedAudioBackend in CI)."),
            ]);

        // 10. AwA.Arc.Video — VideoPlayer & VideoSurface
        map["video-player"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Aurora — VideoPlayer with Captions & Chapters",
                    "Real 1280×720 H.264 clip (aurora.mp4) with WebP poster, three-language WebVTT captions (English / 简体中文 / 繁體中文), chapter markers (Dawn, Ember, Tide), drag-scrubbable timeline, zero-copy macOS IOSurface video compositing, and keyboard shortcuts (Space/K, J/L, ←/→, M, C).",
                    toasts => new VideoPlayerGalleryDemo { Toasts = toasts },
                    """
                    new VideoPlayer
                    {
                        Title = "Aurora",
                        Source = MediaDemoAssets.Aurora,
                        Poster = MediaDemoAssets.AuroraPoster,
                        TextTracks = [captionEn, captionZhCn, captionZhTw, chapterTrack],
                        Width = 700f,
                        Height = 394f,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Real Animated Films — Sintel & Big Buck Bunny",
                    "Switch between two Blender Foundation open movie trailers (CC BY 3.0) with real sound, posters, and seamless source switching.",
                    _ => new VideoPlayerFilmsGalleryDemo(),
                    """
                    new VideoPlayer
                    {
                        Title = "Sintel",
                        Source = MediaDemoAssets.Sintel,
                        Poster = MediaDemoAssets.SintelPoster,
                        Width = 700f,
                        Height = 394f,
                    };
                    """),
                new ComponentDemoSection(
                    "Caption Styling — Text Size & Box Opacity",
                    "English captions enabled by default with live sliders controlling CaptionFontScale (0.75x–2.0x) and CaptionBackgroundOpacity (0–1).",
                    _ => new VideoPlayerCaptionsGalleryDemo(),
                    """
                    new VideoPlayer
                    {
                        Title = "Aurora",
                        Source = MediaDemoAssets.Aurora,
                        Poster = MediaDemoAssets.AuroraPoster,
                        TextTracks = [captionEnDefault, captionZhCn, captionZhTw],
                        CaptionFontScale = 1.15,
                        CaptionBackgroundOpacity = 0.8,
                    };
                    """),
                new ComponentDemoSection(
                    "Direct VideoSurface & Custom Chrome",
                    "Bare VideoSurface driven directly by IVideoPlayer with custom transport buttons and live playback backend / render-path diagnostics.",
                    _ => new VideoSurfaceCustomChromeGalleryDemo(),
                    """
                    new VideoSurface
                    {
                        Player = player,
                        Poster = MediaDemoAssets.AuroraPoster,
                        Width = 600f,
                        Height = 338f,
                    };
                    """),
            ],
            [
                new("Source", "VideoSource?", "null", "Video media source (file, URI or bytes) loaded automatically when set."),
                new("Poster", "Bitmap?", "null", "Still frame shown before the first decoded video frame arrives."),
                new("Title", "string?", "null", "Optional title badge overlaid in the top-left corner of the video stage."),
                new("TextTracks", "IReadOnlyList<VideoTextTrack>?", "null", "WebVTT/SRT captions, subtitles and chapter tracks."),
                new("CaptionFontScale", "double", "1.0", "Multiplier for caption text size (0.7–2.0)."),
                new("CaptionBackgroundOpacity", "double", "0.78", "Opacity of the dark backdrop box behind rendered captions (0–1)."),
                new("Stretch", "VideoStretchMode", "Contain", "Aspect ratio fitting mode: Contain, Cover or Fill."),
            ]);

        // 11. AwA.Arc.Graphics3D — ModelViewer & Viewport3D
        map["graphics-3d"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive 3D ModelViewer — Dafeiyu",
                    "Real glTF 2.0 (.glb) character model with painted textures and three looping animations (Idle, Swim, Wave), rendered through GPU OpenGL with zero-copy Metal presentation on macOS and automatic CPU fallback. Drag to orbit, scroll to zoom, right-drag to pan, or click any part to inspect via Raycaster.",
                    toasts => new Graphics3DGalleryDemo { Toasts = toasts },
                    """
                    new ModelViewer
                    {
                        GltfBytes = dafeiyuGlbBytes,
                        DefaultPreset = ModelViewerEnvironmentPreset.None,
                        ToneMapping = ToneMapping.None,
                        DefaultAnimation = "Idle",
                        Width = 700f,
                        Height = 480f,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Lighting, PBR Materials & Ground Shadows",
                    "Polished gold metal, clearcoat red paint, and matte white ceramic demonstrate computed studio/outdoor IBL reflections, auto-rotation, and soft ground shadows.",
                    _ => new ModelViewerLightingGalleryDemo(),
                    """
                    new ModelViewer
                    {
                        Model = materialsGroup,
                        DefaultPreset = ModelViewerEnvironmentPreset.Studio,
                        ShadowIntensity = 0.35f,
                        AutoRotate = true,
                        Width = 700f,
                        Height = 360f,
                    };
                    """),
                new ComponentDemoSection(
                    "Direct Viewport3D & OrbitControls",
                    "Low-level Viewport3D mounted directly onto a custom Scene, PerspectiveCamera, shadows, OrbitControls, and OnFrameRendering animation loop.",
                    _ => new RawViewport3DGalleryDemo(),
                    """
                    var scene = new Scene();
                    var camera = new PerspectiveCamera(45f, 2f, 0.1f, 100f) { Position = new Vector3(3.2f, 2.6f, 4.2f) };
                    new Viewport3D
                    {
                        Scene = scene,
                        Camera = camera,
                        Orbit = new OrbitControls(camera) { EnableDamping = true },
                        OnFrameRendering = e => { box.RotateY((float)e.Elapsed.TotalSeconds * 1.2f); e.RequestNextFrame = true; },
                    };
                    """),
            ],
            [
                new("GltfBytes / Source", "ReadOnlyMemory<byte> / string?", "Empty", "Binary .glb or glTF 2.0 asset loaded via GltfLoader with textures and animations."),
                new("Model", "Object3D?", "null", "Procedural or loaded 3D object hierarchy to frame and render."),
                new("DefaultPreset", "ModelViewerEnvironmentPreset", "Studio", "Environment lighting preset: Studio, Outdoor, Sunset, Neutral, Night or None."),
                new("ToneMapping", "ToneMapping", "Neutral", "Tone mapping curve (Neutral, AcesFilmic, None, etc.) applied to the rendered image."),
                new("ShadowIntensity", "float", "0.35", "Darkness of the soft ground shadow catcher under the model (0..1)."),
                new("AutoRotate", "bool", "false", "Continuously orbits the model while the pointer is not dragging."),
                new("PlayAnimation / StopAnimation", "void", "—", "Plays a named or indexed glTF animation clip in a loop via AnimationMixer."),
                new("OnPick", "Action<RayHit?>?", "null", "Invoked when clicking a mesh via BVH-accelerated Raycaster."),
            ]);
    }
}

internal sealed partial class DockLayoutGalleryDemo : Component
{
    private DockWorkspace? _workspaceField;
    private DockWorkspace _workspace { get => _workspaceField ??= CreateWorkspace(); set => _workspaceField = value; }
    private readonly State<int> _rev = new(0);
    private readonly State<string> _status = new("Ready — 8 IDE panes docked across Explorer, Editor, Terminal/Output, and Outline.");
    private DockLayout? _layout;

    public ToastStore? Toasts { get; set; }

    private static DockWorkspace CreateWorkspace()
    {
        var explorer = new DockPane("explorer", "Explorer", () => new Div
        {
            Class = "flex flex-col gap-1 p-3 font-mono text-xs text-secondary",
            Children =
            [
                new UIText("AwA.Arc.App/") { Class = "font-semibold text-foreground" },
                new UIText("  src/"),
                new UIText("    Program.cs") { Class = "text-accent font-medium" },
                new UIText("    App.awaui"),
                new UIText("    Shell/WorkspaceView.cs"),
                new UIText("  tests/"),
                new UIText("    WorkspaceTests.cs"),
                new UIText("  README.md"),
            ],
        })
        {
            Icon = ArcIcons.Folder,
            PreferredEdge = DockEdge.Left,
        };

        var search = new DockPane("search", "Search", () => new Div
        {
            Class = "flex flex-col gap-1.5 p-3 text-xs text-secondary",
            Children =
            [
                new UIText("Query: \"DockWorkspace\"") { Class = "font-mono text-foreground" },
                new UIText("Program.cs:14  new DockWorkspace()"),
                new UIText("WorkspaceView.cs:42  ws.ActivatePane(...)"),
                new UIText("WorkspaceTests.cs:19  DockLayoutSerializer.Serialize(ws)"),
            ],
        })
        {
            Icon = ArcIcons.Search,
            PreferredEdge = DockEdge.Left,
        };

        var mainDoc = new DockPane("doc-main", "Program.cs", () => new Div
        {
            Class = "flex flex-col gap-1 p-4 font-mono text-xs leading-relaxed text-foreground",
            Children =
            [
                new UIText("using AwA.Arc;") { Class = "text-muted" },
                new UIText("using AwA.Arc.Dock;") { Class = "text-muted" },
                new UIText(""),
                new UIText("var app = new ArcGalleryApp(initialPage: \"dock-layout\");"),
                new UIText("app.UseArcFonts();"),
                new UIText("app.RunDesktop();"),
            ],
        })
        {
            Icon = ArcIcons.FileCode,
            IsDirty = true,
        };

        var markupDoc = new DockPane("doc-markup", "App.awaui", () => new Div
        {
            Class = "flex flex-col gap-1 p-4 font-mono text-xs leading-relaxed text-foreground",
            Children =
            [
                new UIText("<DockLayout Workspace=\"@_workspace\" class=\"h-full w-full\" />"),
                new UIText("<ToastStack Store=\"@_toasts\" Position=\"BottomRight\" />"),
            ],
        })
        {
            Icon = ArcIcons.Code,
        };

        var readmeDoc = new DockPane("doc-readme", "README.md", () => new Div
        {
            Class = "flex flex-col gap-2 p-4 text-xs leading-relaxed text-secondary",
            Children =
            [
                new UIText("# AwA.Arc.Dock") { Class = "text-sm font-semibold text-foreground" },
                new UIText("IDE-grade docking workspace with split weights, document tab groups, auto-hide strips, floating overlays, Ctrl+Tab MRU switcher and AOT JSON serialization."),
                new UIText("$ dotnet run --project samples/AwA.Arc.Gallery.Desktop") { Class = "font-mono text-foreground" },
            ],
        })
        {
            Icon = ArcIcons.FileText,
        };

        var terminal = new DockPane("terminal", "Terminal", () => new Div
        {
            Class = "flex flex-col gap-1 p-3 font-mono text-xs text-secondary",
            Children =
            [
                new UIText("$ dotnet build AwA.Arc.slnx") { Class = "text-foreground" },
                new UIText("  AwA.Arc.Dock -> bin/Debug/net11.0/AwA.Arc.Dock.dll"),
                new UIText("Build succeeded. 0 Warning(s), 0 Error(s) in 1.8s") { Class = "text-success" },
            ],
        })
        {
            Icon = ArcIcons.Terminal,
            PreferredEdge = DockEdge.Bottom,
        };

        var output = new DockPane("output", "Output", () => new Div
        {
            Class = "flex flex-col gap-1 p-3 font-mono text-xs text-secondary",
            Children =
            [
                new UIText("[build] Compiled 40 packages (net11.0)"),
                new UIText("[lsp]   AwAUI.Markup.Generator connected (0 diagnostics)"),
                new UIText("[test]  GallerySmokeTests passed"),
            ],
        })
        {
            Icon = ArcIcons.Activity,
            PreferredEdge = DockEdge.Bottom,
        };

        var outline = new DockPane("outline", "Outline", () => new Div
        {
            Class = "flex flex-col gap-1 p-3 font-mono text-xs text-secondary",
            Children =
            [
                new UIText("DockWorkspace") { Class = "font-semibold text-foreground" },
                new UIText("  + Root : DockNode"),
                new UIText("  + Floats : IReadOnlyList"),
                new UIText("  + AutoHidePane(...)"),
                new UIText("  + FloatPane(...)"),
                new UIText("  + MaximizePane(...)"),
            ],
        })
        {
            Icon = ArcIcons.List,
            PreferredEdge = DockEdge.Right,
            PreferredSize = 220,
        };

        var leftGroup = new DockGroup(DockGroupKind.Tool, explorer, search);
        var docGroup = new DockGroup(DockGroupKind.Document, mainDoc, markupDoc, readmeDoc);
        var docArea = new DockDocumentArea(docGroup);
        var bottomGroup = new DockGroup(DockGroupKind.Tool, terminal, output);
        var rightGroup = new DockGroup(DockGroupKind.Tool, outline);

        var centerSplit = new DockSplit(DockOrientation.Vertical, docArea, bottomGroup);
        centerSplit.SetWeight(0, 0.66);
        centerSplit.SetWeight(1, 0.34);

        var rootSplit = new DockSplit(DockOrientation.Horizontal, leftGroup, centerSplit, rightGroup);
        rootSplit.SetWeight(0, 0.23);
        rootSplit.SetWeight(1, 0.56);
        rootSplit.SetWeight(2, 0.21);

        var ws = new DockWorkspace { Root = rootSplit };
        ws.ActivatePane("doc-main");
        return ws;
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        var outlinePane = _workspace.FindPane("outline");
        bool outlineAutoHidden = outlinePane is { State: DockPaneState.AutoHidden };
        bool hasFloats = _workspace.Floats.Count > 0;

        _layout = new DockLayout
        {
            Workspace = _workspace,
            OnLayoutChanged = _ => _rev.Value = _rev.Peek() + 1,
            Class = "w-full h-[460px]",
        };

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
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-1.5",
                            Children =
                            [
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Secondary,
                                    OnClick = _ =>
                                    {
                                        if (outlineAutoHidden)
                                        {
                                            _workspace.PinPane("outline");
                                            _status.Value = "Pinned Outline pane back to right dock group.";
                                        }
                                        else if (outlinePane is not null)
                                        {
                                            _workspace.AutoHidePane("outline", DockEdge.Right);
                                            _status.Value = "Auto-hid Outline pane onto right edge strip.";
                                        }
                                        _rev.Value++;
                                    },
                                    Children = [new UIText(outlineAutoHidden ? "Pin Outline" : "Auto-hide Outline")],
                                },
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Secondary,
                                    OnClick = _ =>
                                    {
                                        if (hasFloats)
                                        {
                                            _workspace.RedockFloat(_workspace.Floats[0].Id);
                                            _status.Value = "Re-docked floating Terminal pane.";
                                        }
                                        else
                                        {
                                            _workspace.FloatPane("terminal", 68, 76, 340, 190);
                                            _status.Value = "Floated Terminal pane as a draggable overlay card.";
                                        }
                                        _rev.Value++;
                                    },
                                    Children = [new UIText(hasFloats ? "Redock Terminal" : "Float Terminal")],
                                },
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Secondary,
                                    OnClick = _ =>
                                    {
                                        if (_workspace.IsMaximized)
                                        {
                                            _workspace.RestoreMaximized();
                                            _status.Value = "Restored full split IDE layout.";
                                        }
                                        else
                                        {
                                            _workspace.MaximizePane("doc-main");
                                            _status.Value = "Maximized Program.cs editor document.";
                                        }
                                        _rev.Value++;
                                    },
                                    Children = [new UIText(_workspace.IsMaximized ? "Restore split" : "Maximize editor")],
                                },
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Secondary,
                                    OnClick = _ =>
                                    {
                                        _layout?.OpenPaneSwitcher();
                                        _status.Value = "Opened Ctrl+Tab MRU pane switcher.";
                                    },
                                    Children = [new UIText("MRU Switcher")],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Ghost,
                                    OnClick = _ =>
                                    {
                                        string json = DockLayoutSerializer.Serialize(_workspace);
                                        _status.Value = $"Serialized layout JSON ({json.Length:N0} chars, schema v{DockLayoutSerializer.CurrentSchemaVersion}).";
                                        Toasts?.Show(new ToastOptions { Title = "Dock layout serialized", Description = $"{json.Length:N0} bytes AOT JSON", Tone = ToastTone.Success, DurationMs = 2000 });
                                    },
                                    Children = [new UIText("Serialize JSON")],
                                },
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Ghost,
                                    OnClick = _ =>
                                    {
                                        _workspace = CreateWorkspace();
                                        _status.Value = "Reset IDE workspace to default 8-pane layout.";
                                        _rev.Value++;
                                    },
                                    Children = [new UIText("Reset Layout")],
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "w-full overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
                    Children = [_layout],
                },
                new UIText(_status.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class RibbonGalleryDemo : Component
{
    private readonly State<double> _width = new(880);
    private readonly State<bool> _minimized = new(false);
    private readonly State<bool> _tableSelected = new(true);
    private readonly State<bool> _qatBelow = new(false);
    private readonly State<bool> _bold = new(true);
    private readonly State<bool> _italic = new(false);
    private readonly State<bool> _gridVisible = new(true);
    private readonly State<string> _lastCmd = new("Drag the width slider to watch Ribbon groups progressively collapse from Large → Medium → Small → Overflow.");

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        RibbonCommandItem Cmd(
            string id,
            string label,
            AwAUI.Svg.SvgDocument icon,
            RibbonItemSize size,
            RibbonCommandKind kind = RibbonCommandKind.Button,
            bool isChecked = false,
            Action? onClick = null) => new()
        {
            Id = id,
            Label = label,
            Icon = icon,
            Size = size,
            Kind = kind,
            IsChecked = isChecked,
            OnClick = () =>
            {
                onClick?.Invoke();
                _lastCmd.Value = $"Executed command: {label} ({id})";
                Toasts?.Show(new ToastOptions { Title = label, Description = $"Ribbon command '{id}' invoked.", DurationMs = 1600 });
            },
        };

        var qatStatic = new List<RibbonCommandItem>
        {
            Cmd("save", "Save", ArcIcons.Download, RibbonItemSize.Small),
            Cmd("undo", "Undo", ArcIcons.Undo2, RibbonItemSize.Small),
            Cmd("redo", "Redo", ArcIcons.Redo2, RibbonItemSize.Small),
        };

        var tabs = new List<RibbonTab>
        {
            new()
            {
                Id = "home",
                Header = "Home",
                Groups =
                [
                    new RibbonGroup
                    {
                        Id = "clipboard",
                        Header = "Clipboard",
                        Icon = ArcIcons.ClipboardPaste,
                        CollapsePriority = 1,
                        Items =
                        [
                            Cmd("paste", "Paste", ArcIcons.ClipboardPaste, RibbonItemSize.Large, RibbonCommandKind.Split),
                            Cmd("cut", "Cut", ArcIcons.Trash2, RibbonItemSize.Medium),
                            Cmd("copy", "Copy", ArcIcons.Copy, RibbonItemSize.Medium),
                            Cmd("format", "Format", ArcIcons.Sparkles, RibbonItemSize.Medium),
                        ],
                    },
                    new RibbonGroup
                    {
                        Id = "font",
                        Header = "Font",
                        Icon = ArcIcons.Bold,
                        CollapsePriority = 2,
                        Items =
                        [
                            Cmd("bold", "Bold", ArcIcons.Bold, RibbonItemSize.Medium, RibbonCommandKind.Toggle, _bold.Value, () => _bold.Value = !_bold.Value),
                            Cmd("italic", "Italic", ArcIcons.Italic, RibbonItemSize.Medium, RibbonCommandKind.Toggle, _italic.Value, () => _italic.Value = !_italic.Value),
                            Cmd("underline", "Underline", ArcIcons.Underline, RibbonItemSize.Medium, RibbonCommandKind.Toggle),
                            RibbonCommandItem.Separator("sep-font"),
                            Cmd("color", "Color", ArcIcons.Palette, RibbonItemSize.Medium, RibbonCommandKind.DropDown),
                        ],
                    },
                    new RibbonGroup
                    {
                        Id = "styles",
                        Header = "Styles",
                        Icon = ArcIcons.BookOpen,
                        CollapsePriority = 4,
                        Items =
                        [
                            Cmd("h1", "Heading 1", ArcIcons.Heading1, RibbonItemSize.Large),
                            Cmd("h2", "Heading 2", ArcIcons.Heading2, RibbonItemSize.Large),
                            Cmd("normal", "Normal", ArcIcons.Type, RibbonItemSize.Large),
                        ],
                    },
                    new RibbonGroup
                    {
                        Id = "run",
                        Header = "Run",
                        Icon = ArcIcons.Play,
                        CollapsePriority = 3,
                        Items =
                        [
                            Cmd("run", "Run", ArcIcons.Play, RibbonItemSize.Large),
                            Cmd("debug", "Debug", ArcIcons.Bug, RibbonItemSize.Large),
                        ],
                    },
                ],
            },
            new()
            {
                Id = "insert",
                Header = "Insert",
                Groups =
                [
                    new RibbonGroup
                    {
                        Id = "tables",
                        Header = "Tables",
                        Icon = ArcIcons.Table,
                        Items =
                        [
                            Cmd("table", "Table", ArcIcons.Table, RibbonItemSize.Large),
                            Cmd("spreadsheet", "Sheet", ArcIcons.FileSpreadsheet, RibbonItemSize.Medium),
                        ],
                    },
                    new RibbonGroup
                    {
                        Id = "illustrations",
                        Header = "Illustrations",
                        Icon = ArcIcons.Image,
                        Items =
                        [
                            Cmd("picture", "Picture", ArcIcons.Image, RibbonItemSize.Large),
                            Cmd("chart", "Chart", ArcIcons.ChartBar, RibbonItemSize.Large),
                            Cmd("shapes", "Shapes", ArcIcons.Layers3, RibbonItemSize.Medium),
                        ],
                    },
                    new RibbonGroup
                    {
                        Id = "links",
                        Header = "Links & Notes",
                        Icon = ArcIcons.Link,
                        Items =
                        [
                            Cmd("link", "Hyperlink", ArcIcons.Link, RibbonItemSize.Medium),
                            Cmd("comment", "Comment", ArcIcons.MessageSquare, RibbonItemSize.Medium),
                        ],
                    },
                ],
            },
            new()
            {
                Id = "view",
                Header = "View",
                Groups =
                [
                    new RibbonGroup
                    {
                        Id = "zoom",
                        Header = "Zoom",
                        Icon = ArcIcons.ZoomIn,
                        Items =
                        [
                            Cmd("zoom-in", "Zoom In", ArcIcons.ZoomIn, RibbonItemSize.Large),
                            Cmd("zoom-out", "Zoom Out", ArcIcons.ZoomOut, RibbonItemSize.Large),
                            Cmd("fit", "Fit Page", ArcIcons.Maximize2, RibbonItemSize.Medium),
                        ],
                    },
                    new RibbonGroup
                    {
                        Id = "show",
                        Header = "Show",
                        Icon = ArcIcons.Eye,
                        Items =
                        [
                            Cmd("grid", "Gridlines", ArcIcons.LayoutGrid, RibbonItemSize.Medium, RibbonCommandKind.Toggle, _gridVisible.Value, () => _gridVisible.Value = !_gridVisible.Value),
                            Cmd("minimap", "Minimap", ArcIcons.Monitor, RibbonItemSize.Medium, RibbonCommandKind.Toggle),
                            Cmd("comments", "Comments", ArcIcons.MessageSquare, RibbonItemSize.Medium, RibbonCommandKind.Toggle, isChecked: true),
                        ],
                    },
                ],
            },
        };

        if (_tableSelected.Value)
        {
            tabs.Add(new RibbonTab
            {
                Id = "table-design",
                Header = "Table Design",
                ContextualGroup = "Table Tools",
                ContextualAccent = "#2563eb",
                Groups =
                [
                    new RibbonGroup
                    {
                        Id = "table-options",
                        Header = "Table Style Options",
                        Icon = ArcIcons.Box,
                        Items =
                        [
                            Cmd("header-row", "Header Row", ArcIcons.Check, RibbonItemSize.Medium, RibbonCommandKind.Toggle, isChecked: true),
                            Cmd("banded-rows", "Banded Rows", ArcIcons.Rows2, RibbonItemSize.Medium, RibbonCommandKind.Toggle, isChecked: true),
                            Cmd("total-row", "Total Row", ArcIcons.Columns2, RibbonItemSize.Medium, RibbonCommandKind.Toggle),
                        ],
                    },
                ],
            });
        }

        double currentWidth = _width.Value;
        string collapseTier = currentWidth >= 760 ? "Expanded" : (currentWidth >= 520 ? "Medium collapse" : "Compact overflow");

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                // Responsive width slider + toggles bar
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-3 rounded-control border border-border-subtle bg-surface px-3.5 py-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex min-w-[240px] flex-1 items-center gap-3",
                            Children =
                            [
                                new UIText($"Width: {(int)currentWidth}px") { Class = "w-24 shrink-0 font-mono text-xs font-medium text-foreground" },
                                new Slider
                                {
                                    Min = 320,
                                    Max = 940,
                                    Step = 10,
                                    Value = currentWidth,
                                    ValueChanged = v => _width.Value = v,
                                    Class = "max-w-[240px]",
                                },
                                new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(collapseTier)] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-3",
                            Children =
                            [
                                new SegmentedControl
                                {
                                    Size = ControlSize.Small,
                                    Options = [new("880", "Wide"), new("580", "Medium"), new("360", "Narrow")],
                                    Value = currentWidth >= 760 ? "880" : (currentWidth >= 480 ? "580" : "360"),
                                    ValueChanged = v => _width.Value = double.Parse(v, CultureInfo.InvariantCulture),
                                },
                                new Switch
                                {
                                    Checked = _tableSelected.Value,
                                    CheckedChanged = v => _tableSelected.Value = v,
                                    Label = "Table Tools",
                                },
                                new Switch
                                {
                                    Checked = _qatBelow.Value,
                                    CheckedChanged = v => _qatBelow.Value = v,
                                    Label = "QAT below",
                                },
                                new Switch
                                {
                                    Checked = _minimized.Value,
                                    CheckedChanged = v => _minimized.Value = v,
                                    Label = "Minimized",
                                },
                            ],
                        },
                    ],
                },
                // Simulated Office window frame resized to _width
                new Div
                {
                    Class = "w-full overflow-x-auto",
                    Children =
                    [
                        new Div
                        {
                            Class = "mx-auto flex flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting transition-all",
                            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0}px; max-width: 100%;", currentWidth),
                            Children =
                            [
                                new ArcRibbon
                                {
                                    Tabs = tabs,
                                    ApplicationButtonLabel = "File",
                                    ShowQuickAccessToolBar = true,
                                    QuickAccessPlacement = _qatBelow.Value ? RibbonQuickAccessPlacement.Below : RibbonQuickAccessPlacement.Above,
                                    QuickAccessStaticItems = qatStatic,
                                    DefaultPinnedCommandIds = ["paste", "copy", "run"],
                                    AvailableWidth = currentWidth,
                                    IsMinimized = _minimized.Value,
                                    OnIsMinimizedChange = v => _minimized.Value = v,
                                },
                                new Div
                                {
                                    Class = "flex flex-col gap-1.5 border-t border-border-subtle bg-background px-5 py-4",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex flex-wrap items-center justify-between gap-2",
                                            Children =
                                            [
                                                new UIText("Q4 Product Specification.docx") { Class = "text-xs font-semibold text-foreground" },
                                                new UIText($"Style: {(_bold.Value ? "Bold " : "")}{(_italic.Value ? "Italic " : "")}· Grid: {(_gridVisible.Value ? "On" : "Off")}")
                                                {
                                                    Class = "font-mono text-[11px] text-muted",
                                                },
                                            ],
                                        },
                                        new UIText(_lastCmd.Value) { Class = "text-xs text-secondary" },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class WorkflowGalleryDemo : Component
{
    private WorkflowGraph? _graphField;
    private WorkflowGraph _graph => _graphField ??= CreateAgentPipeline();
    private readonly State<WorkflowEdgeStyle> _edgeStyle = new(WorkflowEdgeStyle.Bezier);
    private readonly State<WorkflowGridStyle> _gridStyle = new(WorkflowGridStyle.Dots);
    private readonly State<int> _runStage = new(2);
    private readonly State<int> _rev = new(0);
    private State<string>? _statusField;
    private State<string> _status => _statusField ??= new(string.Empty);
    private bool _initialized;

    public ToastStore? Toasts { get; set; }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;
        _statusField = new(ApplyRunStage(_runStage.Peek()));
    }

    private static WorkflowGraph CreateAgentPipeline()
    {
        var graph = new WorkflowGraph();
        graph.AddNode(new WorkflowNode
        {
            Id = "trigger",
            Title = "User Prompt",
            Subtitle = "POST /v1/agent/run",
            Category = "Trigger",
            Icon = ArcIcons.Zap,
            X = 24,
            Y = 148,
            Width = 210,
            Ports = [new WorkflowPort { Id = "out", Label = "Prompt", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "prompt" }],
        });
        graph.AddNode(new WorkflowNode
        {
            Id = "planner",
            Title = "LLM Planner",
            Subtitle = "Decompose intent & tools",
            Category = "Agent",
            Icon = ArcIcons.Brain,
            X = 280,
            Y = 64,
            Width = 215,
            Ports =
            [
                new WorkflowPort { Id = "in", Label = "Prompt", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "prompt" },
                new WorkflowPort { Id = "out", Label = "Plan", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "plan" },
            ],
        });
        graph.AddNode(new WorkflowNode
        {
            Id = "rag",
            Title = "Vector Retrieval",
            Subtitle = "Top-5 docs · 42ms",
            Category = "Tool",
            Icon = ArcIcons.Database,
            X = 280,
            Y = 228,
            Width = 215,
            Ports =
            [
                new WorkflowPort { Id = "in", Label = "Query", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "prompt" },
                new WorkflowPort { Id = "out", Label = "Chunks", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "context" },
            ],
        });
        graph.AddNode(new WorkflowNode
        {
            Id = "gate",
            Title = "Confidence Gate",
            Subtitle = "score >= 0.85",
            Category = "Condition",
            Icon = ArcIcons.GitBranch,
            X = 548,
            Y = 140,
            Width = 215,
            Ports =
            [
                new WorkflowPort { Id = "plan", Label = "Plan", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "plan" },
                new WorkflowPort { Id = "ctx", Label = "Context", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "context" },
                new WorkflowPort { Id = "high", Label = "High", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "answer" },
                new WorkflowPort { Id = "low", Label = "Low", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "ticket" },
            ],
        });
        graph.AddNode(new WorkflowNode
        {
            Id = "synth",
            Title = "Synthesize Answer",
            Subtitle = "Stream tokens + citations",
            Category = "Agent",
            Icon = ArcIcons.MessageSquare,
            X = 816,
            Y = 64,
            Width = 215,
            Ports = [new WorkflowPort { Id = "in", Label = "Draft", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "answer" }],
        });
        graph.AddNode(new WorkflowNode
        {
            Id = "review",
            Title = "Human Escalation",
            Subtitle = "Route to #ops-review",
            Category = "Fallback",
            Icon = ArcIcons.TriangleAlert,
            X = 816,
            Y = 228,
            Width = 215,
            Ports = [new WorkflowPort { Id = "in", Label = "Ticket", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "ticket" }],
        });

        graph.AddEdge(new WorkflowEdge("trigger", "planner", "out", "in", "e-trig-plan", "prompt"));
        graph.AddEdge(new WorkflowEdge("trigger", "rag", "out", "in", "e-trig-rag", "query"));
        graph.AddEdge(new WorkflowEdge("planner", "gate", "out", "plan", "e-plan-gate", "plan"));
        graph.AddEdge(new WorkflowEdge("rag", "gate", "out", "ctx", "e-rag-gate", "chunks"));
        graph.AddEdge(new WorkflowEdge("gate", "synth", "high", "in", "e-gate-synth", ">= 0.85"));
        graph.AddEdge(new WorkflowEdge("gate", "review", "low", "in", "e-gate-rev", "< 0.85"));
        return graph;
    }

    private string ApplyRunStage(int stage)
    {
        void SetNode(string id, WorkflowNodeState st)
        {
            if (_graph.FindNode(id) is { } n) n.State = st;
        }
        void SetEdge(string id, WorkflowNodeState st, bool animated)
        {
            if (_graph.FindEdge(id) is { } e)
            {
                e.State = st;
                e.IsAnimated = animated;
            }
        }

        string status;
        switch (stage)
        {
            case 0:
                SetNode("trigger", WorkflowNodeState.Idle);
                SetNode("planner", WorkflowNodeState.Idle);
                SetNode("rag", WorkflowNodeState.Idle);
                SetNode("gate", WorkflowNodeState.Idle);
                SetNode("synth", WorkflowNodeState.Idle);
                SetNode("review", WorkflowNodeState.Idle);
                SetEdge("e-trig-plan", WorkflowNodeState.Idle, false);
                SetEdge("e-trig-rag", WorkflowNodeState.Idle, false);
                SetEdge("e-plan-gate", WorkflowNodeState.Idle, false);
                SetEdge("e-rag-gate", WorkflowNodeState.Idle, false);
                SetEdge("e-gate-synth", WorkflowNodeState.Idle, false);
                SetEdge("e-gate-rev", WorkflowNodeState.Idle, false);
                status = "Stage 0/4 · Idle — click 'Step Run Pulse' to run the AI Agent pipeline.";
                break;
            case 1:
                SetNode("trigger", WorkflowNodeState.Running);
                SetNode("planner", WorkflowNodeState.Idle);
                SetNode("rag", WorkflowNodeState.Idle);
                SetNode("gate", WorkflowNodeState.Idle);
                SetNode("synth", WorkflowNodeState.Idle);
                SetNode("review", WorkflowNodeState.Idle);
                SetEdge("e-trig-plan", WorkflowNodeState.Running, true);
                SetEdge("e-trig-rag", WorkflowNodeState.Running, true);
                SetEdge("e-plan-gate", WorkflowNodeState.Idle, false);
                SetEdge("e-rag-gate", WorkflowNodeState.Idle, false);
                SetEdge("e-gate-synth", WorkflowNodeState.Idle, false);
                SetEdge("e-gate-rev", WorkflowNodeState.Idle, false);
                status = "Stage 1/4 · User Prompt received — fanning out to Planner and Vector Retrieval.";
                break;
            case 2:
                SetNode("trigger", WorkflowNodeState.Succeeded);
                SetNode("planner", WorkflowNodeState.Running);
                SetNode("rag", WorkflowNodeState.Running);
                SetNode("gate", WorkflowNodeState.Idle);
                SetNode("synth", WorkflowNodeState.Idle);
                SetNode("review", WorkflowNodeState.Idle);
                SetEdge("e-trig-plan", WorkflowNodeState.Succeeded, false);
                SetEdge("e-trig-rag", WorkflowNodeState.Succeeded, false);
                SetEdge("e-plan-gate", WorkflowNodeState.Running, true);
                SetEdge("e-rag-gate", WorkflowNodeState.Running, true);
                SetEdge("e-gate-synth", WorkflowNodeState.Idle, false);
                SetEdge("e-gate-rev", WorkflowNodeState.Idle, false);
                status = "Stage 2/4 · LLM Planner & Vector Retrieval streaming context pulses to Confidence Gate.";
                break;
            case 3:
                SetNode("trigger", WorkflowNodeState.Succeeded);
                SetNode("planner", WorkflowNodeState.Succeeded);
                SetNode("rag", WorkflowNodeState.Succeeded);
                SetNode("gate", WorkflowNodeState.Running);
                SetNode("synth", WorkflowNodeState.Running);
                SetNode("review", WorkflowNodeState.Skipped);
                SetEdge("e-trig-plan", WorkflowNodeState.Succeeded, false);
                SetEdge("e-trig-rag", WorkflowNodeState.Succeeded, false);
                SetEdge("e-plan-gate", WorkflowNodeState.Succeeded, false);
                SetEdge("e-rag-gate", WorkflowNodeState.Succeeded, false);
                SetEdge("e-gate-synth", WorkflowNodeState.Running, true);
                SetEdge("e-gate-rev", WorkflowNodeState.Skipped, false);
                status = "Stage 3/4 · Confidence 0.94 >= 0.85 — routing pulse to Synthesize Answer (Human Escalation skipped).";
                break;
            default:
                SetNode("trigger", WorkflowNodeState.Succeeded);
                SetNode("planner", WorkflowNodeState.Succeeded);
                SetNode("rag", WorkflowNodeState.Succeeded);
                SetNode("gate", WorkflowNodeState.Succeeded);
                SetNode("synth", WorkflowNodeState.Succeeded);
                SetNode("review", WorkflowNodeState.Skipped);
                SetEdge("e-trig-plan", WorkflowNodeState.Succeeded, false);
                SetEdge("e-trig-rag", WorkflowNodeState.Succeeded, false);
                SetEdge("e-plan-gate", WorkflowNodeState.Succeeded, false);
                SetEdge("e-rag-gate", WorkflowNodeState.Succeeded, false);
                SetEdge("e-gate-synth", WorkflowNodeState.Succeeded, false);
                SetEdge("e-gate-rev", WorkflowNodeState.Skipped, false);
                status = "Stage 4/4 · Run completed in 412 ms — 5 nodes succeeded, 1 fallback skipped.";
                break;
        }
        _graph.NotifyChanged();
        return status;
    }

    protected override Node Build()
    {
        EnsureInitialized();
        _ = _rev.Value;
        int stage = _runStage.Value;

        var canvas = new WorkflowCanvas
        {
            Graph = _graph,
            GridStyle = _gridStyle.Value,
            EdgeStyle = _edgeStyle.Value,
            Class = "w-full h-full",
        };
        canvas.Overlay =
        [
            new Div
            {
                Class = "absolute top-3 right-3 rounded-full border border-border-subtle bg-surface/90 px-3 py-1 text-[11px] font-medium text-foreground shadow-resting",
                Children = [new UIText($"Run stage {stage} / 4")],
            },
            new Div { Class = "absolute bottom-3 left-3", Children = [new WorkflowZoomControls { Target = canvas }] },
            new Div { Class = "absolute bottom-3 right-3", Children = [new WorkflowMinimap { Target = canvas }] },
        ];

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
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-1.5",
                            Children =
                            [
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Primary,
                                    OnClick = _ =>
                                    {
                                        int next = (stage + 1) % 5;
                                        _runStage.Value = next;
                                        _status.Value = ApplyRunStage(next);
                                        _rev.Value++;
                                    },
                                    Children = [new UIText(stage == 4 ? "Restart Run" : "Step Run Pulse")],
                                },
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Secondary,
                                    OnClick = _ =>
                                    {
                                        var res = WorkflowAutoLayout.Apply(_graph, new WorkflowAutoLayoutOptions
                                        {
                                            Direction = WorkflowLayoutDirection.LeftToRight,
                                            SnapToGrid = true,
                                        });
                                        _status.Value = $"Applied Left-to-Right DAG auto-layout ({res.RankCount} ranks).";
                                        _rev.Value++;
                                    },
                                    Children = [new UIText("Auto-layout L→R")],
                                },
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Secondary,
                                    OnClick = _ =>
                                    {
                                        var res = WorkflowAutoLayout.Apply(_graph, new WorkflowAutoLayoutOptions
                                        {
                                            Direction = WorkflowLayoutDirection.TopToBottom,
                                            SnapToGrid = true,
                                        });
                                        _status.Value = $"Applied Top-to-Bottom DAG auto-layout ({res.RankCount} ranks).";
                                        _rev.Value++;
                                    },
                                    Children = [new UIText("Auto-layout T→B")],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-1.5",
                            Children =
                            [
                                new SegmentedControl
                                {
                                    Size = ControlSize.Small,
                                    Options = [new("Bezier", "Bezier"), new("Orthogonal", "Orthogonal"), new("Straight", "Straight")],
                                    Value = _edgeStyle.Value.ToString(),
                                    ValueChanged = v => _edgeStyle.Value = Enum.Parse<WorkflowEdgeStyle>(v),
                                },
                                new SegmentedControl
                                {
                                    Size = ControlSize.Small,
                                    Options = [new("Dots", "Dots"), new("Lines", "Grid"), new("None", "Plain")],
                                    Value = _gridStyle.Value.ToString(),
                                    ValueChanged = v => _gridStyle.Value = Enum.Parse<WorkflowGridStyle>(v),
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    // WorkflowCanvas clips the graph to its own rounded viewport.
                    Class = "relative h-[460px] w-full rounded-panel border border-border bg-surface shadow-resting",
                    Children = [canvas],
                },
                new UIText(_status.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class SpreadsheetGridGalleryDemo : Component
{
    private DataGridStore? _storeField;
    private DataGridStore _store => _storeField ??= CreateLedgerStore();
    private readonly State<string> _groupMode = new("none");
    private readonly State<string> _filterMode = new("all");
    private readonly State<string> _exportPreview = new(string.Empty);
    private readonly State<string> _exportLabel = new(string.Empty);
    private readonly State<string> _summary = new("160 virtualized rows · 8 columns · Pinned Account (left) & Status (right) · Formula ARR = Seats × UnitPrice × 12.");
    private ArcDataGrid? _grid;

    public ToastStore? Toasts { get; set; }

    private static DataGridStore CreateLedgerStore()
    {
        var cols = new List<DataGridColumn>
        {
            new("account", "Account", DataGridColumnType.Text) { PinSide = DataGridPinSide.Left, Width = 170 },
            new("region", "Region", DataGridColumnType.Select)
            {
                Width = 92,
                SelectOptions = ["NA", "EMEA", "APAC", "LATAM"],
            },
            new("tier", "Tier", DataGridColumnType.Select)
            {
                Width = 108,
                SelectOptions = ["Enterprise", "Growth", "Starter"],
            },
            new("seats", "Seats", DataGridColumnType.Number)
            {
                Width = 86,
                Align = DataGridAlign.Right,
                Aggregate = DataGridAggregate.Sum,
            },
            new("unitPrice", "Price/Seat", DataGridColumnType.Currency)
            {
                Width = 102,
                Align = DataGridAlign.Right,
                Aggregate = DataGridAggregate.Avg,
            },
            new("arr", "ARR (=S×P×12)", DataGridColumnType.Currency)
            {
                Width = 134,
                Align = DataGridAlign.Right,
                Aggregate = DataGridAggregate.Sum,
                Validator = v => v is decimal d && d < 0 ? DataGridValidationResult.Error("ARR must be >= 0") : DataGridValidationResult.Ok,
            },
            new("growth", "YoY Growth", DataGridColumnType.Percent)
            {
                Width = 104,
                Align = DataGridAlign.Right,
                Aggregate = DataGridAggregate.Avg,
            },
            new("status", "Status", DataGridColumnType.Badge) { PinSide = DataGridPinSide.Right, Width = 108 },
        };

        string[] companies =
        [
            "Brightline Labs", "Kestrel Health", "Northstar Cloud", "Fernwood Robotics",
            "Aether Systems", "Vanguard Bio", "Helios Logistics", "Meridian FinTech",
            "Solstice Media", "Cobalt Security", "Stratos Energy", "Harbor Analytics",
        ];
        string[] regions = ["NA", "EMEA", "APAC", "LATAM"];
        string[] tiers = ["Enterprise", "Growth", "Starter"];
        decimal[] prices = [48m, 29m, 15m];
        string[] statuses = ["Active", "Expansion", "Trial", "At Risk"];

        var rows = new List<DataGridRow>(160);
        for (int i = 0; i < 160; i++)
        {
            int tierIdx = i % tiers.Length;
            int seats = tierIdx == 0 ? 120 + (i % 9) * 35 : (tierIdx == 1 ? 30 + (i % 7) * 15 : 8 + (i % 5) * 6);
            decimal unitPrice = prices[tierIdx];
            decimal arr = seats * unitPrice * 12m;
            decimal growth = (decimal)(((i * 7) % 28 + 4) * 0.01);

            rows.Add(new DataGridRow($"acc-{i + 1:D3}", new Dictionary<string, object?>
            {
                ["account"] = $"{companies[i % companies.Length]} #{i + 1:D3}",
                ["region"] = regions[i % regions.Length],
                ["tier"] = tiers[tierIdx],
                ["seats"] = seats,
                ["unitPrice"] = unitPrice,
                ["arr"] = arr,
                ["growth"] = growth,
                ["status"] = statuses[i % statuses.Length],
            })
            {
                PinSide = i == 0 ? DataGridRowPinSide.Top : (i == 159 ? DataGridRowPinSide.Bottom : DataGridRowPinSide.None),
            });
        }
        return new DataGridStore(cols, rows);
    }

    private void ApplyViewControls(string groupMode, string filterMode)
    {
        if (_grid is null) return;
        var state = _grid.GetLayoutState();
        state.GroupBy = groupMode switch
        {
            "region" => ["region"],
            "tier" => ["tier"],
            _ => [],
        };
        state.Filters = new Dictionary<string, DataGridFilterState>(StringComparer.Ordinal);
        if (filterMode == "enterprise")
        {
            state.Filters["tier"] = new DataGridFilterState { Expression = "Enterprise" };
        }
        else if (filterMode == "high-arr")
        {
            state.Filters["arr"] = new DataGridFilterState { Expression = "> 50000" };
        }
        _grid.SetLayoutState(state);
    }

    private void RecalculateArrFormula()
    {
        var edits = new List<(string RowId, string ColumnKey, object? Value)>();
        decimal totalArr = 0m;
        for (int i = 0; i < _store.RowCount; i++)
        {
            var row = _store.Rows[i];
            int seats = Convert.ToInt32(_store.GetValue(i, 3) ?? 0, CultureInfo.InvariantCulture);
            decimal price = Convert.ToDecimal(_store.GetValue(i, 4) ?? 0m, CultureInfo.InvariantCulture);
            decimal computed = seats * price * 12m;
            totalArr += computed;
            edits.Add((row.Id, "arr", computed));
        }
        _store.ApplyCellChanges(edits, DataGridChangeReason.Edit, "Recalculate =Seats*Price*12");
        _summary.Value = $"Formula evaluated across {_store.RowCount} rows · =SUM(ARR) = ${totalArr:N0}.";
        Toasts?.Show(new ToastOptions { Title = "Formula recalculated", Description = $"SUM(ARR) = ${totalArr:N0}", Tone = ToastTone.Success, DurationMs = 1800 });
    }

    private static string TakePreviewLines(string text, int maxLines = 6)
    {
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        return string.Join('\n', lines.Take(maxLines));
    }

    protected override Node Build()
    {
        _grid ??= new ArcDataGrid
        {
            Store = _store,
            Title = "Enterprise ARR Ledger",
            ShowToolbar = true,
            ShowTotals = true,
            ShowStatusBar = true,
            Striped = true,
            Height = 450f,
        };

        decimal sumArr = 0m;
        for (int i = 0; i < _store.RowCount; i++)
        {
            sumArr += Convert.ToDecimal(_store.GetValue(i, 5) ?? 0m, CultureInfo.InvariantCulture);
        }

        var children = new NodeList
        {
            new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-2",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Options = [new("none", "Flat"), new("region", "Group: Region"), new("tier", "Group: Tier")],
                                Value = _groupMode.Value,
                                ValueChanged = v =>
                                {
                                    _groupMode.Value = v;
                                    ApplyViewControls(v, _filterMode.Value);
                                    _summary.Value = v == "none" ? "Cleared row grouping." : $"Grouped ledger by {v.ToUpperInvariant()}.";
                                },
                            },
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Options = [new("all", "All rows"), new("enterprise", "Enterprise"), new("high-arr", "ARR > $50k")],
                                Value = _filterMode.Value,
                                ValueChanged = v =>
                                {
                                    _filterMode.Value = v;
                                    ApplyViewControls(_groupMode.Value, v);
                                    _summary.Value = v == "all" ? "Showing all 160 accounts." : $"Applied filter preset: {v}.";
                                },
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-1.5",
                        Children =
                        [
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => RecalculateArrFormula(),
                                Children = [new UIText("ƒx Recalc ARR")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ =>
                                {
                                    var view = DataGridView.Build(_store);
                                    string csv = DataGridExporter.ExportToCsv(_store, view);
                                    _exportLabel.Value = "ledger.csv";
                                    _exportPreview.Value = TakePreviewLines(csv);
                                    _summary.Value = $"Exported RFC-4180 CSV ({csv.Length:N0} chars, {view.FilteredRows.Count} rows).";
                                    Toasts?.Show(new ToastOptions { Title = "CSV exported", Description = _summary.Value, Tone = ToastTone.Success, DurationMs = 1800 });
                                },
                                Children = [new UIText("CSV")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ =>
                                {
                                    var view = DataGridView.Build(_store);
                                    string tsv = DataGridExporter.ExportToTsv(_store, view);
                                    _exportLabel.Value = "ledger.tsv";
                                    _exportPreview.Value = TakePreviewLines(tsv);
                                    _summary.Value = $"Exported clipboard TSV ({tsv.Length:N0} chars, {view.FilteredRows.Count} rows).";
                                    Toasts?.Show(new ToastOptions { Title = "TSV exported", Description = _summary.Value, Tone = ToastTone.Success, DurationMs = 1800 });
                                },
                                Children = [new UIText("TSV")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ =>
                                {
                                    var view = DataGridView.Build(_store);
                                    byte[] xlsx = DataGridExporter.ExportToXlsx(_store, view);
                                    _summary.Value = $"Exported OOXML .xlsx workbook ({xlsx.Length:N0} bytes).";
                                    Toasts?.Show(new ToastOptions { Title = "XLSX exported", Description = _summary.Value, Tone = ToastTone.Success, DurationMs = 1800 });
                                },
                                Children = [new UIText("XLSX")],
                            },
                        ],
                    },
                ],
            },
            // Formula bar strip
            new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface px-3 py-1.5 font-mono text-xs",
                Children =
                [
                    new UIText("ƒx  ARR = Seats * UnitPrice * 12") { Class = "text-foreground" },
                    new UIText($"SUM(ARR) = ${sumArr:N0} · ROWS = {_store.RowCount}") { Class = "text-secondary" },
                ],
            },
            _grid,
            new UIText(_summary.Value) { Class = "text-xs text-muted" },
        };

        if (!string.IsNullOrEmpty(_exportPreview.Value))
        {
            children.Add(new CodeBlock
            {
                FileName = _exportLabel.Value,
                Language = "text",
                Code = _exportPreview.Value,
                ShowCopyButton = true,
            });
        }

        return new Div { Class = "flex w-full flex-col gap-3", Children = children };
    }
}

internal sealed partial class TerminalGalleryDemo : Component
{
    private ManagedVtBackend? _vtField;
    private ManagedVtBackend _vt => EnsureVt();
    private readonly State<int> _rev = new(0);
    private readonly State<string> _lastInput = new("Click a command chip to inject TrueColor ANSI / box-drawing / OSC sequences, or type directly into the terminal.");

    public ToastStore? Toasts { get; set; }

    private ManagedVtBackend EnsureVt()
    {
        if (_vtField is null)
        {
            _vtField = new(columns: 78, rows: 16, maxScrollback: 300);
            FeedWelcome();
        }
        return _vtField;
    }

    private void FeedWelcome()
    {
        _vt.Feed("\x1b]2;AwA.Arc.Terminal — zsh (78×16)\x07");
        _vt.Feed("\x1b[1;38;2;99;102;241m╭────────────────────────────────────────────────────────╮\x1b[0m\r\n");
        _vt.Feed("\x1b[1;38;2;99;102;241m│\x1b[0m \x1b[1;38;2;56;189;248mAwA.Arc.Terminal\x1b[0m · TrueColor · OSC 8 · CJK Wide Glyphs \x1b[1;38;2;99;102;241m│\x1b[0m\r\n");
        _vt.Feed("\x1b[1;38;2;99;102;241m╰────────────────────────────────────────────────────────╯\x1b[0m\r\n");
        _vt.Feed("\x1b]133;A\x07\x1b[32m➜\x1b[0m \x1b[36m~/code/AwA.Arc\x1b[0m \x1b[90m(main)\x1b[0m dotnet test --filter GallerySmokeTests\r\n");
        _vt.Feed("  \x1b[1;32mPASS\x1b[0m  40 packages · 0 warnings · 0 errors · 中文宽字符对齐 OK\r\n");
        _vt.Feed("  Docs: \x1b]8;;https://awaui.com\x1b\\\x1b[4:3;38;2;56;189;248mhttps://awaui.com\x1b[0m\x1b]8;;\x1b\\\r\n");
    }

    protected override void OnUnmount()
    {
        _vtField?.Dispose();
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5",
                    Children =
                    [
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                _vt.Feed("\r\n\x1b[32m➜\x1b[0m \x1b[33mdotnet test AwA.Arc.slnx\x1b[0m\r\n");
                                _vt.Feed("  ┌──────────────────────────────┬────────┬────────┐\r\n");
                                _vt.Feed("  │ Suite                        │ Status │ Time   │\r\n");
                                _vt.Feed("  ├──────────────────────────────┼────────┼────────┤\r\n");
                                _vt.Feed("  │ AwA.Arc.Productivity.Tests   │ \x1b[1;32mPASS\x1b[0m   │ 1.24s  │\r\n");
                                _vt.Feed("  │ AwA.Arc.MediaAndProtocol     │ \x1b[1;32mPASS\x1b[0m   │ 0.98s  │\r\n");
                                _vt.Feed("  └──────────────────────────────┴────────┴────────┘\r\n");
                                _rev.Value++;
                            },
                            Children = [new UIText("$ dotnet test")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                _vt.Feed("\r\n\x1b[32m➜\x1b[0m \x1b[33mgit log --oneline --graph -n 3\x1b[0m\r\n");
                                _vt.Feed("\x1b[31m*\x1b[0m \x1b[33m8f3a1c2\x1b[0m (\x1b[1;36mHEAD -> main\x1b[0m) feat(gallery): refine application stages\r\n");
                                _vt.Feed("\x1b[31m*\x1b[0m \x1b[33m4b9e20d\x1b[0m perf(3d): DrawingSurface.InvalidatePaint viewport\r\n");
                                _vt.Feed("\x1b[31m*\x1b[0m \x1b[33m1a7c88e\x1b[0m feat(theme): wire Pixel theme & Geist fonts\r\n");
                                _rev.Value++;
                            },
                            Children = [new UIText("$ git log --graph")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                _vt.Feed("\r\n\x1b[32m➜\x1b[0m \x1b[33msys-metrics --rgb\x1b[0m\r\n");
                                _vt.Feed("  CPU \x1b[38;2;74;222;128m████████████\x1b[38;2;71;85;105m░░░░░░░░\x1b[0m 61%  MEM \x1b[38;2;56;189;248m█████████\x1b[38;2;71;85;105m░░░░░░░░░░░\x1b[0m 44%\r\n");
                                _vt.Feed("  GPU \x1b[38;2;192;132;252m███████████████\x1b[38;2;71;85;105m░░░░░\x1b[0m 75%  FPS \x1b[1;38;2;250;204;21m120.0\x1b[0m\r\n");
                                _rev.Value++;
                            },
                            Children = [new UIText("$ sys-metrics")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                _vt.Search("PASS");
                                _lastInput.Value = "Highlighted all scrollback matches for 'PASS'.";
                                _rev.Value++;
                            },
                            Children = [new UIText("Search 'PASS'")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Ghost,
                            OnClick = _ =>
                            {
                                _vt.Feed("\x1b[2J\x1b[H");
                                FeedWelcome();
                                _lastInput.Value = "Reset terminal screen buffer.";
                                _rev.Value++;
                            },
                            Children = [new UIText("Clear & Reset")],
                        },
                    ],
                },
                new Div
                {
                    Class = "w-full overflow-x-auto",
                    Children =
                    [
                        new TerminalView
                        {
                            Backend = _vt,
                            ShowHeader = true,
                            Width = 760f,
                            Height = 330f,
                            OnData = bytes => _lastInput.Value = $"Key input ({bytes.Length} bytes): {Encoding.UTF8.GetString(bytes)}",
                            OnLinkClick = url =>
                            {
                                _lastInput.Value = $"OSC 8 hyperlink clicked: {url}";
                                Toasts?.Show(new ToastOptions { Title = "Terminal Hyperlink", Description = url, DurationMs = 2000 });
                            },
                        },
                    ],
                },
                new UIText(_lastInput.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class PdfViewerGalleryDemo : Component
{
    private readonly SimulatedPdfDocument _document = new(pageCount: 6);
    private readonly State<bool> _showSidebar = new(true);
    private readonly State<string> _status = new("Loaded 6-page SimulatedPdfDocument with Thumbnails, Outline, Search and Safe Links.");
    private PdfViewer? _viewer;

    public ToastStore? Toasts { get; set; }

    protected override void OnUnmount()
    {
        _document.Dispose();
    }

    protected override Node Build()
    {
        _viewer = new PdfViewer
        {
            Document = _document,
            ShowToolbar = true,
            ShowSidebar = _showSidebar.Value,
            Width = 760f,
            Height = 510f,
            OnPageChanged = p => _status.Value = $"Navigated to page {p + 1} of {_document.PageCount}.",
            OnExternalLinkClick = uri =>
            {
                _status.Value = $"Safe external link clicked: {uri}";
                Toasts?.Show(new ToastOptions { Title = "PDF link", Description = uri.ToString(), DurationMs = 2000 });
            },
            OnSelectionChanged = sel =>
            {
                if (!string.IsNullOrEmpty(sel)) _status.Value = $"Selected text: \"{sel}\"";
            },
        };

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
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText($"{_document.PageCount} pages")] },
                                new UIText("SimulatedPdfDocument · Safe link policy active") { Class = "text-xs text-secondary" },
                            ],
                        },
                        new Switch
                        {
                            Checked = _showSidebar.Value,
                            CheckedChanged = v => _showSidebar.Value = v,
                            Label = "Navigation Sidebar",
                        },
                    ],
                },
                new Div
                {
                    Class = "w-full overflow-x-auto flex justify-center",
                    Children = [_viewer],
                },
                new UIText(_status.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class AudioPlayerGalleryDemo : Component
{
    private readonly AudioDemoTrack[] _tracks = MediaDemoAssets.CreateAudioPlaylist();
    private readonly State<int> _trackIndex = new(0);
    private readonly State<bool> _showWaveform = new(true);
    private readonly State<string> _stateLabel = new("Paused");

    public ToastStore? Toasts { get; set; }

    private void SelectTrack(int index)
    {
        int next = ((index % _tracks.Length) + _tracks.Length) % _tracks.Length;
        _trackIndex.Value = next;
    }

    protected override Node Build()
    {
        int idx = _trackIndex.Value;
        var track = _tracks[idx];
        var backend = ArcAudio.Backend;

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-3",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options =
                            [
                                new("0", "Harbor lights"),
                                new("1", "Paper kites"),
                                new("2", "Slow orbit"),
                            ],
                            Value = idx.ToString(CultureInfo.InvariantCulture),
                            ValueChanged = v => SelectTrack(int.Parse(v, CultureInfo.InvariantCulture)),
                        },
                        new Switch
                        {
                            Checked = _showWaveform.Value,
                            CheckedChanged = v => _showWaveform.Value = v,
                            Label = "Waveform",
                        },
                        new Badge
                        {
                            Variant = backend.IsAudible ? BadgeVariant.Default : BadgeVariant.Secondary,
                            Children = [new UIText($"{backend.Name} · {_stateLabel.Value}")],
                        },
                    ],
                },
                new AudioPlayer
                {
                    Key = track.Id,
                    Source = track.Source,
                    Title = track.Title,
                    Subtitle = $"{track.Artist} · {track.Album}",
                    DrawCover = track.DrawCover,
                    ShowWaveform = _showWaveform.Value,
                    DefaultLoop = true,
                    Width = 600f,
                    OnPrevious = () => SelectTrack(idx - 1),
                    OnNext = () => SelectTrack(idx + 1),
                    OnStateChanged = s => _stateLabel.Value = s.ToString(),
                },
                new UIText(track.Description) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class CompactAudioPlayerGalleryDemo : Component
{
    private readonly AudioDemoTrack _track = MediaDemoAssets.CreateAudioPlaylist()[2];

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full justify-center",
            Children =
            [
                new AudioPlayer
                {
                    Source = _track.Source,
                    Title = _track.Title,
                    Subtitle = $"{_track.Artist} · Compact bar",
                    DrawCover = _track.DrawCover,
                    ShowWaveform = false,
                    DefaultLoop = true,
                    Width = 540f,
                },
            ],
        };
    }
}

internal sealed partial class VideoPlayerGalleryDemo : Component
{
    private readonly IVideoPlayer _player = ArcVideo.CreatePlayer();
    private readonly State<VideoStretchMode> _stretch = new(VideoStretchMode.Contain);
    private readonly State<int> _rev = new(0);

    public ToastStore? Toasts { get; set; }

    protected override void OnMount()
    {
        _player.PositionChanged += OnPlayerChanged;
        _player.StateChanged += OnPlayerChanged;
        _ = _player.LoadAsync(MediaDemoAssets.Aurora);
    }

    private void OnPlayerChanged(object? sender, EventArgs e)
    {
        _rev.Value = _rev.Peek() + 1;
    }

    protected override void OnUnmount()
    {
        _player.PositionChanged -= OnPlayerChanged;
        _player.StateChanged -= OnPlayerChanged;
        _player.Dispose();
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        var chapters = MediaDemoAssets.AuroraChapters.Cues;
        var currentChapter = VideoChapters.At(chapters, _player.Position);

        var chapterPills = new NodeList();
        for (int i = 0; i < chapters.Count; i++)
        {
            var cue = chapters[i];
            bool active = ReferenceEquals(cue, currentChapter);
            chapterPills.Add(new ArcButton
            {
                Size = ControlSize.Small,
                Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
                OnClick = _ =>
                {
                    _player.Seek(cue.Start + TimeSpan.FromMilliseconds(150));
                    _rev.Value = _rev.Peek() + 1;
                    Toasts?.Show(new ToastOptions { Title = $"Chapter {i + 1}", Description = cue.Text, DurationMs = 1500 });
                },
                Children = [new UIText($"{cue.Start:mm\\:ss} · {cue.Text}")],
            });
        }

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex w-full max-w-[700px] flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new UIText("Aurora (1280×720 · 12s) · WebVTT Captions & Chapters") { Class = "text-xs font-medium text-secondary" },
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options = [new("Contain", "Contain"), new("Cover", "Cover"), new("Fill", "Fill")],
                            Value = _stretch.Value.ToString(),
                            ValueChanged = v => _stretch.Value = Enum.Parse<VideoStretchMode>(v),
                        },
                    ],
                },
                new Div
                {
                    Class = "w-full overflow-x-auto flex justify-center",
                    Children =
                    [
                        new VideoPlayer
                        {
                            Player = _player,
                            Title = "Aurora",
                            Poster = MediaDemoAssets.AuroraPoster,
                            TextTracks =
                            [
                                MediaDemoAssets.AuroraCaptionsEn,
                                MediaDemoAssets.AuroraCaptionsZhCn,
                                MediaDemoAssets.AuroraCaptionsZhTw,
                                MediaDemoAssets.AuroraChapters,
                            ],
                            Stretch = _stretch.Value,
                            Width = 700f,
                            Height = 394f,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = chapterPills,
                },
            ],
        };
    }
}

internal sealed partial class VideoPlayerFilmsGalleryDemo : Component
{
    private readonly State<string> _film = new("sintel");

    protected override Node Build()
    {
        string key = _film.Value;
        bool bunny = string.Equals(key, "bunny", StringComparison.Ordinal);

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new SegmentedControl
                {
                    Size = ControlSize.Small,
                    Options =
                    [
                        new("sintel", "Sintel (52s)"),
                        new("bunny", "Big Buck Bunny (33s)"),
                    ],
                    Value = key,
                    ValueChanged = v => _film.Value = v,
                },
                new Div
                {
                    Class = "w-full overflow-x-auto flex justify-center",
                    Children =
                    [
                        new VideoPlayer
                        {
                            Key = key,
                            Title = bunny ? "Big Buck Bunny" : "Sintel",
                            Source = bunny ? MediaDemoAssets.BigBuckBunny : MediaDemoAssets.Sintel,
                            Poster = bunny ? MediaDemoAssets.BigBuckBunnyPoster : MediaDemoAssets.SintelPoster,
                            Width = 700f,
                            Height = 394f,
                        },
                    ],
                },
                new UIText(bunny
                    ? "Big Buck Bunny trailer © Blender Foundation, peach.blender.org, CC BY 3.0"
                    : "Sintel trailer © Blender Foundation, durian.blender.org, CC BY 3.0")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }
}

internal sealed partial class VideoPlayerCaptionsGalleryDemo : Component
{
    private readonly State<double> _scale = new(1.0);
    private readonly State<double> _opacity = new(0.8);

    protected override Node Build()
    {
        double scale = _scale.Value;
        double opacity = _opacity.Value;

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "w-full overflow-x-auto flex justify-center",
                    Children =
                    [
                        new VideoPlayer
                        {
                            Title = "Aurora · Captions",
                            Source = MediaDemoAssets.Aurora,
                            Poster = MediaDemoAssets.AuroraPoster,
                            TextTracks =
                            [
                                MediaDemoAssets.AuroraCaptionsEnDefault,
                                MediaDemoAssets.AuroraCaptionsZhCn,
                                MediaDemoAssets.AuroraCaptionsZhTw,
                            ],
                            CaptionFontScale = scale,
                            CaptionBackgroundOpacity = opacity,
                            Width = 700f,
                            Height = 394f,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex w-full max-w-[700px] flex-wrap items-center justify-between gap-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new UIText($"Text size {scale:0.00}x") { Class = "text-xs text-muted min-w-[96px]" },
                                new Slider
                                {
                                    Min = 0.75,
                                    Max = 2.0,
                                    Step = 0.05,
                                    Value = scale,
                                    ValueChanged = v => _scale.Value = v,
                                    Class = "w-[180px]",
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new UIText($"Box opacity {opacity * 100:0}%") { Class = "text-xs text-muted min-w-[104px]" },
                                new Slider
                                {
                                    Min = 0.0,
                                    Max = 1.0,
                                    Step = 0.05,
                                    Value = opacity,
                                    ValueChanged = v => _opacity.Value = v,
                                    Class = "w-[180px]",
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class VideoSurfaceCustomChromeGalleryDemo : Component
{
    private readonly IVideoPlayer _player = ArcVideo.CreatePlayer();
    private readonly State<int> _rev = new(0);

    protected override void OnMount()
    {
        _player.StateChanged += OnUpdated;
        _player.PositionChanged += OnUpdated;
        _player.DurationChanged += OnUpdated;
        _ = _player.LoadAsync(MediaDemoAssets.Aurora);
    }

    private void OnUpdated(object? sender, EventArgs e)
    {
        _rev.Value = _rev.Peek() + 1;
    }

    protected override void OnUnmount()
    {
        _player.StateChanged -= OnUpdated;
        _player.PositionChanged -= OnUpdated;
        _player.DurationChanged -= OnUpdated;
        _player.Dispose();
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        var backend = ArcVideo.Backend;
        bool playing = _player.State == VideoPlaybackState.Playing;

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "overflow-hidden rounded-panel border border-border shadow-resting",
                    Children =
                    [
                        new VideoSurface
                        {
                            Player = _player,
                            Poster = MediaDemoAssets.AuroraPoster,
                            Width = 600f,
                            Height = 338f,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Primary,
                            OnClick = _ => { if (playing) _player.Pause(); else _player.Play(); },
                            Children = [new UIText(playing ? "Pause" : "Play")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ => _player.Seek(_player.Position - TimeSpan.FromSeconds(5)),
                            Children = [new UIText("Back 5 s")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ => _player.Seek(_player.Position + TimeSpan.FromSeconds(5)),
                            Children = [new UIText("Forward 5 s")],
                        },
                        new Span
                        {
                            Class = "font-mono text-xs text-secondary px-2",
                            Children = [new UIText($"{_player.Position:mm\\:ss} / {_player.Duration:mm\\:ss}")],
                        },
                        new Badge
                        {
                            Variant = backend.IsReal ? BadgeVariant.Default : BadgeVariant.Secondary,
                            Children = [new UIText($"Backend: {backend.Name} · {backend.SupportedFrames} · mp4={backend.CanPlayType("video/mp4")}")],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class Graphics3DGalleryDemo : Component
{
    private const string DafeiyuAssetPath = "Assets/Graphics3D/Dafeiyu.glb";

    private readonly State<byte[]?> _glbBytes = new(GalleryAssets.TryGetSync(DafeiyuAssetPath));
    private readonly State<bool> _loadFailed = new(false);
    private readonly State<string> _clip = new("Idle");
    private readonly State<string> _cameraPreset = new("hero");
    private readonly State<string> _picked = new("Drag to orbit, scroll to zoom, right-drag to pan, or click any part of Dafeiyu to test Raycaster picking.");

    private ModelViewer? _viewer;
    private bool _loadStarted;

    public ToastStore? Toasts { get; set; }

    protected override void OnMount()
    {
        if (_glbBytes.Value is null && !_loadStarted)
        {
            _loadStarted = true;
            _ = FetchDafeiyuAsync();
        }
    }

    private async System.Threading.Tasks.Task FetchDafeiyuAsync()
    {
        try
        {
            byte[] bytes = await GalleryAssets.LoadBytesAsync(DafeiyuAssetPath);
            if (!IsMounted) return;
            if (bytes.Length > 0)
            {
                _glbBytes.Value = bytes;
            }
            else
            {
                _loadFailed.Value = true;
            }
        }
        catch
        {
            if (IsMounted)
            {
                _loadFailed.Value = true;
            }
        }
    }

    private void ApplyAnimation(string clip)
    {
        _clip.Value = clip;
        if (_viewer is null) return;
        if (string.Equals(clip, "Still", StringComparison.Ordinal))
        {
            _viewer.StopAnimation();
        }
        else
        {
            _viewer.PlayAnimation(clip);
        }
    }

    private void ApplyCameraPreset(string preset)
    {
        _cameraPreset.Value = preset;
        if (_viewer is null) return;
        switch (preset)
        {
            case "front":
                _viewer.FrameFromDirection(new Vector3(0f, 0.05f, 1f), padding: 1.25f, saveAsDefault: false);
                break;
            case "side":
                _viewer.FrameFromDirection(new Vector3(1f, 0.08f, 0.15f), padding: 1.25f, saveAsDefault: false);
                break;
            case "back":
                _viewer.FrameFromDirection(new Vector3(0f, 0.08f, -1f), padding: 1.25f, saveAsDefault: false);
                break;
            default:
                _viewer.ResetView();
                break;
        }
    }

    protected override Node Build()
    {
        byte[]? glb = _glbBytes.Value;
        if (glb is null || glb.Length == 0)
        {
            string msg = _loadFailed.Value
                ? "Failed to load Dafeiyu.glb from Assets/Graphics3D/Dafeiyu.glb."
                : "Loading 3D model Dafeiyu.glb…";
            return new Div
            {
                Class = "flex h-[480px] w-full max-w-[700px] items-center justify-center rounded-panel border border-border bg-surface-muted text-sm text-secondary",
                Children = [new UIText(msg)],
            };
        }

        _viewer ??= new ModelViewer
        {
            GltfBytes = glb,
            DefaultPreset = ModelViewerEnvironmentPreset.None,
            ToneMapping = ToneMapping.None,
            ShadowIntensity = 0.3f,
            DefaultAnimation = "Idle",
            ShowEnvironmentPresets = false,
            Width = 700f,
            Height = 480f,
            OnModelLoaded = () =>
            {
                // Match ArcGallery's hero framing for Dafeiyu: slightly angled front 3/4 view.
                _viewer?.FrameFromDirection(new Vector3(0.18f, 0.06f, 1f), padding: 1.08f, saveAsDefault: true);
            },
            OnPick = hit =>
            {
                _picked.Value = hit is { } h && h.Object is { } obj
                    ? $"Raycaster hit: {(string.IsNullOrWhiteSpace(obj.Name) ? "Mesh" : obj.Name)} (distance {h.Distance:F2})"
                    : "Raycaster: background clicked";
            },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex w-full max-w-[700px] flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options =
                            [
                                new("Idle", "Idle"),
                                new("Swim", "Swim"),
                                new("Wave", "Wave"),
                                new("Still", "Still"),
                            ],
                            Value = _clip.Value,
                            ValueChanged = ApplyAnimation,
                        },
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options =
                            [
                                new("hero", "Hero"),
                                new("front", "Front"),
                                new("side", "Side"),
                                new("back", "Back"),
                            ],
                            Value = _cameraPreset.Value,
                            ValueChanged = ApplyCameraPreset,
                        },
                    ],
                },
                new Div
                {
                    Class = "w-full overflow-x-auto flex justify-center",
                    Children = [_viewer],
                },
                new UIText(_picked.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class ModelViewerLightingGalleryDemo : Component
{
    private readonly State<string> _environment = new("Studio");
    private readonly State<bool> _autoRotate = new(false);
    private readonly State<double> _shadow = new(35d);
    private Group? _model;
    private ModelViewer? _viewer;

    private Group EnsureModel()
    {
        if (_model is not null) return _model;
        // Polished gold metal, coated red box, and matte white cone (from ArcGallery ModelViewer/Lighting).
        var model = new Group { Name = "LightingShowcase" };
        model.Add(new Mesh(
            new SphereGeometry(0.55f, 64, 32),
            new StandardMaterial { Color = ColorF.FromHex(0xf5c451), Roughness = 0.18f, Metalness = 1f })
        {
            Name = "GoldSphere",
            Position = new Vector3(-1.3f, 0.55f, 0f),
        });
        model.Add(new Mesh(
            new RoundedBoxGeometry(0.9f, 0.9f, 0.9f, 4, 0.12f),
            new PhysicalMaterial
            {
                Color = ColorF.FromHex(0xb91c1c),
                Roughness = 0.45f,
                Clearcoat = 1f,
                ClearcoatRoughness = 0.05f,
            })
        {
            Name = "ClearcoatBox",
            Position = new Vector3(0f, 0.45f, 0f),
        });
        model.Add(new Mesh(
            new ConeGeometry(0.5f, 1.1f, 64),
            new StandardMaterial { Color = ColorF.FromHex(0xf4f4f5), Roughness = 0.85f })
        {
            Name = "MatteCone",
            Position = new Vector3(1.3f, 0.55f, 0f),
        });
        _model = model;
        return model;
    }

    protected override Node Build()
    {
        string env = _environment.Value;
        bool autoRotate = _autoRotate.Value;
        double shadowPct = _shadow.Value;

        var preset = env switch
        {
            "Outdoor" => ModelViewerEnvironmentPreset.Outdoor,
            "Sunset" => ModelViewerEnvironmentPreset.Sunset,
            "None" => ModelViewerEnvironmentPreset.None,
            _ => ModelViewerEnvironmentPreset.Studio,
        };

        _viewer ??= new ModelViewer
        {
            Model = EnsureModel(),
            ShowEnvironmentPresets = false,
            Width = 700f,
            Height = 340f,
            OnAutoRotateChanged = v => _autoRotate.Value = v,
        };
        _viewer.DefaultPreset = preset;
        _viewer.ShadowIntensity = (float)(shadowPct / 100d);

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "w-full overflow-x-auto flex justify-center",
                    Children = [_viewer],
                },
                new Div
                {
                    Class = "flex w-full max-w-[700px] flex-wrap items-center justify-between gap-4",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options =
                            [
                                new("Studio", "Studio"),
                                new("Outdoor", "Outdoor"),
                                new("Sunset", "Sunset"),
                                new("None", "None"),
                            ],
                            Value = env,
                            ValueChanged = v =>
                            {
                                _environment.Value = v;
                                _viewer?.SetPreset(v switch
                                {
                                    "Outdoor" => ModelViewerEnvironmentPreset.Outdoor,
                                    "Sunset" => ModelViewerEnvironmentPreset.Sunset,
                                    "None" => ModelViewerEnvironmentPreset.None,
                                    _ => ModelViewerEnvironmentPreset.Studio,
                                });
                            },
                        },
                        new Switch
                        {
                            Checked = autoRotate,
                            CheckedChanged = v =>
                            {
                                _autoRotate.Value = v;
                                _viewer?.SetAutoRotate(v);
                            },
                            Label = "Auto-rotate",
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new UIText($"Shadow {shadowPct:0}%") { Class = "text-xs text-muted min-w-[68px]" },
                                new Slider
                                {
                                    Min = 0,
                                    Max = 100,
                                    Step = 5,
                                    Value = shadowPct,
                                    ValueChanged = v =>
                                    {
                                        _shadow.Value = v;
                                        if (_viewer is not null)
                                        {
                                            _viewer.ShadowIntensity = (float)(v / 100d);
                                            _viewer.RequestRender();
                                        }
                                    },
                                    Class = "w-[160px]",
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class RawViewport3DGalleryDemo : Component
{
    private Scene? _scene;
    private PerspectiveCamera? _camera;
    private OrbitControls? _orbit;
    private Mesh? _box;
    private readonly State<bool> _spin = new(true);
    private readonly State<bool> _wireframe = new(false);

    private void EnsureScene()
    {
        if (_scene is not null) return;
        // Lit scene with shadows on a floor plane (from ArcGallery Viewport3D/Preview).
        var scene = new Scene { Background = ColorF.FromHex(0x14171f) };
        var floor = new Mesh(
            new PlaneGeometry(12f, 12f),
            new StandardMaterial { Color = ColorF.FromHex(0x8a8f98), Roughness = 0.9f })
        {
            Name = "Floor",
            ReceiveShadow = true,
        };
        floor.RotateX(-MathF.PI / 2f);

        _box = new Mesh(
            new BoxGeometry(1f, 1f, 1f),
            new StandardMaterial { Color = ColorF.FromHex(0xe5484d), Roughness = 0.4f })
        {
            Name = "RedBox",
            Position = new Vector3(-1.2f, 0.5f, 0f),
            CastShadow = true,
            ReceiveShadow = true,
        };
        var sphere = new Mesh(
            new SphereGeometry(0.6f, 48, 24),
            new StandardMaterial { Color = ColorF.FromHex(0x3e63dd), Roughness = 0.25f, Metalness = 0.1f })
        {
            Name = "BlueSphere",
            Position = new Vector3(0.9f, 0.6f, 0.3f),
            CastShadow = true,
            ReceiveShadow = true,
        };
        var sun = new DirectionalLight(3f) { Position = new Vector3(3f, 5f, 2f), CastShadow = true };
        sun.Shadow.AutoFit = true;
        sun.Shadow.Radius = 2f;

        scene.Add(floor, _box, sphere, sun, new AmbientLight(0.4f),
            new HemisphereLight(ColorF.FromHex(0xbfd4ff), ColorF.FromHex(0x30281c), 0.6f));

        var target = new Vector3(0f, 0.4f, 0f);
        var camera = new PerspectiveCamera(45f, 660f / 320f, 0.1f, 100f)
        {
            Position = new Vector3(3.2f, 2.6f, 4.2f),
        };
        camera.LookAt(target);

        var orbit = new OrbitControls(camera)
        {
            Target = target,
            EnableDamping = true,
            DampingFactor = 0.08f,
            MinDistance = 2f,
            MaxDistance = 12f,
            MaxPolarAngle = (MathF.PI / 2f) - 0.05f,
        };
        orbit.Update(0f);

        _scene = scene;
        _camera = camera;
        _orbit = orbit;
    }

    private void OnFrameRendering(Viewport3DFrameEventArgs e)
    {
        if (_spin.Peek() && _box is not null)
        {
            _box.RotateY((float)e.Elapsed.TotalSeconds * 1.2f);
            e.RequestNextFrame = true;
        }
    }

    protected override Node Build()
    {
        EnsureScene();
        bool spin = _spin.Value;
        bool wire = _wireframe.Value;

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-5",
                    Children =
                    [
                        new Switch
                        {
                            Checked = spin,
                            CheckedChanged = v => _spin.Value = v,
                            Label = "Spin the box",
                        },
                        new Switch
                        {
                            Checked = wire,
                            CheckedChanged = v => _wireframe.Value = v,
                            Label = "Wireframe mode",
                        },
                    ],
                },
                new Div
                {
                    Class = "overflow-hidden rounded-panel border border-border shadow-resting",
                    Children =
                    [
                        new Viewport3D
                        {
                            Scene = _scene,
                            Camera = _camera,
                            Orbit = _orbit,
                            Wireframe = wire,
                            Shadows = true,
                            // OnFrameRendering requests the next spin frame. Start a fresh
                            // frame when toggled, without a second continuous host clock.
                            RenderVersion = spin ? 1 : 0,
                            OnFrameRendering = OnFrameRendering,
                            Width = 660f,
                            Height = 320f,
                        },
                    ],
                },
            ],
        };
    }
}
