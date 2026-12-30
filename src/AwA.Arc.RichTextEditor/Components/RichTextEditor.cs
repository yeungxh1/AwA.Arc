using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.RichTextEditor;

/// <summary>
/// Full-featured WYSIWYG Rich Text Editor component for AwAUI powered by a direct-drawing
/// <see cref="DrawingSurface"/> writing canvas (<see cref="RichTextEditorSurface"/>) with live
/// inline formatting, Monarch syntax-highlighted code blocks, interactive resizable tables,
/// floating selection toolbar, caret-anchored slash commands, left-gutter block handles,
/// native IME &amp; Markdown input rules, find &amp; replace, and Markdown/HTML round-trip serialization.
/// </summary>
public sealed partial class RichTextEditor : Component
{
    private RichTextEditorEngine? _engineField;
    private RichTextEditorEngine _engine => _engineField ??= new();
    private RichTextEditorSurface? _surfaceField;
    private RichTextEditorSurface _surface => _surfaceField ??= new(this);
    private readonly State<int> _chromeVersion = new(0);
    private readonly State<bool> _showBlockMenu = new(false);
    private readonly State<bool> _showColorMenu = new(false);
    private readonly State<bool> _showFindBar = new(false);
    private readonly State<bool> _showLinkBar = new(false);
    private readonly State<bool> _showSlashMenu = new(false);
    private readonly State<int> _slashSelectedIndex = new(0);
    private readonly State<string> _slashFilter = new(string.Empty);
    private readonly State<int> _blockHandleMenuBlock = new(-1);
    private readonly State<int> _codeLangMenuBlock = new(-1);
    private readonly State<string> _findQuery = new(string.Empty);
    private readonly State<string> _replaceText = new(string.Empty);
    private readonly State<bool> _findMatchCase = new(false);
    private readonly State<string> _linkInput = new(string.Empty);
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _handleRef = new();
    private readonly Ref<Element> _findInputRef = new();
    private readonly Ref<Element> _linkInputRef = new();

    private bool _engineWired;
    private bool _suppressExternalEvent;
    private RichTextDocument? _lastAppliedDocument;
    private string? _lastAppliedMarkdown;
    private string? _lastAppliedHtml;
    private RichTextClipboardFragment? _internalClipboard;
    private string? _internalClipboardPlainText;
    private string? _internalClipboardHtml;
    private bool _internalClipboardSyncedToSystem;
    private int _surfaceLayoutVersion;
    private int _surfacePaintVersion;

    private Func<DrawingSurfaceMeasureContext, AwAUI.Size>? _measureDelegate;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;

    public RichTextEditor()
    {
    }

    private void FocusSurfaceNoScroll() =>
        _surfaceRef.Current?.Focus(new FocusOptions { Origin = FocusOrigin.Pointer, PreventScroll = true });

    /// <summary>Controlled or initial structured document.</summary>
    public RichTextDocument? Document { get; set; }

    /// <summary>Controlled or initial Markdown content (used when <see cref="Document"/> is null).</summary>
    public string? Markdown { get; set; }

    /// <summary>Controlled or initial HTML content (used when both <see cref="Document"/> and <see cref="Markdown"/> are null).</summary>
    public string? Html { get; set; }

    /// <summary>When true, disables all editing interactions and hides editing affordances.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Shows the top formatting toolbar (default true).</summary>
    public bool ShowToolbar { get; set; } = true;

    /// <summary>Shows the bottom word/character/block count status bar (default true).</summary>
    public bool ShowStatusBar { get; set; } = true;

    /// <summary>Shows the floating selection formatting bubble toolbar when text is selected (default true).</summary>
    public bool ShowFloatingToolbar { get; set; } = true;

    /// <summary>Shows the left-gutter hover block handle for turning/reordering/deleting blocks (default true).</summary>
    public bool ShowBlockHandles { get; set; } = true;

    /// <summary>Placeholder displayed in empty paragraphs.</summary>
    public string? Placeholder { get; set; } = "Type '/' for commands, or start writing...";

    /// <summary>Invoked whenever the document content changes.</summary>
    public Action<RichTextContentChangedEventArgs>? OnContentChanged { get; set; }

    /// <summary>Convenience callback invoked with serialized Markdown whenever content changes.</summary>
    public Action<string>? OnMarkdownChanged { get; set; }

    /// <summary>Invoked when a code block's copy button is clicked.</summary>
    public Action<string>? OnCodeCopy { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root editor shell.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Exposes the underlying headless editing engine for programmatic inspection and commands.</summary>
    public RichTextEditorEngine Engine => _engine;

    internal RichTextEditorSurface SurfaceForTesting => _surface;

    internal bool KeepSelectionVisible => _showLinkBar.Peek() || _showColorMenu.Peek() || _showBlockMenu.Peek();
    internal bool IsSlashMenuOpen => _showSlashMenu.Peek();
    internal bool IsBlockHandleMenuOpen => _blockHandleMenuBlock.Peek() >= 0;

    protected override void OnMount()
    {
        EnsureEngineWired();
        SyncExternalContent();
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            _surface.AttachElement(dse);
        }
        _surface.AttachHandleElement(_handleRef.Current);
    }

    protected override void OnUnmount()
    {
        if (_engineWired && _engineField is not null)
        {
            _engineField.DocumentChanged -= HandleEngineDocumentChanged;
            _engineField.SelectionChanged -= HandleEngineSelectionChanged;
            _engineWired = false;
        }
        _surfaceField?.Dispose();
    }

    protected override Node Build()
    {
        EnsureEngineWired();
        SyncExternalContent();

        _ = _chromeVersion.Value;
        bool readOnly = ReadOnly;
        var doc = _engine.Document;
        int activeIdx = Math.Clamp(_engine.Selection.Focus.BlockIndex, 0, Math.Max(0, doc.Blocks.Length - 1));

        UseEffect(() =>
        {
            if (_surfaceRef.Current is DrawingSurfaceElement dse)
            {
                _surface.AttachElement(dse);
            }
            _surface.AttachHandleElement(_handleRef.Current);
            return null;
        });

        var rootChildren = new NodeList(5);

        if (ShowToolbar && !readOnly)
        {
            rootChildren.Add(BuildToolbar());
        }

        if (_showLinkBar.Value && !readOnly)
        {
            rootChildren.Add(BuildLinkBar());
        }

        if (_showFindBar.Value)
        {
            rootChildren.Add(BuildFindBar(readOnly));
        }

        rootChildren.Add(BuildCanvasViewport(readOnly));

        if (ShowStatusBar)
        {
            rootChildren.Add(BuildStatusBar(doc, activeIdx, readOnly));
        }

        var shell = new Div
        {
            OnKeyDown = HandleShellKeyDown,
            Children = rootChildren,
        };
        shell.Attributes["role"] = "region";
        shell.Attributes["aria-label"] = "Rich text editor";
        shell.Attributes["data-readonly"] = readOnly ? "true" : "false";

        return ArcRichTextParts.Style(
            shell,
            "arc-rich-text-editor",
            "relative flex flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
    }

    private Node BuildCanvasViewport(bool readOnly)
    {
        var surfaceNode = new DrawingSurface
        {
            Ref = _surfaceRef,
            TabIndex = 0,
            Class = readOnly
                ? "block w-full outline-none cursor-default select-none"
                : "block w-full outline-none cursor-text select-none",
            Measure = _measureDelegate ??= _surface.Measure,
            Draw = _paintDelegate ??= _surface.Paint,
            LayoutVersion = _surfaceLayoutVersion,
            PaintVersion = _surfacePaintVersion,
            ClipToBounds = false,
            TextInputClient = _surface.TextInputClient,
            OnPointerDown = _surface.HandlePointerDown,
            OnPointerMove = _surface.HandlePointerMove,
            OnPointerUp = _surface.HandlePointerUp,
            OnPointerLeave = _surface.HandlePointerLeave,
            OnKeyDown = _surface.HandleKeyDown,
            OnFocus = _ => _surface.HandleFocus(),
            OnBlur = _ => _surface.HandleBlur(),
        };
        surfaceNode.Attributes["data-slot"] = "arc-rte-surface";
        surfaceNode.Attributes["role"] = "textbox";
        surfaceNode.Attributes["aria-multiline"] = "true";
        surfaceNode.Attributes["aria-readonly"] = readOnly ? "true" : "false";

        var stageChildren = new NodeList(6) { surfaceNode };

        // Always-mounted left-gutter block handle: spring-glides imperatively via SetStyleOverride
        // (transform + opacity) with zero component rebuilds while moving the pointer between blocks.
        int handleMenuIdx = _blockHandleMenuBlock.Value;
        if (!readOnly && ShowBlockHandles)
        {
            stageChildren.Add(BuildBlockGutterHandle(handleMenuIdx >= 0));
            if (handleMenuIdx >= 0 && handleMenuIdx < _engine.Blocks.Length &&
                _surface.TryGetBlockBounds(handleMenuIdx, out var menuBlockRect))
            {
                stageChildren.Add(BuildBlockHandlePopover(handleMenuIdx, menuBlockRect));
            }
        }

        // Floating selection bubble toolbar (anchored directly above selection bounds)
        if (!readOnly && ShowFloatingToolbar && !_showSlashMenu.Value && handleMenuIdx < 0 &&
            _codeLangMenuBlock.Value < 0 && _surface.TryGetSelectionAnchorRect(out var selAnchor))
        {
            stageChildren.Add(BuildFloatingSelectionToolbar(selAnchor));
        }

        // Caret-anchored Slash Command popover
        if (!readOnly && _showSlashMenu.Value)
        {
            var caretRect = _surface.GetCaretLocalRect();
            stageChildren.Add(BuildSlashCommandPopover(caretRect));
        }

        // Code block language picker popover
        int langBlockIdx = _codeLangMenuBlock.Value;
        if (!readOnly && langBlockIdx >= 0 && langBlockIdx < _engine.Blocks.Length &&
            _surface.TryGetCodeLangRect(langBlockIdx, out var langRect))
        {
            stageChildren.Add(BuildCodeLanguagePopover(langBlockIdx, langRect));
        }

        // Floating compact Table controls pill when editing inside a table
        if (!readOnly && _surface.TryGetActiveTableRect(out int activeTableIdx, out var tableRect))
        {
            stageChildren.Add(BuildFloatingTableControls(activeTableIdx, tableRect));
        }

        var innerStage = new Div
        {
            Class = "relative w-full min-h-[260px]",
            Children = stageChildren,
        };

        var viewport = new Div
        {
            Class = "relative min-h-[260px] flex-auto overflow-y-auto overscroll-contain bg-surface",
            Children = [innerStage],
        };
        viewport.Attributes["data-slot"] = "arc-rte-canvas";
        return viewport;
    }

    private void EnsureEngineWired()
    {
        if (_engineWired) return;
        _engine.DocumentChanged += HandleEngineDocumentChanged;
        _engine.SelectionChanged += HandleEngineSelectionChanged;
        _engineWired = true;
    }

    private void SyncExternalContent()
    {
        if (Document is not null && !ReferenceEquals(Document, _lastAppliedDocument))
        {
            _lastAppliedDocument = Document;
            _suppressExternalEvent = true;
            try
            {
                _engine.LoadDocument(Document, recordHistory: false);
            }
            finally
            {
                _suppressExternalEvent = false;
            }
            _surfaceLayoutVersion++;
            _surfacePaintVersion++;
        }
        else if (Document is null && Markdown is not null && !string.Equals(Markdown, _lastAppliedMarkdown, StringComparison.Ordinal))
        {
            _lastAppliedMarkdown = Markdown;
            _suppressExternalEvent = true;
            try
            {
                _engine.LoadMarkdown(Markdown, recordHistory: false);
            }
            finally
            {
                _suppressExternalEvent = false;
            }
            _surfaceLayoutVersion++;
            _surfacePaintVersion++;
        }
        else if (Document is null && Markdown is null && Html is not null && !string.Equals(Html, _lastAppliedHtml, StringComparison.Ordinal))
        {
            _lastAppliedHtml = Html;
            _suppressExternalEvent = true;
            try
            {
                _engine.LoadHtml(Html, recordHistory: false);
            }
            finally
            {
                _suppressExternalEvent = false;
            }
            _surfaceLayoutVersion++;
            _surfacePaintVersion++;
        }
    }

    private void HandleEngineDocumentChanged(RichTextContentChangedEventArgs args)
    {
        _surfaceLayoutVersion++;
        _surfacePaintVersion++;
        _surface.OnDocumentOrSelectionMutated(contentChanged: true);
        BumpChrome();

        if (!_suppressExternalEvent)
        {
            OnContentChanged?.Invoke(args);
            OnMarkdownChanged?.Invoke(args.Markdown);
        }
    }

    private void HandleEngineSelectionChanged(RichTextSelection selection)
    {
        _surfacePaintVersion++;
        _surface.OnDocumentOrSelectionMutated(contentChanged: false);
        BumpChrome();
    }

    private void BumpChrome()
    {
        // External content is already reflected by the current build.
        if (!_suppressExternalEvent) _chromeVersion.Value = _chromeVersion.Peek() + 1;
    }

    internal void NotifyOverlayStateChanged()
    {
        _surfacePaintVersion++;
        BumpChrome();
    }

    internal void DismissTransientPopovers()
    {
        bool changed = false;
        if (_showBlockMenu.Peek()) { _showBlockMenu.Value = false; changed = true; }
        if (_showColorMenu.Peek()) { _showColorMenu.Value = false; changed = true; }
        if (_showSlashMenu.Peek()) { _showSlashMenu.Value = false; _slashFilter.Value = string.Empty; changed = true; }
        if (_blockHandleMenuBlock.Peek() >= 0) { _blockHandleMenuBlock.Value = -1; changed = true; }
        if (_codeLangMenuBlock.Peek() >= 0) { _codeLangMenuBlock.Value = -1; changed = true; }
        if (changed) BumpChrome();
    }

    internal void ToggleCodeLanguagePicker(int blockIndex)
    {
        _showBlockMenu.Value = false;
        _showColorMenu.Value = false;
        _blockHandleMenuBlock.Value = -1;
        _codeLangMenuBlock.Value = _codeLangMenuBlock.Peek() == blockIndex ? -1 : blockIndex;
        BumpChrome();
    }

    internal void OpenFindBar()
    {
        if (!_showFindBar.Peek())
        {
            _showFindBar.Value = true;
            if (!string.IsNullOrEmpty(_findQuery.Peek()))
            {
                _engine.Find(_findQuery.Peek(), _findMatchCase.Peek());
            }
            BumpChrome();
        }
        _findInputRef.Current?.Focus();
    }

    internal void ToggleFindBar()
    {
        bool next = !_showFindBar.Peek();
        _showFindBar.Value = next;
        if (!next)
        {
            _engine.ClearFind();
            _surfacePaintVersion++;
            _surface.InvalidatePaint();
            FocusSurfaceNoScroll();
        }
        else if (!string.IsNullOrEmpty(_findQuery.Peek()))
        {
            _engine.Find(_findQuery.Peek(), _findMatchCase.Peek());
        }
        BumpChrome();
    }

    internal void ToggleLinkBar()
    {
        if (ReadOnly) return;
        bool next = !_showLinkBar.Peek();
        _showLinkBar.Value = next;
        if (next)
        {
            _linkInput.Value = _engine.GetActiveLinkUrl() ?? string.Empty;
        }
        else
        {
            FocusSurfaceNoScroll();
        }
        BumpChrome();
    }

    private void CommitLink()
    {
        if (ReadOnly) return;
        string url = _linkInput.Peek().Trim();
        if (string.IsNullOrEmpty(url)) _engine.RemoveLink();
        else _engine.SetLink(url);
        _showLinkBar.Value = false;
        FocusSurfaceNoScroll();
        BumpChrome();
    }

    internal void SyncSlashMenuFromActiveBlock()
    {
        if (ReadOnly || !_engine.Selection.IsCollapsed)
        {
            CloseSlashMenu();
            return;
        }
        int idx = Math.Clamp(_engine.Selection.Focus.BlockIndex, 0, _engine.Blocks.Length - 1);
        var block = _engine.Blocks[idx];
        if (block.Kind == RichTextBlockKind.Paragraph && block.PlainText.StartsWith('/') && !block.PlainText.Contains(' '))
        {
            string filter = block.PlainText.Substring(1);
            _slashFilter.Value = filter;
            _slashSelectedIndex.Value = 0;
            _showSlashMenu.Value = true;
        }
        else if (_showSlashMenu.Peek())
        {
            CloseSlashMenu();
        }
    }

    internal void CloseSlashMenu()
    {
        if (_showSlashMenu.Peek())
        {
            _showSlashMenu.Value = false;
            _slashFilter.Value = string.Empty;
            _slashSelectedIndex.Value = 0;
            BumpChrome();
        }
    }

    internal void MoveSlashSelection(int delta)
    {
        var matches = GetFilteredSlashCommands();
        if (matches.Count == 0) return;
        int cur = _slashSelectedIndex.Peek();
        int next = (cur + delta + matches.Count) % matches.Count;
        _slashSelectedIndex.Value = next;
        BumpChrome();
    }

    internal void CommitActiveSlashCommand()
    {
        var matches = GetFilteredSlashCommands();
        if (matches.Count == 0)
        {
            CloseSlashMenu();
            return;
        }
        int idx = Math.Clamp(_slashSelectedIndex.Peek(), 0, matches.Count - 1);
        ExecuteSlashCommand(matches[idx].Id);
    }

    private void ExecuteSlashCommand(string commandId)
    {
        CloseSlashMenu();
        int blockIndex = Math.Clamp(_engine.Selection.Focus.BlockIndex, 0, _engine.Blocks.Length - 1);
        var block = _engine.Blocks[blockIndex];
        if (block.IsTextual && block.PlainText.StartsWith('/'))
        {
            _engine.SetBlockText(blockIndex, string.Empty);
            _engine.SetCaret(blockIndex, 0);
        }

        switch (commandId)
        {
            case "p": _engine.SetBlockKind(RichTextBlockKind.Paragraph); break;
            case "h1": _engine.SetBlockKind(RichTextBlockKind.Heading1); break;
            case "h2": _engine.SetBlockKind(RichTextBlockKind.Heading2); break;
            case "h3": _engine.SetBlockKind(RichTextBlockKind.Heading3); break;
            case "bullet": _engine.SetBlockKind(RichTextBlockKind.BulletListItem); break;
            case "ordered": _engine.SetBlockKind(RichTextBlockKind.OrderedListItem); break;
            case "task": _engine.SetBlockKind(RichTextBlockKind.TaskListItem); break;
            case "quote": _engine.SetBlockKind(RichTextBlockKind.BlockQuote); break;
            case "code": _engine.InsertCodeBlock("csharp", string.Empty); break;
            case "table": _engine.InsertTable(3, 3); break;
            case "hr": _engine.InsertHorizontalRule(); break;
        }

        FocusSurfaceNoScroll();
        BumpChrome();
    }

    internal void StoreClipboardFragment(RichTextClipboardFragment fragment)
    {
        _internalClipboard = fragment;
        _internalClipboardPlainText = fragment.PlainText;
        _internalClipboardHtml = null;
        _internalClipboardSyncedToSystem = false;
        _ = WriteClipboardFragmentAsync(fragment);
    }

    internal void ClearInternalClipboard()
    {
        _internalClipboard = null;
        _internalClipboardPlainText = null;
        _internalClipboardHtml = null;
        _internalClipboardSyncedToSystem = false;
    }

    internal System.Threading.Tasks.Task WriteClipboardFragmentAsync(RichTextClipboardFragment fragment)
    {
        if (fragment is null || fragment.IsEmpty)
        {
            return System.Threading.Tasks.Task.CompletedTask;
        }
        return WriteClipboardFragmentCoreAsync(fragment);
    }

    private async System.Threading.Tasks.Task WriteClipboardFragmentCoreAsync(RichTextClipboardFragment fragment)
    {
        var cb = _surfaceRef.Current?.Root?.Input.Clipboard ?? Root?.Input.Clipboard;
        if (cb is null || !cb.IsSupported)
        {
            return;
        }

        string plain = fragment.PlainText;
        string? html = null;
        bool wrote = false;
        try
        {
            if ((cb.SupportedFormats & ClipboardFormats.Text) != 0)
            {
                wrote |= await cb.SetTextAsync(plain).ConfigureAwait(false);
            }
            if ((cb.SupportedFormats & ClipboardFormats.Html) != 0)
            {
                html = RichTextHtmlConverter.ToHtml(new RichTextDocument(fragment.Blocks));
                if (await cb.SetHtmlAsync(html).ConfigureAwait(false))
                {
                    wrote = true;
                }
                else
                {
                    html = null;
                }
            }
            if (!wrote)
            {
                wrote = await cb.SetTextAsync(plain).ConfigureAwait(false);
            }
        }
        catch
        {
            // Ignore clipboard errors in headless or restricted environments
        }

        if (ReferenceEquals(_internalClipboard, fragment))
        {
            _internalClipboardHtml = html;
            _internalClipboardSyncedToSystem = wrote;
        }
    }

    internal void PasteFromClipboard()
    {
        if (ReadOnly) return;
        _ = PasteFromClipboardAsync();
    }

    internal async System.Threading.Tasks.Task PasteFromClipboardAsync()
    {
        if (ReadOnly) return;

        var targetCell = _surface.ActiveTableCell;
        var originalDocument = _engine.Document;
        var cb = _surfaceRef.Current?.Root?.Input.Clipboard ?? Root?.Input.Clipboard;
        if (cb is { IsSupported: false }) cb = null;
        string? sysText = null;
        string? sysHtml = null;
        if (cb is not null)
        {
            try
            {
                sysText = await cb.GetTextAsync().ConfigureAwait(false);
                if ((cb.SupportedFormats & ClipboardFormats.Html) != 0)
                {
                    sysHtml = await cb.GetHtmlAsync().ConfigureAwait(false);
                }
            }
            catch
            {
                // Fall through to internal fallback only if not synced to system
            }
        }

        RunOnUiThread(() =>
        {
            // Never let a delayed cell paste become a document paste or overwrite a different cell.
            if (ReadOnly || _surface.ActiveTableCell != targetCell) return;
            if (targetCell.HasValue && (!IsMounted || !_surface.IsFocused || !ReferenceEquals(originalDocument, _engine.Document))) return;

            void PasteFragment(RichTextClipboardFragment fragment)
            {
                if (targetCell is { } tc) _surface.PasteIntoTableCell(tc, fragment);
                else _engine.Paste(fragment);
                BumpChrome();
            }

            var internalFrag = _internalClipboard;
            if (sysText is null && sysHtml is null)
            {
                if (internalFrag is { IsEmpty: false } && (cb is null || !_internalClipboardSyncedToSystem))
                {
                    PasteFragment(internalFrag);
                }
                return;
            }

            bool textMatchesInternal = internalFrag is not null
                && string.Equals(
                    NormalizeLineEndings(sysText ?? string.Empty),
                    NormalizeLineEndings(_internalClipboardPlainText ?? string.Empty),
                    StringComparison.Ordinal);

            bool htmlMatchesInternal = internalFrag is not null
                && (sysHtml is null
                    || (_internalClipboardHtml is not null
                        && string.Equals(sysHtml, _internalClipboardHtml, StringComparison.Ordinal)));

            // Only reuse our lossless internal fragment if the external system clipboard still matches what we wrote.
            if (internalFrag is { IsEmpty: false } && textMatchesInternal && htmlMatchesInternal)
            {
                PasteFragment(internalFrag);
                return;
            }

            // System clipboard contains newer external content: invalidate stale internal fragment.
            ClearInternalClipboard();

            if (!string.IsNullOrWhiteSpace(sysHtml) && (!htmlMatchesInternal || string.IsNullOrEmpty(sysText)))
            {
                PasteFragment(RichTextClipboardFragment.FromHtml(sysHtml));
            }
            else if (!string.IsNullOrEmpty(sysText))
            {
                if (targetCell is { } tc) _surface.PasteIntoTableCell(tc, sysText);
                else _engine.PastePlainText(sysText);
                BumpChrome();
            }
        });
    }

    private static string NormalizeLineEndings(string value)
        => AwAUI.Platform.Clipboard.NormalizeNewlines(value);

    private static void RunOnUiThread(Action action)
    {
        var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null)
        {
            disp.Post(action);
        }
        else
        {
            action();
        }
    }

    private void HandleShellKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape")
        {
            if (_showSlashMenu.Peek() || _showBlockMenu.Peek() || _showColorMenu.Peek() ||
                _showLinkBar.Peek() || _showFindBar.Peek() || _blockHandleMenuBlock.Peek() >= 0 ||
                _codeLangMenuBlock.Peek() >= 0)
            {
                DismissTransientPopovers();
                if (_showLinkBar.Peek()) _showLinkBar.Value = false;
                if (_showFindBar.Peek())
                {
                    _showFindBar.Value = false;
                    _engine.ClearFind();
                    _surfacePaintVersion++;
                    _surface.InvalidatePaint();
                }
                e.PreventDefault();
                e.StopPropagation();
                FocusSurfaceNoScroll();
                BumpChrome();
            }
        }
    }

    private void ApplyMarkCommand(RichTextMarks mark)
    {
        if (ReadOnly) return;
        _surface.ClearTableCellFocus();
        _engine.ToggleMark(mark);
        FocusSurfaceNoScroll();
        BumpChrome();
    }

    internal static string BlockKindLabel(RichTextBlockKind kind) => kind switch
    {
        RichTextBlockKind.Heading1 => "Heading 1",
        RichTextBlockKind.Heading2 => "Heading 2",
        RichTextBlockKind.Heading3 => "Heading 3",
        RichTextBlockKind.BlockQuote => "Quote",
        RichTextBlockKind.BulletListItem => "Bullet List",
        RichTextBlockKind.OrderedListItem => "Numbered List",
        RichTextBlockKind.TaskListItem => "Task List",
        RichTextBlockKind.CodeBlock => "Code Block",
        RichTextBlockKind.HorizontalRule => "Divider",
        RichTextBlockKind.Table => "Table",
        RichTextBlockKind.Image => "Image",
        _ => "Paragraph",
    };
}
