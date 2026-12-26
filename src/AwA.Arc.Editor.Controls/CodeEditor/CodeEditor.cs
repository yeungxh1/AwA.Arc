using System.Runtime.CompilerServices;
using AwAUI;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Commands;
using AwA.Arc.Editor.Config;
using AwA.Arc.Editor.Contrib;
using AwA.Arc.Editor.Contrib.SemanticTokens;
using AwA.Arc.Editor.Cursor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Languages.BuiltIn;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using AwA.Arc.Editor.Platform.Markers;
using AwA.Arc.Editor.Services;
using AwA.Arc.Editor.Standalone;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;
using EditCommand = AwA.Arc.Editor.Commands.ICommand;
using EditorViewModel = AwA.Arc.Editor.ViewModel.ViewModel;
using PlatformCommand = AwA.Arc.Editor.Platform.Command;

namespace AwA.Arc;

/// <summary>
/// Full Monaco-architecture code editor control for AwAUI: piece tree buffer with undo/redo, 89 built-in Monarch
/// languages, multi-cursor, auto-closing pairs &amp; auto-indent, word wrap, 5-layer self-drawn viewport with ASCII
/// <c>GlyphRun</c> fast path, Wave 0 IME composition, minimap, overview ruler, sticky scroll, folding, find/replace,
/// snippets, language feature overlays, and LSP integration.
/// </summary>
public sealed partial class CodeEditor : Component, IEditorActionHost, IContextKeyServiceProvider, ICodeEditorService, IServicesAccessor
{
    private static readonly MonospaceLineBreaksComputerFactory s_sharedLineBreaksFactory = new(
        WrappingOptions.WordWrapBreakBeforeCharacters,
        WrappingOptions.WordWrapBreakAfterCharacters);
    private static readonly IReadOnlyList<string> s_defaultMonoFonts =
        ["JetBrains Mono", "SF Mono", "Menlo", "Cascadia Code", "Consolas", "monospace"];
    private static int s_nextEditorId;
    private static readonly ConditionalWeakTable<TextModel, SharedSemanticTokensHost> s_semanticTokensHosts = new();

    private readonly int _editorId = Interlocked.Increment(ref s_nextEditorId);
    private readonly State<int> _overlayVersion = new(0);
    private readonly State<int> _cursorVersion = new(0);
    private Action<DrawingSurfacePaintContext>? _drawBg;
    private Action<DrawingSurfacePaintContext>? _drawSel;
    private Action<DrawingSurfacePaintContext>? _drawText;
    private Action<DrawingSurfacePaintContext>? _drawDeco;
    private Action<DrawingSurfacePaintContext>? _drawCursor;
    private Action<DrawingSurfacePaintContext>? _drawGutter;
    private Action<DrawingSurfacePaintContext>? _drawMinimap;
    private Action<DrawingSurfacePaintContext>? _drawOverview;
    private Action<DrawingSurfacePaintContext>? _drawScroll;
    private Action<PointerEvent>? _onPointerDownDelegate;
    private Action<PointerEvent>? _onPointerMoveDelegate;
    private Action<PointerEvent>? _onPointerUpDelegate;
    private Action<PointerEvent>? _onPointerLeaveDelegate;
    private Action<WheelEvent>? _onWheelDelegate;
    private Action<KeyEvent>? _onKeyDownDelegate;
    private Action<KeyEvent>? _onKeyUpDelegate;
    private Action<FocusEvent>? _onFocusDelegate;
    private Action<FocusEvent>? _onBlurDelegate;
    private Func<string?>? _bindRootClass;
    private bool _cachedBorderless;
    private string? _cachedUserClass;
    private readonly Ref<Element> _viewportRef = new();
    private readonly Ref<Element> _bgRef = new();
    private readonly Ref<Element> _selRef = new();
    private readonly Ref<Element> _textRef = new();
    private readonly Ref<Element> _decoRef = new();
    private readonly Ref<Element> _cursorRef = new();
    private readonly Ref<Element> _gutterRef = new();
    private readonly Ref<Element> _minimapRef = new();
    private readonly Ref<Element> _overviewRef = new();
    private readonly Ref<Element> _scrollRef = new();

    private readonly Dictionary<string, Func<Node?>> _overlaySlots = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CodeEditorAction> _actions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EditorCommand> _editorCommands = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EditorContributionDescription> _pendingContributions = new(StringComparer.Ordinal);
    private readonly List<(string Id, ICodeEditorContribution Instance)> _contributionInstances = [];
    private readonly bool[] _finishedInstantiation = new bool[4];

    private readonly Emitter<string> _onWillType = new();
    private readonly Emitter<string> _onDidType = new();
    private readonly Emitter<TextRange> _onDidPaste = new();
    private readonly Emitter<CursorStateChangedEvent> _onDidChangeCursorSelection = new();
    private readonly Emitter<ScrollChangedEvent> _onDidScrollChange = new();
    private readonly Emitter<ModelContentChangedEvent> _onDidChangeModelContent = new();
    private readonly Emitter<ModelDecorationsChangedEvent> _onDidChangeModelDecorations = new();
    private readonly Emitter<ModelLanguageChangedEvent> _onDidChangeModelLanguage = new();
    private readonly Emitter<ModelOptionsChangedEvent> _onDidChangeModelOptions = new();
    private readonly Emitter<ModelTokensChangedEvent> _onDidChangeModelTokens = new();
    private readonly Emitter<ContentSizeChangedEvent> _onDidContentSizeChange = new();
    private readonly Emitter<bool> _onDidChangeTextFocus = new();
    private readonly Emitter<EditorViewModel> _onDidChangeViewModel = new();
    private readonly Emitter<Size> _onDidLayoutChange = new();
    private readonly Emitter<object?> _onDidChangeViewZones = new();
    private readonly Emitter<object?> _onDidChangeHiddenAreas = new();
    private readonly Emitter<CodeEditorMouseEvent> _onMouseDown = new();
    private readonly Emitter<CodeEditorMouseEvent> _onMouseUp = new();
    private readonly Emitter<CodeEditorMouseEvent> _onMouseMove = new();
    private readonly Emitter<PointerEvent> _onMouseLeave = new();
    private readonly Emitter<KeyEvent> _onKeyDown = new();
    private readonly Emitter<KeyEvent> _onKeyUp = new();
    private readonly Emitter<object?> _onPointerDragEnded = new();
    private readonly Emitter<object?> _onDidChangeConfiguration = new();
    private readonly Emitter<object?> _onDidChangeTheme = new();

    private readonly IDisposable? _markerDecorationsRegistration;
    private CodeEditorModeContext? _modeContext;
    private readonly CodeEditorSurface _surface;
    private readonly IContextKey<bool> _editorTextFocusKey;
    private readonly IContextKey<bool> _textInputFocusKey;
    private readonly IContextKey<bool> _editorFocusKey;
    private readonly IContextKey<bool> _editorReadOnlyKey;
    private readonly IContextKey<bool> _editorHasSelectionKey;
    private readonly IContextKey<bool> _editorHasMultipleSelectionsKey;

    private readonly HashSet<string> _registeredBuiltInLanguages = new(StringComparer.OrdinalIgnoreCase);
    private IAttachedView? _attachedView;
    private ViewEventHandler? _revealHandler;
    private CommandService? _commandService;
    private bool _syncingText;
    private bool _textDirty;
    private string _text = string.Empty;
    private bool _attached;
    private bool _contributionsInitialized;
    private bool _textFocused;
    private bool _canUndo;
    private bool _canRedo;
    private int _lastPrimaryLine = -1;
    private string _lastPropText = string.Empty;
    private string _lastPropLang = LanguageIds.PlaintextLanguageId;
    private bool _lastPropReadOnly;
    private int _lastPropTabSize = 4;
    private bool _lastPropInsertSpaces = true;
    private bool _lastPropWordWrap;
    private bool _showLineNumbers = true;
    private bool _lastPropShowLineNumbers = true;
    private string _lineNumbersMode = "on";
    private string _lastPropLineNumbersMode = "on";
    private double _lineHeightPx;
    private double _lastPropLineHeightPx;
    private bool _lastPropShowMinimap = true;
    private bool _lastPropShowIndentGuides = true;
    private bool _lastPropSmoothScrolling;
    private bool _stickyScroll = true;
    private bool _lastPropStickyScroll = true;
    private int _stickyScrollMaxLineCount = 5;
    private int _lastPropStickyScrollMaxLineCount = 5;
    private int _minimapScale = 1;
    private int _lastPropMinimapScale = 1;
    private string _minimapShowSlider = "always";
    private string _lastPropMinimapShowSlider = "always";
    private int _minimapMaxColumn = 120;
    private int _lastPropMinimapMaxColumn = 120;
    private bool _minimapRenderCharacters = true;
    private bool _lastPropMinimapRenderCharacters = true;
    private bool _showCodeLens = true;
    private bool _lastPropShowCodeLens = true;
    private string _cursorStyle = "line";
    private string _lastPropCursorStyle = "line";
    private string _cursorBlinking = "blink";
    private string _lastPropCursorBlinking = "blink";
    private string _cursorSmoothCaretAnimation = "off";
    private string _lastPropCursorSmoothCaretAnimation = "off";
    private string _renderWhitespace = "selection";
    private string _lastPropRenderWhitespace = "selection";
    private bool _bracketPairColorizationEnabled = true;
    private bool _lastPropBracketPairColorizationEnabled = true;
    private bool _hoverEnabled = true;
    private bool _lastPropHoverEnabled = true;
    private int _hoverDelayMs = 300;
    private int _lastPropHoverDelayMs = 300;
    private bool _quickSuggestions = true;
    private bool _lastPropQuickSuggestions = true;
    private bool _suggestOnTriggerCharacters = true;
    private bool _lastPropSuggestOnTriggerCharacters = true;
    private string _acceptSuggestionOnEnter = "on";
    private string _lastPropAcceptSuggestionOnEnter = "on";
    private string _findSeedSearchStringFromSelection = "always";
    private string _lastPropFindSeedSearchStringFromSelection = "always";
    private string _findAutoFindInSelection = "never";
    private string _lastPropFindAutoFindInSelection = "never";
    private int _accessibilityPageSize = 500;
    private int _lastPropAccessibilityPageSize = 500;
    private bool _hoverPointerCursor;
    private CodeEditorSurfaceCursor _surfaceHoverCursor = CodeEditorSurfaceCursor.Text;
    private bool _useVsCodeDarkModernPalette;
    private bool _lastUseVsCodeDarkModernPalette;
    private ArcDesignTokens? _lastTokens;
    private SharedSemanticTokensHost? _semanticTokensHost;

    internal static UndoRedoService CreateDocumentHistory() => new(new NoDialogs(), new NoNotifications());

    public EditorDocument? Document { get; }

    public CodeEditor() : this(null) { }

    /// <summary>Creates an independent view over a caller-owned document, or a standalone editor for null.</summary>
    public CodeEditor(EditorDocument? document)
    {
        document?.EnsureOpen();
        Document = document;
        LanguageServices = document?.Services ?? new LanguageServices();

        UpdateTokenTheme(ArcThemeManager.Peek().Appearance == ArcAppearance.Dark);

        CommandsRegistry = new CommandsRegistry();
        KeybindingsRegistry = new KeybindingsRegistry(CommandsRegistry);
        CoreCommandsRegistration.Register(CommandsRegistry, KeybindingsRegistry);
        ContextKeyService = new ContextKeyService();

        _editorTextFocusKey = EditorContextKeys.EditorTextFocus.BindTo(ContextKeyService);
        _textInputFocusKey = EditorContextKeys.TextInputFocus.BindTo(ContextKeyService);
        _editorFocusKey = EditorContextKeys.Focus.BindTo(ContextKeyService);
        _editorReadOnlyKey = EditorContextKeys.ReadOnly.BindTo(ContextKeyService);
        _editorHasSelectionKey = EditorContextKeys.HasNonEmptySelection.BindTo(ContextKeyService);
        _editorHasMultipleSelectionsKey = EditorContextKeys.HasMultipleSelections.BindTo(ContextKeyService);

        if (document is null)
        {
            var idleScheduler = new IdleScheduler(
                runWhenIdle: callback => ScheduleIdleCallback(TimeSpan.FromMilliseconds(1), callback),
                runAfter: ScheduleIdleCallback);
            Model = new TextModel(string.Empty, LanguageIds.PlaintextLanguageId,
                TextModelCreationOptions.Default, CreateDocumentHistory(),
                associatedResource: new Uri($"inmemory://model/{_editorId}"),
                languageIdCodec: LanguageServices.LanguageService.Codec,
                tokenizationRegistry: LanguageServices.TokenizationRegistry, scheduler: idleScheduler);
            MarkerService = new MarkerService();
            MarkerDecorationsService = new MarkerDecorationsService(MarkerService, LanguageConfigurationService);
            _markerDecorationsRegistration = MarkerDecorationsService.AddModel(Model);
            SubscribeToModel();
        }
        else
        {
            Model = document.Model;
            MarkerService = document.Markers;
            MarkerDecorationsService = document.Decorations;
            _registeredBuiltInLanguages = document.RegisteredLanguages;
            LanguageId = document.LanguageId;
            _textDirty = true;
        }
        _onDidChangeCursorSelection.Add(RaiseCursorEvents);

        DecorationStyles.Changed += () => _surface?.InvalidateLayers(CodeEditorLayers.Background | CodeEditorLayers.Text | CodeEditorLayers.Decorations | CodeEditorLayers.Gutter);
        Gutter.LayoutChanged += () => { if (_attached || Document is null) _surface?.UpdateConfiguration(); };
        Gutter.Invalidated += () => _surface?.InvalidateLayers(CodeEditorLayers.Gutter);
        InitializeDebugGutter();
        InitializeGitGutter();

        _surface = new CodeEditorSurface(this);
        if (document is null) _surface.UpdateConfiguration();
        RegisterEditorCommands(CodeEditorContributions.EditorCommands);
    }

    private void SubscribeToModel()
    {
        Model.DidChangeContent += OnModelContentChanged;
        Model.DidChangeLanguage += OnModelLanguageChanged;
        _modeContext = new CodeEditorModeContext(Model, ContextKeyService, LanguageFeatures);
    }

    // ---- Public Props (100% parity with TKCode.Arc.CodeEditor) ----

    public string Text
    {
        get
        {
            if (_textDirty && !Model.IsDisposed())
            {
                _text = Model.GetValue();
                _textDirty = false;
            }
            return _text;
        }
        set
        {
            if (Document is not null) throw new InvalidOperationException("A document-bound view cannot bind Text.");
            _text = value ?? string.Empty;
            _textDirty = false;
        }
    }
    public string LanguageId { get; set; } = LanguageIds.PlaintextLanguageId;
    public bool IsReadOnly { get; set; }
    public int TabSize { get; set; } = 4;
    public bool InsertSpaces { get; set; } = true;
    public bool WordWrap { get; set; }

    /// <summary>Controls whether line numbers are displayed in the gutter; synchronized with <see cref="LineNumbersMode"/>.</summary>
    public bool ShowLineNumbers
    {
        get => _showLineNumbers;
        set
        {
            if (_showLineNumbers == value) return;
            _showLineNumbers = value;
            if (!value)
            {
                _lineNumbersMode = "off";
            }
            else if (string.Equals(_lineNumbersMode, "off", StringComparison.Ordinal))
            {
                _lineNumbersMode = "on";
            }
            if (_attached)
            {
                _lastPropShowLineNumbers = _showLineNumbers;
                _lastPropLineNumbersMode = _lineNumbersMode;
                _surface.UpdateConfiguration();
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>
    /// Gutter line numbers display mode: <c>"on"</c>, <c>"off"</c>, or <c>"relative"</c> (active line shows its
    /// absolute line number while all other lines show distance from the active line).
    /// </summary>
    public string LineNumbersMode
    {
        get => _lineNumbersMode;
        set
        {
            var normalized = NormalizeLineNumbersMode(value);
            var show = !string.Equals(normalized, "off", StringComparison.Ordinal);
            if (string.Equals(_lineNumbersMode, normalized, StringComparison.Ordinal) && _showLineNumbers == show) return;
            _lineNumbersMode = normalized;
            _showLineNumbers = show;
            if (_attached)
            {
                _lastPropLineNumbersMode = normalized;
                _lastPropShowLineNumbers = show;
                _surface.UpdateConfiguration();
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>
    /// Explicit line height in pixels (<c>0</c> computes line height automatically from <see cref="FontSize"/>;
    /// positive values are clamped to <c>10..120</c>).
    /// </summary>
    public double LineHeightPx
    {
        get => _lineHeightPx;
        set
        {
            var normalized = value > 0 ? Math.Clamp(value, 10, 120) : 0;
            if (Math.Abs(_lineHeightPx - normalized) < 0.001) return;
            _lineHeightPx = normalized;
            if (_attached)
            {
                _lastPropLineHeightPx = normalized;
                _surface.UpdateFont();
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    public bool ShowMinimap { get; set; } = true;

    /// <summary>Minimap character and line scale factor, clamped to <c>1..3</c>.</summary>
    public int MinimapScale
    {
        get => _minimapScale;
        set
        {
            var clamped = Math.Clamp(value, 1, 3);
            if (_minimapScale == clamped) return;
            _minimapScale = clamped;
            if (_attached)
            {
                _lastPropMinimapScale = clamped;
                _surface.ResetMinimap();
                _surface.UpdateConfiguration();
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>Controls when the minimap viewport slider is displayed: <c>"always"</c> or <c>"mouseover"</c>.</summary>
    public string MinimapShowSlider
    {
        get => _minimapShowSlider;
        set
        {
            var normalized = NormalizeMinimapShowSlider(value);
            if (string.Equals(_minimapShowSlider, normalized, StringComparison.Ordinal)) return;
            _minimapShowSlider = normalized;
            if (_attached)
            {
                _lastPropMinimapShowSlider = normalized;
                _surface.InvalidateLayers(CodeEditorLayers.Minimap);
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>Maximum number of columns rendered on the minimap, clamped to <c>40..240</c>.</summary>
    public int MinimapMaxColumn
    {
        get => _minimapMaxColumn;
        set
        {
            var clamped = Math.Clamp(value, 40, 240);
            if (_minimapMaxColumn == clamped) return;
            _minimapMaxColumn = clamped;
            if (_attached)
            {
                _lastPropMinimapMaxColumn = clamped;
                _surface.ResetMinimap();
                _surface.InvalidateLayers(CodeEditorLayers.Minimap);
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>When <see langword="true"/>, renders token-separated character runs in the minimap; otherwise renders solid color blocks.</summary>
    public bool MinimapRenderCharacters
    {
        get => _minimapRenderCharacters;
        set
        {
            if (_minimapRenderCharacters == value) return;
            _minimapRenderCharacters = value;
            if (_attached)
            {
                _lastPropMinimapRenderCharacters = value;
                _surface.ResetMinimap();
                _surface.InvalidateLayers(CodeEditorLayers.Minimap);
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>Controls whether inline CodeLens annotations above declarations are displayed.</summary>
    public bool ShowCodeLens
    {
        get => _showCodeLens;
        set
        {
            if (_showCodeLens == value) return;
            _showCodeLens = value;
            if (_attached)
            {
                _lastPropShowCodeLens = value;
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>
    /// Caret rendering style: <c>"line"</c>, <c>"block"</c>, <c>"underline"</c>,
    /// <c>"line-thin"</c>, <c>"block-outline"</c>, or <c>"underline-thin"</c>.
    /// </summary>
    public string CursorStyle
    {
        get => _cursorStyle;
        set
        {
            var normalized = NormalizeCursorStyle(value);
            if (string.Equals(_cursorStyle, normalized, StringComparison.Ordinal)) return;
            _cursorStyle = normalized;
            if (_attached)
            {
                _lastPropCursorStyle = normalized;
                _surface.InvalidateLayers(CodeEditorLayers.Cursors);
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>
    /// Caret blink mode: <c>"blink"</c>, <c>"smooth"</c>, <c>"phase"</c>, <c>"expand"</c>, or <c>"solid"</c>.
    /// <c>"solid"</c> disables cursor blinking.
    /// </summary>
    public string CursorBlinking
    {
        get => _cursorBlinking;
        set
        {
            var normalized = NormalizeCursorBlinking(value);
            if (string.Equals(_cursorBlinking, normalized, StringComparison.Ordinal)) return;
            _cursorBlinking = normalized;
            if (_attached)
            {
                _lastPropCursorBlinking = normalized;
                _surface.ResetBlinkTimer();
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>
    /// Controls whitespace indicator rendering: <c>"none"</c>, <c>"boundary"</c>, <c>"selection"</c>,
    /// <c>"trailing"</c>, or <c>"all"</c>.
    /// </summary>
    public string RenderWhitespace
    {
        get => _renderWhitespace;
        set
        {
            var normalized = NormalizeRenderWhitespace(value);
            if (string.Equals(_renderWhitespace, normalized, StringComparison.Ordinal)) return;
            _renderWhitespace = normalized;
            if (_attached)
            {
                _lastPropRenderWhitespace = normalized;
                _surface.InvalidateLayers(CodeEditorLayers.Decorations);
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    public bool ShowIndentGuides { get; set; } = true;
    public bool SmoothScrolling { get; set; }

    public bool StickyScroll
    {
        get => _stickyScroll;
        set
        {
            if (_stickyScroll == value) return;
            _stickyScroll = value;
            if (_attached)
            {
                _lastPropStickyScroll = value;
                _surface.UpdateConfiguration();
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    public int StickyScrollMaxLineCount
    {
        get => _stickyScrollMaxLineCount;
        set
        {
            var clamped = Math.Clamp(value, 1, 20);
            if (_stickyScrollMaxLineCount == clamped) return;
            _stickyScrollMaxLineCount = clamped;
            if (_attached)
            {
                _lastPropStickyScrollMaxLineCount = clamped;
                _surface.UpdateConfiguration();
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }
    /// <summary>
    /// Controls smooth caret position animation: <c>"off"</c>, <c>"explicit"</c> (navigation/clicks),
    /// or <c>"on"</c> (all cursor moves).
    /// </summary>
    public string CursorSmoothCaretAnimation
    {
        get => _cursorSmoothCaretAnimation;
        set
        {
            var normalized = NormalizeCursorSmoothCaretAnimation(value);
            if (string.Equals(_cursorSmoothCaretAnimation, normalized, StringComparison.Ordinal)) return;
            _cursorSmoothCaretAnimation = normalized;
            if (_attached)
            {
                _lastPropCursorSmoothCaretAnimation = normalized;
                _surface.OnSmoothCaretOptionChanged();
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>Controls whether rainbow bracket pair colorization is applied to matching brackets.</summary>
    public bool BracketPairColorizationEnabled
    {
        get => _bracketPairColorizationEnabled;
        set
        {
            if (_bracketPairColorizationEnabled == value) return;
            _bracketPairColorizationEnabled = value;
            if (_attached)
            {
                _lastPropBracketPairColorizationEnabled = value;
                _surface.InvalidateLineCache();
                _surface.InvalidateLayers(CodeEditorLayers.Text);
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>Controls whether mouse hover tooltips open automatically on hover.</summary>
    public bool HoverEnabled
    {
        get => _hoverEnabled;
        set
        {
            if (_hoverEnabled == value) return;
            _hoverEnabled = value;
            if (_attached)
            {
                _lastPropHoverEnabled = value;
                _surface.ResetHoverTracking();
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>Delay in milliseconds before opening a mouse hover tooltip, clamped to <c>0..2000</c>.</summary>
    public int HoverDelayMs
    {
        get => _hoverDelayMs;
        set
        {
            var clamped = Math.Clamp(value, 0, 2000);
            if (_hoverDelayMs == clamped) return;
            _hoverDelayMs = clamped;
            if (_attached)
            {
                _lastPropHoverDelayMs = clamped;
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>Controls whether auto-completions trigger while typing identifiers.</summary>
    public bool QuickSuggestions
    {
        get => _quickSuggestions;
        set
        {
            if (_quickSuggestions == value) return;
            _quickSuggestions = value;
            if (_attached)
            {
                _lastPropQuickSuggestions = value;
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>Controls whether completion providers trigger automatically on trigger characters.</summary>
    public bool SuggestOnTriggerCharacters
    {
        get => _suggestOnTriggerCharacters;
        set
        {
            if (_suggestOnTriggerCharacters == value) return;
            _suggestOnTriggerCharacters = value;
            if (_attached)
            {
                _lastPropSuggestOnTriggerCharacters = value;
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>Controls whether pressing Enter accepts the active suggestion: <c>"on"</c>, <c>"smart"</c>, or <c>"off"</c>.</summary>
    public string AcceptSuggestionOnEnter
    {
        get => _acceptSuggestionOnEnter;
        set
        {
            var normalized = NormalizeAcceptSuggestionOnEnter(value);
            if (string.Equals(_acceptSuggestionOnEnter, normalized, StringComparison.Ordinal)) return;
            _acceptSuggestionOnEnter = normalized;
            if (_attached)
            {
                _lastPropAcceptSuggestionOnEnter = normalized;
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>Controls how Find seeds its search query on open: <c>"never"</c>, <c>"always"</c>, or <c>"selection"</c>.</summary>
    public string FindSeedSearchStringFromSelection
    {
        get => _findSeedSearchStringFromSelection;
        set
        {
            var normalized = NormalizeFindSeedSearchStringFromSelection(value);
            if (string.Equals(_findSeedSearchStringFromSelection, normalized, StringComparison.Ordinal)) return;
            _findSeedSearchStringFromSelection = normalized;
            if (_attached)
            {
                _lastPropFindSeedSearchStringFromSelection = normalized;
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>Controls automatic Find-in-Selection scoping on open: <c>"never"</c>, <c>"always"</c>, or <c>"multiline"</c>.</summary>
    public string FindAutoFindInSelection
    {
        get => _findAutoFindInSelection;
        set
        {
            var normalized = NormalizeFindAutoFindInSelection(value);
            if (string.Equals(_findAutoFindInSelection, normalized, StringComparison.Ordinal)) return;
            _findAutoFindInSelection = normalized;
            if (_attached)
            {
                _lastPropFindAutoFindInSelection = normalized;
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    /// <summary>Number of lines exposed per screen-reader accessibility page, clamped to <c>1..10000</c>.</summary>
    public int AccessibilityPageSize
    {
        get => _accessibilityPageSize;
        set
        {
            var clamped = Math.Clamp(value, 1, 10000);
            if (_accessibilityPageSize == clamped) return;
            _accessibilityPageSize = clamped;
            if (_attached)
            {
                _lastPropAccessibilityPageSize = clamped;
                _onDidChangeConfiguration.Fire(null);
            }
        }
    }

    public bool ColorDecorators { get; set; } = true;
    public bool FormatOnType { get; set; }
    public bool FormatOnPaste { get; set; }
    public bool LinkedEditing { get; set; }
    public bool SemanticHighlighting { get; set; } = true;

    /// <summary>
    /// Applies the VS Code Dark Modern editor surface palette (<c>#1F1F1F</c> background/gutter,
    /// transparent gutter divider, <c>#6E7681</c>/<c>#CCCCCC</c> line numbers, <c>#264F78</c> selection,
    /// <c>#404040</c>/<c>#707070</c> indent guides) and activates the dark token theme.
    /// </summary>
    public bool UseVsCodeDarkModernPalette
    {
        get => _useVsCodeDarkModernPalette;
        set
        {
            if (_useVsCodeDarkModernPalette == value) return;
            _useVsCodeDarkModernPalette = value;
            if (_attached)
            {
                ApplyEffectiveTheme(ArcThemeManager.PeekTokens());
            }
        }
    }

    /// <summary>
    /// When <see langword="true"/>, omits the outer rounded panel border and surface frame classes from the
    /// root container so the editor sits flush inside IDE tab wells and split panes.
    /// </summary>
    public bool Borderless { get; set; }

    public double FontSize { get; set; } = 13.5;
    public IReadOnlyList<string>? FontFamily { get; set; }
    public string? Class { get; set; }
    public string? InlineStyle { get; set; }

    public Action<CodeEditor>? OnReady { get; set; }
    public Action<string>? OnTextChanged { get; set; }
    public Action<CodeEditorCursorPositionChangedEventArgs>? OnCursorPositionChanged { get; set; }
    public Action<CodeEditorCursorSelectionChangedEventArgs>? OnCursorSelectionChanged { get; set; }
    public Action? OnUndoRedoStateChanged { get; set; }

    /// <summary>
    /// Optional host handler for multi-file workspace edits produced by code actions or symbol rename.
    /// When set, replaces the editor's local single-document fallback applier.
    /// </summary>
    public Func<CodeEditorWorkspaceEdit, string, CancellationToken, Task<bool>>? ExternalWorkspaceEditHandler { get; set; }

    /// <summary>
    /// Optional host handler for commands attached to code actions.
    /// When set, replaces the editor's local command dispatch for code action commands.
    /// </summary>
    public Func<CodeEditorCommand, CancellationToken, Task<bool>>? ExternalCommandHandler { get; set; }

    /// <summary>
    /// Optional host navigation handler invoked when Go to Definition / Declaration / Type Definition / Implementation
    /// or Peek jumps to a target location (enabling cross-file navigation, metadata decompilation, and Back/Forward history).
    /// Return <see langword="true"/> when handled; return <see langword="false"/> to fall back to local same-file navigation.
    /// </summary>
    public Func<CodeEditorLocationLink, Task<bool>>? OnNavigateLocation { get; set; }

    /// <summary>
    /// Optional host callback notified when Find References gathers symbol locations so the host workbench can
    /// populate its References panel alongside the inline Peek widget.
    /// </summary>
    public Func<string, IReadOnlyList<CodeEditorLocationLink>, Task<bool>>? OnShowReferences { get; set; }

    /// <summary>
    /// Optional host peek handler invoked when Peek Definition, Find References, or multi-target Go to Definition /
    /// Declaration / Type Definition / Implementation needs to present candidate locations.
    /// Return <see langword="true"/> when handled by the host (suppressing the built-in Peek overlay);
    /// return <see langword="false"/> to fall back to the built-in Peek overlay.
    /// </summary>
    public Func<string, TextPosition, IReadOnlyList<CodeEditorLocationLink>, Task<bool>>? OnPeekLocations { get; set; }

    /// <summary>True while the code action quick-fix menu is currently open in this view.</summary>
    public bool IsCodeActionOpen => GetContribution<CodeActionController>(CodeActionController.Id)?.IsOpen == true;

    /// <summary>True while the inline symbol rename input is currently open in this view.</summary>
    public bool IsRenameOpen => GetContribution<RenameController>(RenameController.Id)?.IsOpen == true;

    /// <summary>Triggers the code action menu (equivalent to Ctrl+. / Quick Fix).</summary>
    public Task TriggerCodeActionAsync()
    {
        if (!_attached || IsEffectiveReadOnly) return Task.CompletedTask;
        OnBeforeInteractionEvent();
        return GetContribution<CodeActionController>(CodeActionController.Id)?.ShowAsync(CodeActionTriggerType.Invoke)
            ?? Task.CompletedTask;
    }

    /// <summary>Closes the code action menu if currently open.</summary>
    public void HideCodeAction() => GetContribution<CodeActionController>(CodeActionController.Id)?.Hide();

    /// <summary>Applies the open code action at <paramref name="index"/>.</summary>
    public Task<bool> ApplyCodeActionAsync(int index) =>
        GetContribution<CodeActionController>(CodeActionController.Id)?.ApplyIndexAsync(index)
        ?? Task.FromResult(false);

    /// <summary>Triggers inline symbol rename at the primary cursor (equivalent to F2).</summary>
    public Task TriggerRenameAsync()
    {
        if (!_attached || IsEffectiveReadOnly) return Task.CompletedTask;
        OnBeforeInteractionEvent();
        return GetContribution<RenameController>(RenameController.Id)?.StartAsync()
            ?? Task.CompletedTask;
    }

    /// <summary>Commits the active inline symbol rename with <paramref name="newName"/> (or the current input text).</summary>
    public Task<bool> CommitRenameAsync(string? newName = null) =>
        GetContribution<RenameController>(RenameController.Id)?.CommitAsync(newName)
        ?? Task.FromResult(false);

    /// <summary>Cancels the active inline symbol rename if open.</summary>
    public void CancelRename() => GetContribution<RenameController>(RenameController.Id)?.Cancel();

    public event EventHandler? TextChanged;
    public event EventHandler<CodeEditorCursorPositionChangedEventArgs>? CursorPositionChanged;
    public event EventHandler<CodeEditorCursorSelectionChangedEventArgs>? CursorSelectionChanged;
    public event EventHandler? UndoRedoStateChanged;

    public bool CanUndo => _canUndo;
    public bool CanRedo => _canRedo;

    internal IReadOnlyList<string> EffectiveFontFamilies => FontFamily is { Count: > 0 } f ? f : s_defaultMonoFonts;
    internal TextModel Model { get; }
    internal EditorViewModel? ViewModel { get; private set; }
    internal ViewModelConfiguration? Configuration { get; private set; }
    internal CodeEditorSurface Surface => _surface;
    internal LanguageServices LanguageServices { get; }
    internal LanguageConfigurationService LanguageConfigurationService => LanguageServices.LanguageConfigurationService;
    internal LanguageIdCodec LanguageIdCodec => LanguageServices.LanguageService.Codec;
    internal TokenizationRegistry<ITokenizationSupport> TokenizationRegistry => LanguageServices.TokenizationRegistry;
    internal CommandsRegistry CommandsRegistry { get; }
    internal KeybindingsRegistry KeybindingsRegistry { get; }
    internal ContextKeyService ContextKeyService { get; }
    internal LanguageFeatures LanguageFeatures => LanguageServices.LanguageFeatures;
    internal MarkerService MarkerService { get; }
    internal MarkerDecorationsService MarkerDecorationsService { get; }
    internal CodeEditorDecorationStyles DecorationStyles { get; } = new();
    internal CodeEditorGutter Gutter { get; } = new();
    internal CommandService CommandService => _commandService ??= new CommandService(CommandsRegistry, this);
    internal bool IsTextFocused => _textFocused;
    internal bool IsEffectiveReadOnly => IsReadOnly || Document?.IsReadOnly == true;
    internal bool IsPointerDragging => _surface.IsPointerDragging;

    // ---- Internal Events for Contributions ----

    internal event Action<string>? WillType { add => _onWillType.Add(value!); remove => _onWillType.Remove(value); }
    internal event Action<string>? DidType { add => _onDidType.Add(value!); remove => _onDidType.Remove(value); }
    internal event Action<TextRange>? DidPaste { add => _onDidPaste.Add(value!); remove => _onDidPaste.Remove(value); }
    internal event Action<CursorStateChangedEvent>? DidChangeCursorSelection { add => _onDidChangeCursorSelection.Add(value!); remove => _onDidChangeCursorSelection.Remove(value); }
    internal event Action<ScrollChangedEvent>? DidScrollChange { add => _onDidScrollChange.Add(value!); remove => _onDidScrollChange.Remove(value); }
    internal event Action<ModelContentChangedEvent>? DidChangeModelContent { add => _onDidChangeModelContent.Add(value!); remove => _onDidChangeModelContent.Remove(value); }
    internal event Action<ModelDecorationsChangedEvent>? DidChangeModelDecorations { add => _onDidChangeModelDecorations.Add(value!); remove => _onDidChangeModelDecorations.Remove(value); }
    internal event Action<ModelLanguageChangedEvent>? DidChangeModelLanguage { add => _onDidChangeModelLanguage.Add(value!); remove => _onDidChangeModelLanguage.Remove(value); }
    internal event Action<ModelOptionsChangedEvent>? DidChangeModelOptions { add => _onDidChangeModelOptions.Add(value!); remove => _onDidChangeModelOptions.Remove(value); }
    internal event Action<ModelTokensChangedEvent>? DidChangeModelTokens { add => _onDidChangeModelTokens.Add(value!); remove => _onDidChangeModelTokens.Remove(value); }
    internal event Action<ContentSizeChangedEvent>? DidContentSizeChange { add => _onDidContentSizeChange.Add(value!); remove => _onDidContentSizeChange.Remove(value); }
    internal event Action<bool>? DidChangeTextFocus { add => _onDidChangeTextFocus.Add(value!); remove => _onDidChangeTextFocus.Remove(value); }
    internal event Action<EditorViewModel>? DidChangeViewModel { add => _onDidChangeViewModel.Add(value!); remove => _onDidChangeViewModel.Remove(value); }
    internal event Action<Size>? DidLayoutChange { add => _onDidLayoutChange.Add(value!); remove => _onDidLayoutChange.Remove(value); }
    internal event Action<object?>? DidChangeViewZones { add => _onDidChangeViewZones.Add(value!); remove => _onDidChangeViewZones.Remove(value); }
    internal event Action<object?>? DidChangeHiddenAreas { add => _onDidChangeHiddenAreas.Add(value!); remove => _onDidChangeHiddenAreas.Remove(value); }
    internal event Action<CodeEditorMouseEvent>? MouseDown { add => _onMouseDown.Add(value!); remove => _onMouseDown.Remove(value); }
    internal event Action<CodeEditorMouseEvent>? MouseUp { add => _onMouseUp.Add(value!); remove => _onMouseUp.Remove(value); }
    internal event Action<CodeEditorMouseEvent>? MouseMove { add => _onMouseMove.Add(value!); remove => _onMouseMove.Remove(value); }
    internal event Action<PointerEvent>? MouseLeave { add => _onMouseLeave.Add(value!); remove => _onMouseLeave.Remove(value); }
    internal event Action<KeyEvent>? EditorKeyDown { add => _onKeyDown.Add(value!); remove => _onKeyDown.Remove(value); }
    internal event Action<KeyEvent>? EditorKeyUp { add => _onKeyUp.Add(value!); remove => _onKeyUp.Remove(value); }
    internal event Action<object?>? PointerDragEnded { add => _onPointerDragEnded.Add(value!); remove => _onPointerDragEnded.Remove(value); }
    internal event Action<object?>? DidChangeConfiguration { add => _onDidChangeConfiguration.Add(value!); remove => _onDidChangeConfiguration.Remove(value); }
    internal event Action<object?>? DidChangeTheme { add => _onDidChangeTheme.Add(value!); remove => _onDidChangeTheme.Remove(value); }

    internal IReadOnlyList<MinimapLineSegment> GetMinimapLineSegmentsForTesting(int viewLine) =>
        _surface.GetMinimapLineSegmentsForTesting(viewLine);

    internal CodeEditorMemoryStats GetMemoryStatsForTesting() =>
        _surface.GetMemoryStatsForTesting();

    /// <summary>
    /// Releases transient render caches (shaped lines, minimap segments, line-number glyphs), hides transient
    /// overlays (hover, suggest, peek, parameter hints, code actions, inline rename, color picker), and stops
    /// idle blink/animation timers without mutating the underlying <see cref="TextModel"/>, selections, or scroll
    /// view state. Intended for background / inactive editor tabs so they repaint seamlessly when reactivated.
    /// </summary>
    public void TrimMemoryCaches()
    {
        TryGetExistingContribution<ContentHoverController>(ContentHoverController.Id)?.Hide();
        TryGetExistingContribution<SuggestController>(SuggestController.Id)?.Hide();
        TryGetExistingContribution<NavigationAndPeekController>(NavigationAndPeekController.Id)?.ClosePeek();
        TryGetExistingContribution<ParameterHintsController>(ParameterHintsController.Id)?.Hide();
        TryGetExistingContribution<CodeActionController>(CodeActionController.Id)?.Hide();
        TryGetExistingContribution<RenameController>(RenameController.Id)?.Cancel();
        TryGetExistingContribution<ColorPickerController>(ColorPickerController.Id)?.ClosePicker();
        _surface.TrimMemoryCaches();
    }

    internal void RaiseMouseDown(CodeEditorMouseEvent e) => _onMouseDown.Fire(e);
    internal void RaiseMouseUp(CodeEditorMouseEvent e) => _onMouseUp.Fire(e);
    internal void RaiseMouseMove(CodeEditorMouseEvent e) => _onMouseMove.Fire(e);
    internal void RaiseMouseLeave(PointerEvent e) => _onMouseLeave.Fire(e);
    internal void RaiseKeyDown(KeyEvent e) => _onKeyDown.Fire(e);
    internal void RaiseKeyUp(KeyEvent e) => _onKeyUp.Fire(e);
    internal void RaiseLayoutChange(Size size) => _onDidLayoutChange.Fire(size);
    internal void RaisePointerDragEnded() => _onPointerDragEnded.Fire(null);

    internal void SetHoverPointerCursor(bool pointer)
    {
        if (_hoverPointerCursor == pointer) return;
        _hoverPointerCursor = pointer;
        if (_attached) _cursorVersion.Value = _cursorVersion.Peek() + 1;
    }

    internal void SetSurfaceHoverCursor(CodeEditorSurfaceCursor cursor)
    {
        if (_surfaceHoverCursor == cursor) return;
        _surfaceHoverCursor = cursor;
        if (_attached) _cursorVersion.Value = _cursorVersion.Peek() + 1;
    }

    internal TextRange? GetActiveFindMatchRange() =>
        TryGetExistingContribution<FindController>(FindController.Id)?.CurrentMatchRange;

    internal void SetTextFocused(bool focused)
    {
        if (_textFocused == focused) return;
        _textFocused = focused;
        _editorTextFocusKey.Set(focused);
        _textInputFocusKey.Set(focused);
        _editorFocusKey.Set(focused);
        ViewModel?.SetHasFocus(focused);
        _onDidChangeTextFocus.Fire(focused);
    }

    // ---- Overlay Widget Hosting (Find, Suggest, Hover, ParameterHints, Rename, CodeAction, Peek, StickyScroll, ColorPicker, MarkerNav) ----

    internal void SetOverlay(string id, Func<Node?>? renderer)
    {
        if (renderer is null) _overlaySlots.Remove(id);
        else _overlaySlots[id] = renderer;
        InvalidateOverlays();
    }

    internal void InvalidateOverlays()
    {
        if (_attached) _overlayVersion.Value = _overlayVersion.Peek() + 1;
    }

    // ---- Public Monaco Editor API ----

    public string GetText() => Model.GetValue();

    public void SetText(string value)
    {
        value ??= string.Empty;
        _syncingText = true;
        try
        {
            _text = value;
            _textDirty = false;
            _lastPropText = value;
            Model.SetValue(value);
        }
        finally
        {
            _syncingText = false;
        }
        UpdateUndoRedoState();
        _surface.ResetMinimap();
        _surface.UpdateConfiguration();
    }

    public void FocusEditor() => _viewportRef.Current?.Focus();

    public TextPosition? GetPosition() => ViewModel?.GetPosition();
    public TextSelection? GetSelection() => ViewModel?.GetSelection();
    public IReadOnlyList<TextSelection> GetSelections() => ViewModel?.GetSelections() ?? [];

    public void SetPosition(TextPosition position, string source = "api") =>
        SetSelections([new TextSelection(position.LineNumber, position.Column, position.LineNumber, position.Column)], source);

    public void SetSelection(TextSelection selection, string source = "api") => SetSelections([selection], source);

    public void SetSelections(IReadOnlyList<TextSelection> selections, string source = "api") =>
        SetSelections(selections, source, CursorChangeReason.NotSet);

    internal void SetSelections(IReadOnlyList<TextSelection> selections, string source, CursorChangeReason reason) =>
        ViewModel?.SetSelections(source, selections, reason);

    public void RevealLine(int lineNumber) => RevealLine(lineNumber, VerticalRevealType.Simple, ScrollType.Smooth);
    public void RevealLineInCenter(int lineNumber) => RevealLine(lineNumber, VerticalRevealType.Center, ScrollType.Smooth);
    public void RevealLineInCenterIfOutsideViewport(int lineNumber) => RevealLine(lineNumber, VerticalRevealType.CenterIfOutsideViewport, ScrollType.Smooth);
    public void RevealPosition(TextPosition position) => RevealRange(new TextRange(position), VerticalRevealType.Simple, ScrollType.Smooth);
    public void RevealPositionInCenter(TextPosition position) => RevealRange(new TextRange(position), VerticalRevealType.Center, ScrollType.Smooth);
    public void RevealPositionInCenterIfOutsideViewport(TextPosition position) => RevealRange(new TextRange(position), VerticalRevealType.CenterIfOutsideViewport, ScrollType.Smooth);
    public void RevealRange(TextRange range) => RevealRange(range, VerticalRevealType.Simple, ScrollType.Smooth, revealHorizontal: true);
    public void RevealRangeInCenter(TextRange range) => RevealRange(range, VerticalRevealType.Center, ScrollType.Smooth, revealHorizontal: true);
    public void RevealRangeInCenterIfOutsideViewport(TextRange range) => RevealRange(range, VerticalRevealType.CenterIfOutsideViewport, ScrollType.Smooth, revealHorizontal: true);
    public void RevealRangeAtTop(TextRange range) => RevealRange(range, VerticalRevealType.Top, ScrollType.Smooth, revealHorizontal: true);

    internal void RevealRange(TextRange range, VerticalRevealType verticalType, ScrollType scrollType = ScrollType.Smooth, bool revealHorizontal = true)
    {
        if (ViewModel is not { } vm) return;
        var viewRange = vm.CoordinatesConverter.ConvertModelRangeToViewRange(Model.ValidateRange(range));
        vm.RevealRange("api", revealHorizontal, viewRange, verticalType, scrollType);
    }

    internal void RevealLine(int lineNumber, VerticalRevealType verticalType, ScrollType scrollType = ScrollType.Smooth) =>
        RevealRange(new TextRange(lineNumber, 1, lineNumber, 1), verticalType, scrollType, revealHorizontal: false);

    public bool Undo()
    {
        if (IsEffectiveReadOnly || !Model.CanUndo()) return false;
        Model.Undo();
        UpdateUndoRedoState();
        return true;
    }

    public bool Redo()
    {
        if (IsEffectiveReadOnly || !Model.CanRedo()) return false;
        Model.Redo();
        UpdateUndoRedoState();
        return true;
    }

    public bool PushUndoStop()
    {
        if (IsEffectiveReadOnly) return false;
        Model.PushStackElement();
        return true;
    }

    internal bool ExecuteEdits(string? source, IReadOnlyList<SingleEditOperation> edits, IReadOnlyList<TextSelection>? endCursorState = null) =>
        ExecuteEdits(source, edits, endCursorState is null ? static _ => null : _ => endCursorState);

    internal bool ExecuteEdits(string? source, IReadOnlyList<SingleEditOperation> edits, CursorStateComputer cursorStateComputer)
    {
        if (ViewModel is not { } vm || IsEffectiveReadOnly) return false;
        vm.ExecuteEdits(source, edits, cursorStateComputer, EditSources.Unknown(source));
        return true;
    }

    internal (double Top, double Left, double Height)? GetScrolledVisiblePosition(TextPosition position)
    {
        if (ViewModel is not { } vm) return null;
        var vpPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(Model.ValidatePosition(position));
        var vp = vm.ViewLayout.GetLinesViewportData();
        if (vpPos.LineNumber < vp.StartLineNumber || vpPos.LineNumber > vp.EndLineNumber) return null;
        return (_surface.GetY(vpPos.LineNumber), _surface.GetX(vpPos.LineNumber, vpPos.Column), vm.ViewLayout.GetLineHeightForLineNumber(vpPos.LineNumber));
    }

    public bool ShowFind() => GetContribution<FindController>(FindController.Id)?.Open(replace: false) ?? false;
    public bool ShowFindReplace() => !IsEffectiveReadOnly && (GetContribution<FindController>(FindController.Id)?.Open(replace: true) ?? false);
    public void CloseFind() => GetContribution<FindController>(FindController.Id)?.Close();

    /// <summary>
    /// Inserts and activates a TextMate/VS Code snippet (<c>$1</c>, <c>${1:placeholder}</c>, <c>$2</c>, <c>$0</c>, <c>${1|a,b|}</c>),
    /// selecting the first tab-stop so Tab advances through placeholders and finishes at <c>$0</c>.
    /// </summary>
    public bool InsertSnippet(string snippetBody)
    {
        if (!_attached || IsEffectiveReadOnly || string.IsNullOrEmpty(snippetBody)) return false;
        OnBeforeInteractionEvent();
        return GetContribution<CodeEditorSnippetController>(CodeEditorSnippetController.Id)?.Insert(snippetBody) ?? false;
    }

    public Task<object?> ExecuteCommand(string commandId, object? args = null) => CommandService.ExecuteCommand(commandId, args);

    internal IContextKey<T> CreateContextKey<T>(RawContextKey<T> key) => key.BindTo(ContextKeyService);

    internal T? GetContribution<T>(string id) where T : class, ICodeEditorContribution
    {
        InstantiateById(id);
        return TryGetExistingContribution<T>(id);
    }

    private T? TryGetExistingContribution<T>(string id) where T : class, ICodeEditorContribution
    {
        for (var i = 0; i < _contributionInstances.Count; i++)
        {
            if (_contributionInstances[i].Id == id) return _contributionInstances[i].Instance as T;
        }
        return null;
    }

    internal CodeEditorAction? GetAction(string id) => _actions.GetValueOrDefault(id);

    internal void Trigger(string? source, string handlerId, object? payload)
    {
        var vm = ViewModel;
        switch (handlerId)
        {
            case EditorHandler.CompositionStart:
                GetContribution<SuggestController>(SuggestController.Id)?.Hide();
                vm?.StartComposition();
                return;
            case EditorHandler.CompositionEnd: vm?.EndComposition(source); return;
            case EditorHandler.Type:
                if (vm is not null && payload is TypePayload { Text.Length: > 0 } t) TypeText(source, t.Text);
                return;
            case EditorHandler.ReplacePreviousChar:
                if (payload is ReplacePreviousCharPayload rep) vm?.CompositionType(rep.Text, rep.ReplaceCharCnt, 0, 0, source);
                return;
            case EditorHandler.CompositionType:
                if (payload is CompositionTypePayload comp) vm?.CompositionType(comp.Text, comp.ReplacePrevCharCnt, comp.ReplaceNextCharCnt, comp.PositionDelta, source);
                return;
            case EditorHandler.Paste:
                if (vm is not null && payload is PastePayload paste) PasteText(source, paste.Text, paste.PasteOnNewLine, paste.MulticursorText, paste.IsBlock);
                return;
            case EditorHandler.Cut:
                vm?.Cut(source);
                return;
        }

        if (GetAction(handlerId) is { } action) { _ = action.Run(payload); return; }
        if (_editorCommands.TryGetValue(handlerId, out var cmd)) { _ = RunEditorCommand(cmd, payload); return; }
        _ = ExecuteCommand(handlerId, payload);
    }

    internal void TypeText(string? source, string text)
    {
        if (ViewModel is not { } vm || text.Length == 0 || IsEffectiveReadOnly) return;
        var kb = source == "keyboard";
        if (kb)
        {
            OnBeforeInteractionEvent();
            _onWillType.Fire(text);
        }
        vm.Type(text, source);
        if (kb) _onDidType.Fire(text);
    }

    internal void PasteText(string? source, string text, bool pasteOnNewLine, IReadOnlyList<string>? multicursorText, bool isBlock = false)
    {
        if (ViewModel is not { } vm || IsEffectiveReadOnly) return;
        var start = vm.GetSelection().Range.Start;
        vm.Paste(text, pasteOnNewLine, multicursorText, source, isBlock);
        var end = vm.GetSelection().Range.Start;
        if (source == "keyboard") _onDidPaste.Fire(new TextRange(start.LineNumber, start.Column, end.LineNumber, end.Column));
    }

    // ---- ViewModel Lifecycle ----

    internal void ApplyViewModelOptions(ViewModelOptions options)
    {
        if (Configuration is null)
        {
            Configuration = new ViewModelConfiguration(options);
            _attachedView = Model.OnBeforeAttached();
            ViewModel = new EditorViewModel(
                _editorId,
                Configuration,
                Model,
                s_sharedLineBreaksFactory,
                s_sharedLineBreaksFactory,
                ScheduleAnimationFrame,
                LanguageConfigurationService,
                attachedView: _attachedView);
            ViewModel.OutgoingEvent += OnOutgoingViewModelEvent;
            _revealHandler = new RevealHandler(this);
            ViewModel.AddViewEventHandler(_revealHandler);
            ViewModel.SetHasFocus(_textFocused);
            _onDidChangeViewModel.Fire(ViewModel);
        }
        else
        {
            Configuration.UpdateOptions(options);
        }
    }

    private IDisposable ScheduleAnimationFrame(Action callback)
    {
        // 宿主窗口模式对齐 UIHost 帧周期（随显示器刷新率 60Hz / 120Hz ProMotion 同步），消除硬编码 16ms 定时器的异步拍频抖动。
        if (Root?.Host is { } host)
        {
            var cancelled = false;
            Action<UIHost>? onFrame = null;
            onFrame = h =>
            {
                h.FrameCompleted -= onFrame;
                if (!cancelled && !Model.IsDisposed()) callback();
            };
            host.FrameCompleted += onFrame;
            host.RequestFrame();
            return RegistrationDisposable.ToDisposable(() =>
            {
                if (cancelled) return;
                cancelled = true;
                host.FrameCompleted -= onFrame;
            });
        }
        if (Root?.Clock is { } clock)
        {
            return clock.Schedule(TimeSpan.FromMilliseconds(8), callback);
        }
        var dispatcher = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (dispatcher is not null) dispatcher.Post(callback);
        else callback();
        return RegistrationDisposable.ToDisposable(static () => { });
    }

    private IDisposable ScheduleIdleCallback(TimeSpan delay, Action callback)
    {
        var cancelled = false;
        if (_attached && Root?.Clock is { } clock)
        {
            var ms = Math.Max(1.0, delay.TotalMilliseconds);
            var handle = clock.Schedule(TimeSpan.FromMilliseconds(ms), () =>
            {
                if (!cancelled && !Model.IsDisposed()) callback();
            });
            return RegistrationDisposable.ToDisposable(() =>
            {
                cancelled = true;
                handle.Dispose();
            });
        }

        var dispatcher = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (dispatcher is not null)
        {
            dispatcher.Post(() =>
            {
                if (!cancelled && !Model.IsDisposed()) callback();
            });
            return RegistrationDisposable.ToDisposable(() => cancelled = true);
        }

        return RegistrationDisposable.ToDisposable(static () => { });
    }

    private void OnOutgoingViewModelEvent(OutgoingViewModelEvent e)
    {
        switch (e)
        {
            case CursorStateChangedEvent cursor:
                UpdateSelectionContextKeys(cursor.Selections);
                _surface.OnCursorStateChanged(cursor);
                _onDidChangeCursorSelection.Fire(cursor);
                if (!_surface.IsPointerDragging) _surface.NotifyImeStateChanged();
                var primaryLine = cursor.Selections.Count > 0 ? cursor.Selections[0].PositionLineNumber : -1;
                var cursorLayers = CodeEditorLayers.Selection | CodeEditorLayers.Cursors;
                if (primaryLine != _lastPrimaryLine)
                {
                    _lastPrimaryLine = primaryLine;
                    cursorLayers |= CodeEditorLayers.Background | CodeEditorLayers.Gutter | CodeEditorLayers.OverviewRuler;
                }
                _surface.InvalidateLayers(cursorLayers);
                break;
            case ScrollChangedEvent scroll:
                if (scroll.ScrollTopChanged || scroll.ScrollLeftChanged) _surface.OnScrollChanged();
                _onDidScrollChange.Fire(scroll);
                if (scroll.ScrollTopChanged)
                {
                    _surface.UpdateMaxLineWidth(reset: false);
                    _surface.ScheduleVisibleLinesStabilized();
                    _surface.InvalidateLayers(CodeEditorLayers.All & ~CodeEditorLayers.OverviewRuler);
                }
                else if (scroll.ScrollLeftChanged)
                {
                    _surface.InvalidateLayers(
                        CodeEditorLayers.Background | CodeEditorLayers.Selection | CodeEditorLayers.Text |
                        CodeEditorLayers.Decorations | CodeEditorLayers.Cursors | CodeEditorLayers.ScrollBars);
                }
                else
                {
                    _surface.InvalidateLayers(CodeEditorLayers.ScrollBars);
                }
                break;
            case ContentSizeChangedEvent size:
                _onDidContentSizeChange.Fire(size);
                _surface.InvalidateLayers(size.ContentHeightChanged
                    ? CodeEditorLayers.Minimap | CodeEditorLayers.ScrollBars
                    : CodeEditorLayers.ScrollBars);
                break;
            case OutgoingModelContentChangedEvent content:
                _onDidChangeModelContent.Fire(content.Event);
                if (content.Event.IsFlush)
                {
                    _surface.InvalidateLineCache();
                    if (!_surface.SyncGutterWidthIfNeeded())
                    {
                        _surface.UpdateMaxLineWidth(reset: true);
                    }
                    ViewModel?.VisibleLinesStabilized();
                }
                else
                {
                    _surface.InvalidateLineCacheForContentChange(content.Event);
                    if (!_surface.SyncGutterWidthIfNeeded())
                    {
                        _surface.UpdateMaxLineWidth(reset: false);
                    }
                }
                var repaintMinimap = _surface.UpdateMinimapForEdit(content.Event);
                _surface.InvalidateLayers(repaintMinimap ? CodeEditorLayers.All : CodeEditorLayers.All & ~CodeEditorLayers.Minimap);
                break;
            case OutgoingModelDecorationsChangedEvent dec:
                _onDidChangeModelDecorations.Fire(dec.Event);
                var decoLayers = CodeEditorLayers.Background | CodeEditorLayers.Decorations;
                if (dec.Event.AffectsInlineText)
                {
                    _surface.InvalidateLineCache();
                    _surface.UpdateMaxLineWidth(reset: false);
                    decoLayers |= CodeEditorLayers.Text | CodeEditorLayers.Selection | CodeEditorLayers.Cursors | CodeEditorLayers.ScrollBars;
                }
                if (dec.Event.AffectsGlyphMargin || dec.Event.AffectsLineNumber) decoLayers |= CodeEditorLayers.Gutter;
                if (dec.Event.AffectsOverviewRuler) decoLayers |= CodeEditorLayers.OverviewRuler;
                if (dec.Event.AffectsInlineText && _surface.MinimapUsesProjection)
                {
                    _surface.ResetMinimap();
                    decoLayers |= CodeEditorLayers.Minimap;
                }
                _surface.InvalidateLayers(decoLayers);
                break;
            case OutgoingModelOptionsChangedEvent opts:
                _onDidChangeModelOptions.Fire(opts.Event);
                _surface.InvalidateLineCache();
                _surface.ResetMinimap();
                _surface.InvalidateLayers(CodeEditorLayers.Text | CodeEditorLayers.Background | CodeEditorLayers.Selection | CodeEditorLayers.Cursors | CodeEditorLayers.Minimap);
                break;
            case OutgoingModelTokensChangedEvent tokens:
                _onDidChangeModelTokens.Fire(tokens.Event);
                _surface.InvalidateLineCacheForTokenRanges(tokens.Event.Ranges);
                _surface.InvalidateMinimapForTokenRanges(tokens.Event.Ranges);
                _surface.InvalidateLayers(CodeEditorLayers.Text | CodeEditorLayers.Minimap);
                break;
            case OutgoingViewZonesChangedEvent:
                _onDidChangeViewZones.Fire(null);
                _surface.InvalidateLayers(CodeEditorLayers.All);
                break;
            case HiddenAreasChangedEvent:
                _onDidChangeHiddenAreas.Fire(null);
                _surface.InvalidateLineCache();
                _surface.ResetMinimap();
                _surface.UpdateMaxLineWidth(reset: true);
                _surface.InvalidateLayers(CodeEditorLayers.All);
                break;
        }
    }

    private void UpdateSelectionContextKeys(IReadOnlyList<TextSelection> selections)
    {
        _editorHasSelectionKey.Set(selections.Any(static s => !s.IsEmpty));
        _editorHasMultipleSelectionsKey.Set(selections.Count > 1);
    }

    private void OnModelContentChanged(ModelContentChangedEvent _)
    {
        if (!_syncingText)
        {
            if (OnTextChanged is not null || TextChanged is not null)
            {
                var value = Model.GetValue();
                _syncingText = true;
                try
                {
                    _text = value;
                    _textDirty = false;
                    _lastPropText = value;
                }
                finally
                {
                    _syncingText = false;
                }
                OnTextChanged?.Invoke(value);
                TextChanged?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                // Avoid O(N) piece-tree flattening on every keystroke when no listener observes Text
                _textDirty = true;
            }
        }
        UpdateUndoRedoState();
    }

    private void OnModelLanguageChanged(ModelLanguageChangedEvent e)
    {
        _lastPropLang = e.NewLanguage;
        _onDidChangeModelLanguage.Fire(e);
        _surface.InvalidateLineCache();
        _surface.ResetMinimap();
        ViewModel?.VisibleLinesStabilized();
        _surface.InvalidateLayers(CodeEditorLayers.Text | CodeEditorLayers.Minimap);
    }

    private void UpdateUndoRedoState()
    {
        var canUndo = Model.CanUndo();
        var canRedo = Model.CanRedo();
        if (canUndo == _canUndo && canRedo == _canRedo) return;
        _canUndo = canUndo;
        _canRedo = canRedo;
        OnUndoRedoStateChanged?.Invoke();
        UndoRedoStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RaiseCursorEvents(CursorStateChangedEvent e)
    {
        if (e.Selections.Count == 0) return;
        var hasPos = OnCursorPositionChanged is not null || CursorPositionChanged is not null;
        var hasSel = OnCursorSelectionChanged is not null || CursorSelectionChanged is not null;
        if (!hasPos && !hasSel) return;

        var reason = CodeEditorCursorPositionChangedEventArgs.Convert(e.Reason);
        if (hasPos)
        {
            IReadOnlyList<TextPosition> secondaryPositions = e.Selections.Count <= 1
                ? Array.Empty<TextPosition>()
                : e.Selections.Skip(1).Select(static s => s.Position).ToList();
            var posArgs = new CodeEditorCursorPositionChangedEventArgs(e.Selections[0].Position, secondaryPositions, e.Source, reason);
            OnCursorPositionChanged?.Invoke(posArgs);
            CursorPositionChanged?.Invoke(this, posArgs);
        }
        if (hasSel)
        {
            IReadOnlyList<TextSelection> secondarySelections = e.Selections.Count <= 1
                ? Array.Empty<TextSelection>()
                : e.Selections.Skip(1).ToList();
            var selArgs = new CodeEditorCursorSelectionChangedEventArgs(e.Selections[0], secondarySelections, e.OldSelections, e.Source, reason);
            OnCursorSelectionChanged?.Invoke(selArgs);
            CursorSelectionChanged?.Invoke(this, selArgs);
        }
    }

    private void UpdateTokenTheme(bool isDark)
    {
        var target = isDark ? StandaloneTheme.VsDarkThemeName : StandaloneTheme.VsLightThemeName;
        if (string.Equals(LanguageServices.ThemeService.GetColorTheme().ThemeName, target, StringComparison.Ordinal))
        {
            return;
        }

        LanguageServices.ThemeService.SetTheme(target);
        if (Model is not null && !Model.IsDisposed())
        {
            Model.Tokenization.ResetTokenization();
        }
    }

    private void ApplyEffectiveTheme(ArcDesignTokens tokens)
    {
        var useDarkModern = _useVsCodeDarkModernPalette;
        if (ReferenceEquals(tokens, _lastTokens) && useDarkModern == _lastUseVsCodeDarkModernPalette)
        {
            return;
        }

        var effectiveDark = useDarkModern || tokens.IsDark;
        var prevEffectiveDark = _lastTokens is not null && (_lastUseVsCodeDarkModernPalette || _lastTokens.IsDark);
        var appearanceChanged = _lastTokens is null || prevEffectiveDark != effectiveDark;
        _lastTokens = tokens;
        _lastUseVsCodeDarkModernPalette = useDarkModern;
        if (appearanceChanged) UpdateTokenTheme(effectiveDark);
        _surface.UpdateTheme(tokens, useDarkModern);
        _onDidChangeTheme.Fire(null);
    }

    private void AttachSemanticTokensHost()
    {
        if (Model.IsDisposed()) return;
        if (_semanticTokensHost is not null)
        {
            _semanticTokensHost.SyncSetting();
            return;
        }

        lock (s_semanticTokensHosts)
        {
            if (!s_semanticTokensHosts.TryGetValue(Model, out var host))
            {
                host = new SharedSemanticTokensHost(this);
                s_semanticTokensHosts.Add(Model, host);
            }
            else
            {
                host.Attach(this);
            }
            _semanticTokensHost = host;
        }
    }

    private void DetachSemanticTokensHost()
    {
        var host = _semanticTokensHost;
        _semanticTokensHost = null;
        if (host is null) return;

        lock (s_semanticTokensHosts)
        {
            if (host.Detach(this))
            {
                s_semanticTokensHosts.Remove(Model);
            }
        }
    }

    private string ResolveLanguageId(string? idOrName) =>
        BuiltInLanguageSupport.EnsureRegistered(LanguageServices, _registeredBuiltInLanguages, idOrName);

    // ---- Contributions & Commands ----

    private void RegisterEditorCommands(IReadOnlyList<EditorCommand> commands)
    {
        foreach (var command in commands)
        {
            if (_editorCommands.ContainsKey(command.Id) || CommandsRegistry.GetCommand(command.Id) is not null) continue;
            _editorCommands[command.Id] = command;
            var captured = command;
            CommandsRegistry.RegisterCommand(new PlatformCommand(
                command.Id,
                (_, args) => RunEditorCommand(captured, args.Length > 0 ? args[0] : null)));

            foreach (var kb in command.Keybindings)
            {
                var when = command.Precondition is null ? kb.When : kb.When is null ? command.Precondition : ContextKeyExpr.And(kb.When, command.Precondition);
                KeybindingsRegistry.RegisterKeybindingRule(new KeybindingRule
                {
                    Id = command.Id,
                    Weight = kb.Weight,
                    Args = kb.Args,
                    When = when,
                    Primary = kb.Primary,
                    Secondary = kb.Secondary,
                    Win = kb.Win,
                    Linux = kb.Linux,
                    Mac = kb.Mac,
                });
            }

            if (command is EditorAction action)
            {
                _actions[action.Id] = new CodeEditorAction(this, action);
            }
        }
        _surface.InvalidateKeybindings();
    }

    private Task RunEditorCommand(EditorCommand command, object? args) =>
        ContextKeyService.ContextMatchesRules(command.Precondition)
            ? command.RunEditorCommand(this, args)
            : Task.CompletedTask;

    private void InitializeContributions()
    {
        if (_contributionsInitialized || ViewModel is null) return;
        _contributionsInitialized = true;
        Array.Clear(_finishedInstantiation);
        _pendingContributions.Clear();
        foreach (var desc in CodeEditorContributions.Contributions)
        {
            _pendingContributions.TryAdd(desc.Id, desc);
        }
        InstantiateSome(EditorContributionInstantiation.Eager);
        InstantiateSome(EditorContributionInstantiation.AfterFirstRender);
    }

    internal void OnBeforeInteractionEvent() => InstantiateSome(EditorContributionInstantiation.BeforeFirstInteraction);

    private void InstantiateSome(EditorContributionInstantiation kind)
    {
        if (!_contributionsInitialized || _finishedInstantiation[(int)kind]) return;
        _finishedInstantiation[(int)kind] = true;
        foreach (var desc in CodeEditorContributions.Contributions)
        {
            if (desc.Instantiation == kind) InstantiateById(desc.Id);
        }
    }

    private void InstantiateById(string id)
    {
        if (!_pendingContributions.Remove(id, out var desc)) return;
        try
        {
            var inst = desc.Create(this);
            _contributionInstances.Add((desc.Id, inst));
        }
        catch (Exception ex)
        {
            UnexpectedErrors.Report(ex);
        }
    }

    private void DisposeContributions()
    {
        for (var i = _contributionInstances.Count - 1; i >= 0; i--)
        {
            try { _contributionInstances[i].Instance.Dispose(); }
            catch { }
        }
        _contributionInstances.Clear();
        _pendingContributions.Clear();
        _contributionsInitialized = false;
    }

    // ---- Component Lifecycle & Rendering ----

    protected override bool CanAdoptProps(Component other) =>
        other is CodeEditor editor && ReferenceEquals(Document, editor.Document);

    protected override bool PropsEqual(Component other) =>
        other is CodeEditor o
        && (Document is not null || string.Equals(_lastPropText, o._text, StringComparison.Ordinal))
        && string.Equals(LanguageId, o.LanguageId, StringComparison.Ordinal)
        && IsReadOnly == o.IsReadOnly
        && TabSize == o.TabSize
        && InsertSpaces == o.InsertSpaces
        && WordWrap == o.WordWrap
        && ShowLineNumbers == o.ShowLineNumbers
        && string.Equals(LineNumbersMode, o.LineNumbersMode, StringComparison.Ordinal)
        && LineHeightPx.Equals(o.LineHeightPx)
        && ShowGlyphMargin == o.ShowGlyphMargin
        && ShowMinimap == o.ShowMinimap
        && MinimapScale == o.MinimapScale
        && string.Equals(MinimapShowSlider, o.MinimapShowSlider, StringComparison.Ordinal)
        && MinimapMaxColumn == o.MinimapMaxColumn
        && MinimapRenderCharacters == o.MinimapRenderCharacters
        && ShowCodeLens == o.ShowCodeLens
        && string.Equals(CursorStyle, o.CursorStyle, StringComparison.Ordinal)
        && string.Equals(CursorBlinking, o.CursorBlinking, StringComparison.Ordinal)
        && string.Equals(CursorSmoothCaretAnimation, o.CursorSmoothCaretAnimation, StringComparison.Ordinal)
        && string.Equals(RenderWhitespace, o.RenderWhitespace, StringComparison.Ordinal)
        && BracketPairColorizationEnabled == o.BracketPairColorizationEnabled
        && HoverEnabled == o.HoverEnabled
        && HoverDelayMs == o.HoverDelayMs
        && QuickSuggestions == o.QuickSuggestions
        && SuggestOnTriggerCharacters == o.SuggestOnTriggerCharacters
        && string.Equals(AcceptSuggestionOnEnter, o.AcceptSuggestionOnEnter, StringComparison.Ordinal)
        && string.Equals(FindSeedSearchStringFromSelection, o.FindSeedSearchStringFromSelection, StringComparison.Ordinal)
        && string.Equals(FindAutoFindInSelection, o.FindAutoFindInSelection, StringComparison.Ordinal)
        && AccessibilityPageSize == o.AccessibilityPageSize
        && ShowIndentGuides == o.ShowIndentGuides
        && SmoothScrolling == o.SmoothScrolling
        && StickyScroll == o.StickyScroll
        && StickyScrollMaxLineCount == o.StickyScrollMaxLineCount
        && ColorDecorators == o.ColorDecorators
        && FormatOnType == o.FormatOnType
        && FormatOnPaste == o.FormatOnPaste
        && LinkedEditing == o.LinkedEditing
        && SemanticHighlighting == o.SemanticHighlighting
        && UseVsCodeDarkModernPalette == o.UseVsCodeDarkModernPalette
        && Borderless == o.Borderless
        && FontSize.Equals(o.FontSize)
        && ReferenceEquals(FontFamily, o.FontFamily)
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && string.Equals(InlineStyle, o.InlineStyle, StringComparison.Ordinal);

    protected override void AdoptProps(Component other)
    {
        var o = (CodeEditor)other;
        if (Document is null && !string.Equals(_lastPropText, o._text, StringComparison.Ordinal))
        {
            _text = o._text;
            _textDirty = false;
        }
        LanguageId = o.LanguageId;
        IsReadOnly = o.IsReadOnly;
        TabSize = Math.Max(1, o.TabSize);
        InsertSpaces = o.InsertSpaces;
        WordWrap = o.WordWrap;
        _showLineNumbers = o.ShowLineNumbers;
        _lineNumbersMode = NormalizeLineNumbersMode(o.LineNumbersMode);
        if (!_showLineNumbers) _lineNumbersMode = "off";
        else if (string.Equals(_lineNumbersMode, "off", StringComparison.Ordinal)) _showLineNumbers = false;
        _lineHeightPx = o.LineHeightPx > 0 ? Math.Clamp(o.LineHeightPx, 10, 120) : 0;
        ShowGlyphMargin = o.ShowGlyphMargin;
        ShowMinimap = o.ShowMinimap;
        _minimapScale = Math.Clamp(o.MinimapScale, 1, 3);
        _minimapShowSlider = NormalizeMinimapShowSlider(o.MinimapShowSlider);
        _minimapMaxColumn = Math.Clamp(o.MinimapMaxColumn, 40, 240);
        _minimapRenderCharacters = o.MinimapRenderCharacters;
        _showCodeLens = o.ShowCodeLens;
        _cursorStyle = NormalizeCursorStyle(o.CursorStyle);
        _cursorBlinking = NormalizeCursorBlinking(o.CursorBlinking);
        _cursorSmoothCaretAnimation = NormalizeCursorSmoothCaretAnimation(o.CursorSmoothCaretAnimation);
        _renderWhitespace = NormalizeRenderWhitespace(o.RenderWhitespace);
        _bracketPairColorizationEnabled = o.BracketPairColorizationEnabled;
        _hoverEnabled = o.HoverEnabled;
        _hoverDelayMs = Math.Clamp(o.HoverDelayMs, 0, 2000);
        _quickSuggestions = o.QuickSuggestions;
        _suggestOnTriggerCharacters = o.SuggestOnTriggerCharacters;
        _acceptSuggestionOnEnter = NormalizeAcceptSuggestionOnEnter(o.AcceptSuggestionOnEnter);
        _findSeedSearchStringFromSelection = NormalizeFindSeedSearchStringFromSelection(o.FindSeedSearchStringFromSelection);
        _findAutoFindInSelection = NormalizeFindAutoFindInSelection(o.FindAutoFindInSelection);
        _accessibilityPageSize = Math.Clamp(o.AccessibilityPageSize, 1, 10000);
        ShowIndentGuides = o.ShowIndentGuides;
        SmoothScrolling = o.SmoothScrolling;
        _stickyScroll = o.StickyScroll;
        _stickyScrollMaxLineCount = Math.Clamp(o.StickyScrollMaxLineCount, 1, 20);
        ColorDecorators = o.ColorDecorators;
        FormatOnType = o.FormatOnType;
        FormatOnPaste = o.FormatOnPaste;
        LinkedEditing = o.LinkedEditing;
        SemanticHighlighting = o.SemanticHighlighting;
        UseVsCodeDarkModernPalette = o.UseVsCodeDarkModernPalette;
        Borderless = o.Borderless;
        FontSize = o.FontSize;
        FontFamily = o.FontFamily;
        Class = o.Class;
        InlineStyle = o.InlineStyle;
        OnReady = o.OnReady;
        OnTextChanged = o.OnTextChanged;
        OnCursorPositionChanged = o.OnCursorPositionChanged;
        OnCursorSelectionChanged = o.OnCursorSelectionChanged;
        OnUndoRedoStateChanged = o.OnUndoRedoStateChanged;
        SuppressSuggestPredicate = o.SuppressSuggestPredicate;
        ExternalWorkspaceEditHandler = o.ExternalWorkspaceEditHandler;
        ExternalCommandHandler = o.ExternalCommandHandler;
        OnNavigateLocation = o.OnNavigateLocation;
        OnShowReferences = o.OnShowReferences;
        OnPeekLocations = o.OnPeekLocations;
        SyncProps(initial: false);
    }

    private void SyncProps(bool initial)
    {
        ApplyEffectiveTheme(ArcThemeManager.PeekTokens());
        _semanticTokensHost?.SyncSetting();

        var lang = ResolveLanguageId(Document?.LanguageId ?? LanguageId);
        if (initial || lang != _lastPropLang)
        {
            _lastPropLang = lang;
            LanguageIdCodec.Register(lang);
            BuiltInLanguageSupport.EnsureTokenizerReady(LanguageServices, lang);
            if (!string.Equals(Model.GetLanguageId(), lang, StringComparison.Ordinal))
            {
                Model.SetLanguage(lang);
            }
            else if (initial)
            {
                Model.Tokenization.ResetTokenization();
            }
        }

        if (Document is null && (initial || (!_textDirty && _text != _lastPropText && !_syncingText)))
        {
            _syncingText = true;
            try
            {
                _lastPropText = _text ?? string.Empty;
                Model.SetValue(_lastPropText);
            }
            finally
            {
                _syncingText = false;
            }
            UpdateUndoRedoState();
        }

        if (initial || TabSize != _lastPropTabSize || InsertSpaces != _lastPropInsertSpaces)
        {
            _lastPropTabSize = Math.Max(1, TabSize);
            _lastPropInsertSpaces = InsertSpaces;
            Model.UpdateOptions(new TextModelUpdateOptions { TabSize = _lastPropTabSize, IndentSizeIsTabSize = true, InsertSpaces = _lastPropInsertSpaces });
        }

        var effectiveReadOnly = IsEffectiveReadOnly;
        var minimapOptionChanged = !initial && (
            _minimapScale != _lastPropMinimapScale
            || !string.Equals(_minimapShowSlider, _lastPropMinimapShowSlider, StringComparison.Ordinal)
            || _minimapMaxColumn != _lastPropMinimapMaxColumn
            || _minimapRenderCharacters != _lastPropMinimapRenderCharacters);
        var codeLensChanged = !initial && _showCodeLens != _lastPropShowCodeLens;
        var stickyChanged = !initial && (StickyScroll != _lastPropStickyScroll || StickyScrollMaxLineCount != _lastPropStickyScrollMaxLineCount);
        var cursorStyleChanged = !initial && !string.Equals(_cursorStyle, _lastPropCursorStyle, StringComparison.Ordinal);
        var cursorBlinkingChanged = !initial && !string.Equals(_cursorBlinking, _lastPropCursorBlinking, StringComparison.Ordinal);
        var smoothCaretChanged = !initial && !string.Equals(_cursorSmoothCaretAnimation, _lastPropCursorSmoothCaretAnimation, StringComparison.Ordinal);
        var renderWhitespaceChanged = !initial && !string.Equals(_renderWhitespace, _lastPropRenderWhitespace, StringComparison.Ordinal);
        var bracketColorizationChanged = !initial && _bracketPairColorizationEnabled != _lastPropBracketPairColorizationEnabled;
        var lineNumbersModeChanged = !initial && !string.Equals(_lineNumbersMode, _lastPropLineNumbersMode, StringComparison.Ordinal);
        var lineHeightChanged = !initial && Math.Abs(_lineHeightPx - _lastPropLineHeightPx) >= 0.001;
        var behaviorOptionChanged = !initial && (
            _hoverEnabled != _lastPropHoverEnabled
            || _hoverDelayMs != _lastPropHoverDelayMs
            || _quickSuggestions != _lastPropQuickSuggestions
            || _suggestOnTriggerCharacters != _lastPropSuggestOnTriggerCharacters
            || !string.Equals(_acceptSuggestionOnEnter, _lastPropAcceptSuggestionOnEnter, StringComparison.Ordinal)
            || !string.Equals(_findSeedSearchStringFromSelection, _lastPropFindSeedSearchStringFromSelection, StringComparison.Ordinal)
            || !string.Equals(_findAutoFindInSelection, _lastPropFindAutoFindInSelection, StringComparison.Ordinal)
            || _accessibilityPageSize != _lastPropAccessibilityPageSize);

        var configDirty = initial
            || effectiveReadOnly != _lastPropReadOnly
            || WordWrap != _lastPropWordWrap
            || _showLineNumbers != _lastPropShowLineNumbers
            || lineNumbersModeChanged
            || ShowMinimap != _lastPropShowMinimap
            || _minimapScale != _lastPropMinimapScale
            || ShowIndentGuides != _lastPropShowIndentGuides
            || SmoothScrolling != _lastPropSmoothScrolling
            || stickyChanged;

        _lastPropReadOnly = effectiveReadOnly;
        _lastPropWordWrap = WordWrap;
        _lastPropShowLineNumbers = _showLineNumbers;
        _lastPropLineNumbersMode = _lineNumbersMode;
        _lastPropLineHeightPx = _lineHeightPx;
        _lastPropShowMinimap = ShowMinimap;
        _lastPropShowIndentGuides = ShowIndentGuides;
        _lastPropSmoothScrolling = SmoothScrolling;
        _lastPropStickyScroll = StickyScroll;
        _lastPropStickyScrollMaxLineCount = StickyScrollMaxLineCount;
        _lastPropMinimapScale = _minimapScale;
        _lastPropMinimapShowSlider = _minimapShowSlider;
        _lastPropMinimapMaxColumn = _minimapMaxColumn;
        _lastPropMinimapRenderCharacters = _minimapRenderCharacters;
        _lastPropShowCodeLens = _showCodeLens;
        _lastPropCursorStyle = _cursorStyle;
        _lastPropCursorBlinking = _cursorBlinking;
        _lastPropCursorSmoothCaretAnimation = _cursorSmoothCaretAnimation;
        _lastPropRenderWhitespace = _renderWhitespace;
        _lastPropBracketPairColorizationEnabled = _bracketPairColorizationEnabled;
        _lastPropHoverEnabled = _hoverEnabled;
        _lastPropHoverDelayMs = _hoverDelayMs;
        _lastPropQuickSuggestions = _quickSuggestions;
        _lastPropSuggestOnTriggerCharacters = _suggestOnTriggerCharacters;
        _lastPropAcceptSuggestionOnEnter = _acceptSuggestionOnEnter;
        _lastPropFindSeedSearchStringFromSelection = _findSeedSearchStringFromSelection;
        _lastPropFindAutoFindInSelection = _findAutoFindInSelection;
        _lastPropAccessibilityPageSize = _accessibilityPageSize;
        _editorReadOnlyKey.Set(effectiveReadOnly);

        if (minimapOptionChanged)
        {
            _surface.ResetMinimap();
            _surface.InvalidateLayers(CodeEditorLayers.Minimap);
        }
        if (cursorBlinkingChanged)
        {
            _surface.ResetBlinkTimer();
        }
        else if (cursorStyleChanged)
        {
            _surface.InvalidateLayers(CodeEditorLayers.Cursors);
        }
        if (smoothCaretChanged)
        {
            _surface.OnSmoothCaretOptionChanged();
        }
        if (renderWhitespaceChanged)
        {
            _surface.InvalidateLayers(CodeEditorLayers.Decorations);
        }
        if (bracketColorizationChanged)
        {
            _surface.InvalidateLineCache();
            _surface.InvalidateLayers(CodeEditorLayers.Text);
        }
        if (behaviorOptionChanged)
        {
            _surface.ResetHoverTracking();
        }

        _surface.UpdateFont();
        if (configDirty) _surface.UpdateConfiguration();
        if (configDirty || minimapOptionChanged || codeLensChanged || stickyChanged || cursorStyleChanged || cursorBlinkingChanged
            || smoothCaretChanged || renderWhitespaceChanged || bracketColorizationChanged || lineHeightChanged || behaviorOptionChanged)
        {
            _onDidChangeConfiguration.Fire(null);
        }
    }

    private static string NormalizeMinimapShowSlider(string? value) =>
        string.Equals(value, "mouseover", StringComparison.OrdinalIgnoreCase) ? "mouseover" : "always";

    private static string NormalizeCursorStyle(string? value) => value?.ToLowerInvariant() switch
    {
        "block" => "block",
        "underline" => "underline",
        "line-thin" => "line-thin",
        "block-outline" => "block-outline",
        "underline-thin" => "underline-thin",
        _ => "line",
    };

    private static string NormalizeCursorBlinking(string? value) => value?.ToLowerInvariant() switch
    {
        "smooth" => "smooth",
        "phase" => "phase",
        "expand" => "expand",
        "solid" => "solid",
        _ => "blink",
    };

    private static string NormalizeRenderWhitespace(string? value) => value?.ToLowerInvariant() switch
    {
        "none" => "none",
        "boundary" => "boundary",
        "trailing" => "trailing",
        "all" => "all",
        _ => "selection",
    };

    private static string NormalizeCursorSmoothCaretAnimation(string? value) => value?.ToLowerInvariant() switch
    {
        "on" => "on",
        "explicit" => "explicit",
        _ => "off",
    };

    private static string NormalizeLineNumbersMode(string? value) => value?.ToLowerInvariant() switch
    {
        "off" => "off",
        "relative" => "relative",
        _ => "on",
    };

    private static string NormalizeAcceptSuggestionOnEnter(string? value) => value?.ToLowerInvariant() switch
    {
        "smart" => "smart",
        "off" => "off",
        _ => "on",
    };

    private static string NormalizeFindSeedSearchStringFromSelection(string? value) => value?.ToLowerInvariant() switch
    {
        "never" => "never",
        "selection" => "selection",
        _ => "always",
    };

    private static string NormalizeFindAutoFindInSelection(string? value) => value?.ToLowerInvariant() switch
    {
        "always" => "always",
        "multiline" => "multiline",
        _ => "never",
    };

    protected override void OnMount()
    {
        ArcEditorControls.Register();
        _attached = true;
        // Fresh component descriptions that are only used for reconciliation never subscribe.
        if (Document is not null)
        {
            Document.EnsureOpen();
            SubscribeToModel();
            _surface.UpdateConfiguration();
            UpdateUndoRedoState();
        }
        _surface.BindLayerRefs(
            _bgRef.Current as DrawingSurfaceElement,
            _selRef.Current as DrawingSurfaceElement,
            _textRef.Current as DrawingSurfaceElement,
            _decoRef.Current as DrawingSurfaceElement,
            _cursorRef.Current as DrawingSurfaceElement,
            _gutterRef.Current as DrawingSurfaceElement,
            _minimapRef.Current as DrawingSurfaceElement,
            _overviewRef.Current as DrawingSurfaceElement,
            _scrollRef.Current as DrawingSurfaceElement);
        _surface.Attach(Root, _viewportRef.Current);
        SyncProps(initial: true);
        AttachSemanticTokensHost();
        ViewModel?.VisibleLinesStabilized();
        InitializeContributions();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        _attached = false;
        ResetDebugGutterTransientState();
        DetachSemanticTokensHost();
        DisposeContributions();
        _overlaySlots.Clear();
        _surface.Detach();
        _modeContext?.Dispose();
        _markerDecorationsRegistration?.Dispose();
        if (ViewModel is not null)
        {
            ViewModel.OutgoingEvent -= OnOutgoingViewModelEvent;
            if (_revealHandler is not null)
            {
                ViewModel.RemoveViewEventHandler(_revealHandler);
                _revealHandler.Dispose();
                _revealHandler = null;
            }
            ViewModel.Dispose();
            ViewModel = null;
        }
        if (_attachedView is not null)
        {
            Model.OnBeforeDetached(_attachedView);
            _attachedView = null;
        }
        Model.DidChangeContent -= OnModelContentChanged;
        Model.DidChangeLanguage -= OnModelLanguageChanged;
        if (Document is null) Model.Dispose();
        else Document.ReleaseIfClosed();
        _surface.Dispose();
    }

    protected override Node Build()
    {
        _ = _overlayVersion.Value;
        ApplyEffectiveTheme(ArcThemeManager.Tokens);

        const string layerStyle = "position:absolute;inset:0;width:100%;height:100%;pointer-events:none;";

        _drawBg ??= _surface.RenderBackground;
        _drawSel ??= _surface.RenderSelection;
        _drawText ??= _surface.RenderText;
        _drawDeco ??= _surface.RenderDecorations;
        _drawCursor ??= _surface.RenderCursors;
        _drawGutter ??= _surface.RenderGutter;
        _drawMinimap ??= _surface.RenderMinimap;
        _drawOverview ??= _surface.RenderOverviewRuler;
        _drawScroll ??= _surface.RenderScrollBars;
        _onPointerDownDelegate ??= _surface.HandlePointerDown;
        _onPointerMoveDelegate ??= _surface.HandlePointerMove;
        _onPointerUpDelegate ??= _surface.HandlePointerUp;
        _onPointerLeaveDelegate ??= _surface.HandlePointerLeave;
        _onWheelDelegate ??= _surface.HandleWheel;
        _onKeyDownDelegate ??= _surface.HandleKeyDown;
        _onKeyUpDelegate ??= _surface.HandleKeyUp;
        _onFocusDelegate ??= _ => _surface.HandleFocus();
        _onBlurDelegate ??= _ => _surface.HandleBlur();

        var children = new NodeList(11 + _overlaySlots.Count)
        {
            new DrawingSurface { Key = "bg", Ref = _bgRef, Style = layerStyle, ClipToBounds = true, Draw = _drawBg },
            new DrawingSurface { Key = "sel", Ref = _selRef, Style = layerStyle, ClipToBounds = true, Draw = _drawSel },
            new DrawingSurface { Key = "text", Ref = _textRef, Style = layerStyle, ClipToBounds = true, Draw = _drawText },
            new DrawingSurface { Key = "deco", Ref = _decoRef, Style = layerStyle, ClipToBounds = true, Draw = _drawDeco },
            new DrawingSurface { Key = "cursor", Ref = _cursorRef, Style = layerStyle, ClipToBounds = true, Draw = _drawCursor },
            new DrawingSurface { Key = "gutter", Ref = _gutterRef, Style = layerStyle, ClipToBounds = true, Draw = _drawGutter },
            new DrawingSurface { Key = "minimap", Ref = _minimapRef, Style = layerStyle, ClipToBounds = true, Draw = _drawMinimap },
            new DrawingSurface { Key = "overview", Ref = _overviewRef, Style = layerStyle, ClipToBounds = true, Draw = _drawOverview },
            new DrawingSurface { Key = "scroll", Ref = _scrollRef, Style = layerStyle, ClipToBounds = true, Draw = _drawScroll },
        };

        foreach (var (id, factory) in _overlaySlots)
        {
            if (factory() is { } node)
            {
                node.Key = "ov-" + id;
                children.Add(node);
            }
        }

        _cachedBorderless = Borderless;
        _cachedUserClass = Class;
        _bindRootClass ??= ComputeRootClass;

        var root = new Div
        {
            Ref = _viewportRef,
            TabIndex = 0,
            BindClass = _bindRootClass,
            Style = InlineStyle,
            OnPointerDown = _onPointerDownDelegate,
            OnPointerMove = _onPointerMoveDelegate,
            OnPointerUp = _onPointerUpDelegate,
            OnPointerLeave = _onPointerLeaveDelegate,
            OnWheel = _onWheelDelegate,
            OnKeyDown = _onKeyDownDelegate,
            OnKeyUp = _onKeyUpDelegate,
            OnFocus = _onFocusDelegate,
            OnBlur = _onBlurDelegate,
            Children = children,
        };
        root.Attributes["data-slot"] = "arc-code-editor";
        root.Attributes["role"] = "textbox";
        root.Attributes["aria-multiline"] = "true";
        return root;
    }

    private string ComputeRootClass()
    {
        _ = _cursorVersion.Value;
        var cursorCls = (_hoverPointerCursor || _surfaceHoverCursor == CodeEditorSurfaceCursor.Pointer)
            ? "cursor-pointer"
            : _surfaceHoverCursor == CodeEditorSurfaceCursor.Default
                ? "cursor-default"
                : "cursor-text";
        var rootBaseClass = _cachedBorderless
            ? "relative w-full h-full min-h-[160px] overflow-hidden outline-none select-none " + cursorCls
            : "relative w-full h-full min-h-[160px] overflow-hidden rounded-panel border border-border bg-surface outline-none select-none " + cursorCls;
        return ArcParts.Cn(rootBaseClass, _cachedUserClass);
    }

    // ---- IEditorActionHost / ICoreCommandsCodeEditor / IContextKeyServiceProvider / ICodeEditorService / IServicesAccessor ----

    IContextKeyService IContextKeyServiceProvider.ContextKeyService => ContextKeyService;
    bool ICoreCommandsCodeEditor.IsReadOnly => IsEffectiveReadOnly;
    IViewModel? ICoreCommandsCodeEditor.GetViewModel() => ViewModel;
    TextModel? ICoreCommandsCodeEditor.GetModel() => Model;
    bool ICoreCommandsCodeEditor.PushUndoStop() => PushUndoStop();
    void ICoreCommandsCodeEditor.ExecuteCommands(string? source, IReadOnlyList<EditCommand?> commands) => ViewModel?.ExecuteCommands(commands, source);
    bool IEditorActionHost.ExecuteEdits(string? source, IReadOnlyList<SingleEditOperation> edits, IReadOnlyList<TextSelection>? endCursorState) =>
        ExecuteEdits(source, edits, endCursorState);
    LanguageConfigurationService IEditorActionHost.LanguageConfigurationService => LanguageConfigurationService;
    LanguageFeatures? IEditorActionHost.LanguageFeatures => LanguageFeatures;
    ICoreCommandsCodeEditor? ICodeEditorService.GetFocusedCodeEditor() => this;
    ICoreCommandsCodeEditor? ICodeEditorService.GetActiveCodeEditor() => this;
    T IServicesAccessor.Get<T>() => this as T ?? throw new InvalidOperationException($"Unknown service '{typeof(T).Name}'.");

    private sealed class NoDialogs : IUndoRedoDialogService
    {
        public ValueTask<UndoChoice> PromptAsync(UndoRedoPromptOptions options) => ValueTask.FromResult(UndoChoice.All);
        public ValueTask<bool> ConfirmAsync(UndoRedoConfirmOptions options) => ValueTask.FromResult(true);
    }

    private sealed class NoNotifications : IUndoRedoNotificationService
    {
        public void Warn(string message) { }
        public void Error(Exception error) { }
    }

    private sealed class SharedSemanticTokensHost : IDisposable
    {
        private readonly List<CodeEditor> _editors = [];
        private readonly StandaloneSemanticTokensThemeService _themeService;
        private readonly SemanticTokensStylingService _stylingService;
        private readonly DocumentSemanticTokensFeature _feature;
        private readonly IDisposable _modelReg;
        private bool _disposed;

        public SharedSemanticTokensHost(CodeEditor owner)
        {
            _editors.Add(owner);
            _themeService = new StandaloneSemanticTokensThemeService(owner.LanguageServices.ThemeService)
            {
                ThemeSemanticHighlighting = true,
            };
            _stylingService = new SemanticTokensStylingService(_themeService);
            var scheduler = new IdleScheduler(
                runWhenIdle: callback => ScheduleOnActiveEditor(TimeSpan.FromMilliseconds(1), callback),
                runAfter: ScheduleOnActiveEditor);
            _feature = new DocumentSemanticTokensFeature(
                _stylingService,
                owner.LanguageFeatures.DocumentSemanticTokensProvider,
                ComputeSetting(),
                scheduler);
            _modelReg = _feature.AddModel(owner.Model);
        }

        public void Attach(CodeEditor editor)
        {
            if (!_editors.Contains(editor)) _editors.Add(editor);
            SyncSetting();
        }

        public bool Detach(CodeEditor editor)
        {
            _editors.Remove(editor);
            if (_editors.Count == 0)
            {
                Dispose();
                return true;
            }
            SyncSetting();
            return false;
        }

        public void SyncSetting()
        {
            if (!_disposed) _feature.Setting = ComputeSetting();
        }

        private EditorSemanticHighlighting ComputeSetting() =>
            _editors.Any(static e => e.SemanticHighlighting)
                ? EditorSemanticHighlighting.Enabled
                : EditorSemanticHighlighting.Disabled;

        private IDisposable ScheduleOnActiveEditor(TimeSpan delay, Action callback)
        {
            for (var i = 0; i < _editors.Count; i++)
            {
                var ed = _editors[i];
                if (ed._attached && !ed.Model.IsDisposed())
                {
                    return ed.ScheduleIdleCallback(delay, callback);
                }
            }
            return RegistrationDisposable.ToDisposable(static () => { });
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _modelReg.Dispose();
            _feature.Dispose();
            _stylingService.Dispose();
            _themeService.Dispose();
        }
    }
}
