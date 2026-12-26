using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using AwA.Arc;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.RichTextEditor;

/// <summary>
/// Direct-drawing WYSIWYG writing surface for <see cref="RichTextEditor"/> built natively on
/// <see cref="DrawingSurface"/> + <see cref="ParagraphBuilder"/> / <see cref="TextLayout"/>.
/// Renders all blocks, rich inline formatting, live Monarch syntax-highlighted code blocks,
/// interactive tables with column resize, multi-block selections, find matches, IME preedit,
/// and a zero-DOM-rebuild blinking caret directly on a single continuous canvas.
/// </summary>
internal sealed partial class RichTextEditorSurface
{
    internal const float SurfacePaddingLeft = 40f;   // Leaves clean room for the left-gutter block handle
    internal const float SurfacePaddingRight = 24f;
    internal const float SurfacePaddingTop = 18f;
    internal const float SurfacePaddingBottom = 36f;
    internal const float MinSurfaceHeight = 260f;
    internal const float CodeHeaderHeight = 32f;
    internal const float CodePadX = 14f;
    internal const float CodePadBottom = 12f;
    internal const float TableCellPadX = 10f;
    internal const float TableCellPadY = 7f;
    internal const float ColumnGripHitHalfWidth = 5f;
    internal const float MinColumnWidth = 64f;

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "sans-serif"];
    private static readonly string[] s_monoFonts = ["JetBrains Mono", "SF Mono", "Menlo", "Consolas", "monospace"];

    internal static readonly (string Name, string Hex, Color LightText, Color DarkText, Color LightBg, Color DarkBg)[] ColorPalette =
    [
        ("Default", "", Color.Transparent, Color.Transparent, Color.Transparent, Color.Transparent),
        ("Gray", "#71717a", Color.FromRgba(0x63, 0x67, 0x70, 0xFF), Color.FromRgba(0xA4, 0xAA, 0xB5, 0xFF), Color.FromRgba(0xF1, 0xF2, 0xF4, 0xFF), Color.FromRgba(0x2D, 0x31, 0x3A, 0xFF)),
        ("Red", "#dc2626", Color.FromRgba(0xC8, 0x2B, 0x2B, 0xFF), Color.FromRgba(0xF8, 0x71, 0x71, 0xFF), Color.FromRgba(0xFE, 0xE2, 0xE2, 0xFF), Color.FromRgba(0x45, 0x1A, 0x1A, 0xFF)),
        ("Orange", "#ea580c", Color.FromRgba(0xC2, 0x41, 0x0C, 0xFF), Color.FromRgba(0xFB, 0x92, 0x3C, 0xFF), Color.FromRgba(0xFF, 0xED, 0xD5, 0xFF), Color.FromRgba(0x43, 0x1E, 0x0C, 0xFF)),
        ("Yellow", "#ca8a04", Color.FromRgba(0xA1, 0x62, 0x07, 0xFF), Color.FromRgba(0xFA, 0xCC, 0x15, 0xFF), Color.FromRgba(0xFE, 0xF3, 0xC7, 0xFF), Color.FromRgba(0x42, 0x32, 0x0B, 0xFF)),
        ("Green", "#16a34a", Color.FromRgba(0x15, 0x80, 0x3D, 0xFF), Color.FromRgba(0x4A, 0xDE, 0x80, 0xFF), Color.FromRgba(0xDC, 0xFC, 0xE7, 0xFF), Color.FromRgba(0x14, 0x35, 0x22, 0xFF)),
        ("Blue", "#2563eb", Color.FromRgba(0x1D, 0x4E, 0xD8, 0xFF), Color.FromRgba(0x60, 0xA5, 0xFA, 0xFF), Color.FromRgba(0xDB, 0xEA, 0xFE, 0xFF), Color.FromRgba(0x17, 0x2A, 0x4A, 0xFF)),
        ("Purple", "#7c3aed", Color.FromRgba(0x6D, 0x28, 0xD9, 0xFF), Color.FromRgba(0xC0, 0x84, 0xFC, 0xFF), Color.FromRgba(0xF3, 0xE8, 0xFF, 0xFF), Color.FromRgba(0x31, 0x1C, 0x4E, 0xFF)),
    ];

    internal sealed class BlockView
    {
        public required RichTextBlock Block;
        public int Index;
        public float LayoutWidth;
        public int StyleVersion;
        public float Top;
        public float Height;
        public float ContentX;
        public float ContentY;
        public float ContentWidth;
        public TextLayout? Layout;
        public int LayoutLength;
        public List<(int Start, int End)>? InlineCodeRanges;
        public List<(int Start, int End, Color Bg)>? HighlightRanges;
        public int OrderedNumber;
        public string? Preedit;
        public int PreeditOffset;

        // Code block interactive header regions (surface-local coordinates)
        public Rect CodeLangRect;
        public Rect CodeCopyRect;

        // Task list checkbox hit rect (surface-local coordinates)
        public Rect TaskCheckRect;

        // Table layout data (when Block.Kind == Table)
        public TableLayoutData? Table;
    }

    internal sealed class TableLayoutData
    {
        public required float[] ColumnWidths;
        public required float[] ColumnOffsets; // length = cols + 1, relative to ContentX
        public required float[] RowHeights;
        public required float[] RowTops;       // length = rows + 1, relative to Block.Top
        public required TextLayout[,] CellLayouts;
        public required int[,] CellLayoutLengths;
    }

    internal readonly record struct TableCellAddress(int BlockIndex, int Row, int Col);

    internal readonly record struct TableCellCaret(int BlockIndex, int Row, int Col, int AnchorOffset, int FocusOffset)
    {
        public int Start => Math.Min(AnchorOffset, FocusOffset);
        public int End => Math.Max(AnchorOffset, FocusOffset);
        public bool IsCollapsed => AnchorOffset == FocusOffset;
    }

    private readonly RichTextEditor _owner;
    private readonly Dictionary<RichTextBlock, BlockView> _cache = new(ReferenceEqualityComparer.Instance);
    private readonly List<BlockView> _views = new();
    private readonly Dictionary<string, float[]> _customTableColumnRatios = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Bitmap> _decodedImages = new(StringComparer.Ordinal);
    private readonly RichTextEditorTextInputClient _ime;

    // Reusable paint scratch buffers and cached small label TextLayouts (allocated lazily on first paint)
    private List<Rect>? _paintRects;
    private List<Rect>? _selectionBatch;
    private List<Rect>? _findMatchBatch;
    private List<Rect>? _findActiveBatch;
    private List<Rect>? _inlineCodeBatch;
    private List<Rect>? _tableSelRects;
    private PathBuilder? _paintPathBuilder;
    private Dictionary<(string Text, Color Color, float Width, bool IsMono, TextAlign Align), TextLayout>? _labelLayoutCache;
    private TextEngine? _labelCacheEngine;

    private DrawingSurfaceElement? _element;
    private TextEngine? _lastTextEngine;
    private ImmutableArray<RichTextBlock> _laidOutBlocks;
    private float _layoutWidth = float.NaN;
    private float _totalHeight = MinSurfaceHeight;
    private int _styleVersion = 1;
    private bool _lastDark;
    private Color _lastAccent;

    // Focus, caret blink & pointer interaction state
    private bool _isFocused;
    private bool _caretVisible = true;
    private IDisposable? _blinkTimer;
    private float? _preferredCaretX;
    private bool _isDraggingSelection;
    private bool _isDraggingTableCellSelection;
    private RichTextPosition _dragAnchor;
    private int _hoveredBlockIndex = -1;
    private string? _copiedCodeBlockId;
    private long _copiedCodeUntilTick;

    // Click streak tracking for double-click (word) and triple-click (block)
    private long _lastClickTick;
    private Point _lastClickPoint;
    private int _clickCount;

    // Active table cell editing state (when editing inside a Table block)
    private TableCellCaret? _activeTableCell;

    // Active table column resize drag
    private (int BlockIndex, int BorderIndex, float StartX, float[] StartWidths)? _columnDrag;

    // IME preedit composition state
    private string _preedit = string.Empty;
    private int _preeditCaretOffset;

    public RichTextEditorSurface(RichTextEditor owner)
    {
        _owner = owner;
        _ime = new RichTextEditorTextInputClient(this);
    }

    public RichTextEditor Owner => _owner;
    public RichTextEditorEngine Engine => _owner.Engine;
    public DrawingSurfaceElement? Element => _element;
    public ITextInputClient TextInputClient => _ime;
    public bool IsFocused => _isFocused;
    public int HoveredBlockIndex => _hoveredBlockIndex;
    public TableCellCaret? ActiveTableCell => _activeTableCell;
    public float TotalHeight => _totalHeight;
    public string PreeditText => _preedit;
    public int PreeditCaretOffset => _preeditCaretOffset;

    public void AttachElement(DrawingSurfaceElement? el)
    {
        if (ReferenceEquals(_element, el)) return;
        _element = el;
        if (el is not null)
        {
            el.InvalidateLayout();
        }
    }

    public void ClearTableCellFocus()
    {
        if (_activeTableCell is not null)
        {
            _activeTableCell = null;
            InvalidatePaint();
        }
    }

    public void InvalidatePaint()
    {
        _element?.InvalidatePaint();
    }

    public void InvalidateLayout()
    {
        _layoutWidth = float.NaN;
        _element?.InvalidateLayout();
    }

    public void OnDocumentOrSelectionMutated(bool contentChanged)
    {
        _preferredCaretX = null;
        if (contentChanged)
        {
            // Keep active table cell clamped if still valid
            if (_activeTableCell is { } tc)
            {
                if (tc.BlockIndex < 0 || tc.BlockIndex >= Engine.Blocks.Length ||
                    Engine.Blocks[tc.BlockIndex].Kind != RichTextBlockKind.Table)
                {
                    _activeTableCell = null;
                }
                else
                {
                    var tbl = Engine.Blocks[tc.BlockIndex];
                    int r = Math.Clamp(tc.Row, 0, Math.Max(0, tbl.TableRows.Length - 1));
                    int c = Math.Clamp(tc.Col, 0, Math.Max(0, tbl.TableRows[r].Cells.Length - 1));
                    int maxLen = tbl.TableRows[r].Cells[c].PlainText.Length;
                    _activeTableCell = new TableCellCaret(tc.BlockIndex, r, c, Math.Clamp(tc.AnchorOffset, 0, maxLen), Math.Clamp(tc.FocusOffset, 0, maxLen));
                }
            }
            InvalidateLayout();
        }
        else
        {
            InvalidatePaint();
        }
        ResetCaretBlink();
    }

    public void HandleFocus()
    {
        _isFocused = true;
        ResetCaretBlink();
        InvalidatePaint();
    }

    public void HandleBlur()
    {
        _isFocused = false;
        StopBlinkTimer();
        _caretVisible = false;
        _isDraggingSelection = false;
        _isDraggingTableCellSelection = false;
        _columnDrag = null;
        InvalidatePaint();
    }

    public void Dispose()
    {
        StopBlinkTimer();
        StopHandleMotion();
        _cache.Clear();
        _views.Clear();
        foreach (var bmp in _decodedImages.Values)
        {
            bmp.Dispose();
        }
        _decodedImages.Clear();
    }

    internal void ResetCaretBlink()
    {
        _caretVisible = true;
        StopBlinkTimer();
        if (!_isFocused || _owner.ReadOnly)
        {
            return;
        }
        if (_element?.Root?.Clock is { } clock)
        {
            ScheduleNextBlink(clock);
        }
        InvalidatePaint();
    }

    private void ScheduleNextBlink(UIClock clock)
    {
        _blinkTimer?.Dispose();
        _blinkTimer = clock.Schedule(TimeSpan.FromMilliseconds(530), () =>
        {
            if (!_isFocused || _owner.ReadOnly || _element is null)
            {
                _blinkTimer = null;
                return;
            }
            _caretVisible = !_caretVisible;
            _element.InvalidatePaint();
            if (_element.Root?.Clock is { } nextClock)
            {
                ScheduleNextBlink(nextClock);
            }
        });
    }

    private void StopBlinkTimer()
    {
        _blinkTimer?.Dispose();
        _blinkTimer = null;
    }

    internal void SetComposition(string text, int caretOffset)
    {
        _preedit = text ?? string.Empty;
        _preeditCaretOffset = Math.Clamp(caretOffset, 0, _preedit.Length);
        InvalidateLayout();
        ResetCaretBlink();
    }

    internal void ClearComposition()
    {
        if (_preedit.Length == 0) return;
        _preedit = string.Empty;
        _preeditCaretOffset = 0;
        InvalidateLayout();
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Theme & Palette Helpers
     * -------------------------------------------------------------------------------------------------------- */

    private void SyncThemeVersion()
    {
        var state = ArcThemeManager.Peek();
        var tokens = ArcThemeManager.Tokens;
        bool isDark = state.Appearance == ArcAppearance.Dark;
        if (isDark != _lastDark || tokens.Accent != _lastAccent)
        {
            _lastDark = isDark;
            _lastAccent = tokens.Accent;
            _styleVersion++;
            _cache.Clear();
        }
    }

    internal static Color ResolveTextColor(string? spec, bool isDark, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(spec)) return fallback;
        string trimmed = spec.Trim();
        for (int i = 1; i < ColorPalette.Length; i++)
        {
            if (string.Equals(trimmed, ColorPalette[i].Name, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, ColorPalette[i].Hex, StringComparison.OrdinalIgnoreCase))
            {
                return isDark ? ColorPalette[i].DarkText : ColorPalette[i].LightText;
            }
        }
        return TryParseHexColor(trimmed, out var parsed) ? parsed : fallback;
    }

    internal static Color ResolveBackgroundColor(string? spec, bool isDark, Color defaultHighlight)
    {
        if (string.IsNullOrWhiteSpace(spec)) return defaultHighlight;
        string trimmed = spec.Trim();
        for (int i = 1; i < ColorPalette.Length; i++)
        {
            if (string.Equals(trimmed, ColorPalette[i].Name, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, ColorPalette[i].Hex, StringComparison.OrdinalIgnoreCase))
            {
                return isDark ? ColorPalette[i].DarkBg : ColorPalette[i].LightBg;
            }
        }
        return TryParseHexColor(trimmed, out var parsed) ? parsed : defaultHighlight;
    }

    internal static bool TryParseHexColor(string text, out Color color)
    {
        color = default;
        if (string.IsNullOrEmpty(text) || text[0] != '#') return false;
        ReadOnlySpan<char> hex = text.AsSpan(1);
        if (hex.Length == 6 &&
            byte.TryParse(hex[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r) &&
            byte.TryParse(hex[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g) &&
            byte.TryParse(hex[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b))
        {
            color = Color.FromRgba(r, g, b, 0xFF);
            return true;
        }
        if (hex.Length == 3 &&
            byte.TryParse(hex[..1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r3) &&
            byte.TryParse(hex[1..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g3) &&
            byte.TryParse(hex[2..3], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b3))
        {
            color = Color.FromRgba((byte)(r3 * 17), (byte)(g3 * 17), (byte)(b3 * 17), 0xFF);
            return true;
        }
        return false;
    }

    private static Color SyntaxColorOf(CodeBlockSyntaxKind kind, bool isDark, ArcDesignTokens tokens) => kind switch
    {
        CodeBlockSyntaxKind.Comment => isDark ? Color.FromRgba(0x8B, 0x94, 0x9E, 0xFF) : Color.FromRgba(0x6E, 0x77, 0x81, 0xFF),
        CodeBlockSyntaxKind.String => isDark ? Color.FromRgba(0xA5, 0xD6, 0xFF, 0xFF) : Color.FromRgba(0x0A, 0x30, 0x69, 0xFF),
        CodeBlockSyntaxKind.Number => isDark ? Color.FromRgba(0x79, 0xC0, 0xFF, 0xFF) : Color.FromRgba(0x05, 0x50, 0xAE, 0xFF),
        CodeBlockSyntaxKind.Keyword => isDark ? Color.FromRgba(0xFF, 0x7B, 0x72, 0xFF) : Color.FromRgba(0xCF, 0x22, 0x2E, 0xFF),
        CodeBlockSyntaxKind.Type => isDark ? Color.FromRgba(0xFF, 0xA6, 0x57, 0xFF) : Color.FromRgba(0x95, 0x38, 0x00, 0xFF),
        CodeBlockSyntaxKind.Function => isDark ? Color.FromRgba(0xD2, 0xA8, 0xFF, 0xFF) : Color.FromRgba(0x82, 0x50, 0xDF, 0xFF),
        CodeBlockSyntaxKind.Property => isDark ? Color.FromRgba(0x79, 0xC0, 0xFF, 0xFF) : Color.FromRgba(0x05, 0x50, 0xAE, 0xFF),
        CodeBlockSyntaxKind.Tag => isDark ? Color.FromRgba(0x7E, 0xE7, 0x87, 0xFF) : Color.FromRgba(0x11, 0x63, 0x29, 0xFF),
        CodeBlockSyntaxKind.Punctuation => tokens.TextSecondary,
        CodeBlockSyntaxKind.Inserted => tokens.Success,
        CodeBlockSyntaxKind.Deleted => tokens.Danger,
        _ => tokens.Foreground,
    };

    /* ----------------------------------------------------------------------------------------------------------
     * Layout Measurement & Caching
     * -------------------------------------------------------------------------------------------------------- */

    public Size Measure(DrawingSurfaceMeasureContext ctx)
    {
        float availW = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 120f
            ? ctx.AvailableWidth
            : 680f;
        EnsureLayout(ctx.TextEngine, availW);
        return new Size(availW, MathF.Max(MinSurfaceHeight, _totalHeight));
    }

    internal void EnsureLayout(TextEngine? textEngine, float surfaceWidth)
    {
        if (textEngine is null)
        {
            return;
        }
        _lastTextEngine = textEngine;
        SyncThemeVersion();

        var blocks = Engine.Blocks;
        bool widthChanged = float.IsNaN(_layoutWidth) || MathF.Abs(surfaceWidth - _layoutWidth) > 0.5f;
        bool sameBlocks = !_laidOutBlocks.IsDefault && _laidOutBlocks.Length == blocks.Length;
        if (sameBlocks)
        {
            for (int i = 0; i < blocks.Length; i++)
            {
                if (!ReferenceEquals(_laidOutBlocks[i], blocks[i]))
                {
                    sameBlocks = false;
                    break;
                }
            }
        }

        if (!widthChanged && sameBlocks && _views.Count == blocks.Length && _preedit.Length == 0)
        {
            bool anyStale = false;
            for (int i = 0; i < _views.Count; i++)
            {
                if (_views[i].StyleVersion != _styleVersion || !string.IsNullOrEmpty(_views[i].Preedit))
                {
                    anyStale = true;
                    break;
                }
            }
            if (!anyStale)
            {
                return;
            }
        }

        _layoutWidth = surfaceWidth;
        _laidOutBlocks = blocks;
        _views.Clear();

        float contentBaseWidth = MathF.Max(160f, surfaceWidth - SurfacePaddingLeft - SurfacePaddingRight);
        int caretBlockIdx = Math.Clamp(Engine.Selection.Focus.BlockIndex, 0, Math.Max(0, blocks.Length - 1));
        int caretOffset = Engine.Selection.Focus.Offset;

        var used = new HashSet<RichTextBlock>(ReferenceEqualityComparer.Instance);
        var orderedCounters = new Dictionary<int, int>();

        for (int i = 0; i < blocks.Length; i++)
        {
            var block = blocks[i];
            used.Add(block);

            if (block.Kind != RichTextBlockKind.OrderedListItem)
            {
                orderedCounters.Clear();
            }
            int orderedNum = 1;
            if (block.Kind == RichTextBlockKind.OrderedListItem)
            {
                int lvl = block.IndentLevel;
                var deeper = new List<int>();
                foreach (int key in orderedCounters.Keys)
                {
                    if (key > lvl) deeper.Add(key);
                }
                for (int d = 0; d < deeper.Count; d++) orderedCounters.Remove(deeper[d]);
                orderedNum = orderedCounters.TryGetValue(lvl, out int prev) ? prev + 1 : 1;
                orderedCounters[lvl] = orderedNum;
            }

            string? activePreedit = (_activeTableCell is null && _preedit.Length > 0 && i == caretBlockIdx) ? _preedit : null;

            BlockView view;
            if (activePreedit is null &&
                block.Kind != RichTextBlockKind.Table &&
                _cache.TryGetValue(block, out var cached) &&
                cached.StyleVersion == _styleVersion &&
                MathF.Abs(cached.LayoutWidth - contentBaseWidth) < 0.5f &&
                cached.OrderedNumber == orderedNum &&
                string.IsNullOrEmpty(cached.Preedit))
            {
                cached.Index = i;
                view = cached;
            }
            else
            {
                view = BuildBlockView(textEngine, block, i, contentBaseWidth, orderedNum, activePreedit, activePreedit is null ? 0 : caretOffset);
                if (activePreedit is null && block.Kind != RichTextBlockKind.Table)
                {
                    _cache[block] = view;
                }
            }

            _views.Add(view);
        }

        // Prune stale cached blocks
        if (_cache.Count > used.Count + 16)
        {
            var toRemove = new List<RichTextBlock>();
            foreach (var key in _cache.Keys)
            {
                if (!used.Contains(key)) toRemove.Add(key);
            }
            for (int r = 0; r < toRemove.Count; r++) _cache.Remove(toRemove[r]);
        }

        // Position blocks vertically with clean editorial rhythm
        float y = SurfacePaddingTop;
        for (int i = 0; i < _views.Count; i++)
        {
            var v = _views[i];
            if (i > 0)
            {
                y += BlockGap(_views[i - 1].Block, v.Block);
            }
            v.Top = y;

            // Update absolute hit rects
            if (v.Block.Kind == RichTextBlockKind.TaskListItem)
            {
                float indentPx = v.Block.IndentLevel * 24f;
                float checkX = SurfacePaddingLeft + indentPx + 2f;
                float firstLineH = v.Layout is { LineCount: > 0 } l ? l.GetLine(0).Height : 24f;
                float checkY = v.Top + MathF.Max(2f, (firstLineH - 16f) * 0.5f);
                v.TaskCheckRect = new Rect(checkX, checkY, 16f, 16f);
            }
            else if (v.Block.Kind == RichTextBlockKind.CodeBlock)
            {
                v.CodeLangRect = new Rect(SurfacePaddingLeft + 10f, v.Top + 4f, 128f, CodeHeaderHeight - 8f);
                v.CodeCopyRect = new Rect(SurfacePaddingLeft + contentBaseWidth - 76f, v.Top + 4f, 66f, CodeHeaderHeight - 8f);
            }

            y += v.Height;
        }

        _totalHeight = MathF.Max(MinSurfaceHeight, y + SurfacePaddingBottom);

        // Keep visible handle aligned if block heights shifted during typing/layout
        if (_handleVisibleTarget && _handleTargetBlock >= 0 && _handleTargetBlock < _views.Count)
        {
            var hv = _views[_handleTargetBlock];
            _handleYTarget = ComputeHandleAnchorY(hv);
            _bandTopTarget = hv.Top - 2f;
            _bandHeightTarget = hv.Height + 4f;
            if (!_handleMotionRunning)
            {
                _handleY = _handleYTarget;
                _bandTop = _bandTopTarget;
                _bandHeight = _bandHeightTarget;
                ApplyHandleStyleImmediate();
            }
        }
        else if (_handleVisibleTarget && _handleTargetBlock >= _views.Count)
        {
            _handleTargetBlock = _views.Count - 1;
            if (_handleTargetBlock < 0)
            {
                HideHandleNow();
            }
        }
    }

    private BlockView BuildBlockView(
        TextEngine textEngine,
        RichTextBlock block,
        int index,
        float contentBaseWidth,
        int orderedNumber,
        string? preedit,
        int preeditOffset)
    {
        var tokens = ArcThemeManager.Tokens;
        bool isDark = ArcThemeManager.Peek().Appearance == ArcAppearance.Dark;
        float indentPx = block.IndentLevel * 24f;

        if (block.Kind == RichTextBlockKind.HorizontalRule)
        {
            return new BlockView
            {
                Block = block,
                Index = index,
                LayoutWidth = contentBaseWidth,
                StyleVersion = _styleVersion,
                ContentX = SurfacePaddingLeft,
                ContentY = 0f,
                ContentWidth = contentBaseWidth,
                Height = 20f,
            };
        }

        if (block.Kind == RichTextBlockKind.Image)
        {
            float imgW = MathF.Min(contentBaseWidth, 460f);
            float imgH = 200f;
            if (!string.IsNullOrWhiteSpace(block.ImageSrc) && TryGetImageBitmap(block.ImageSrc, out var bmp) && bmp.Width > 0 && bmp.Height > 0)
            {
                float scale = MathF.Min(1f, MathF.Min(contentBaseWidth / bmp.Width, 320f / bmp.Height));
                imgW = MathF.Max(80f, bmp.Width * scale);
                imgH = MathF.Max(60f, bmp.Height * scale);
            }
            float captionH = !string.IsNullOrWhiteSpace(block.ImageAlt) ? 22f : 0f;
            return new BlockView
            {
                Block = block,
                Index = index,
                LayoutWidth = contentBaseWidth,
                StyleVersion = _styleVersion,
                ContentX = SurfacePaddingLeft,
                ContentY = 0f,
                ContentWidth = imgW,
                Height = imgH + captionH + 8f,
            };
        }

        if (block.Kind == RichTextBlockKind.Table)
        {
            return BuildTableBlockView(textEngine, block, index, contentBaseWidth, tokens, isDark);
        }

        if (block.Kind == RichTextBlockKind.CodeBlock)
        {
            return BuildCodeBlockView(textEngine, block, index, contentBaseWidth, preedit, preeditOffset, tokens, isDark);
        }

        // Textual block (Paragraph, Heading1/2/3, BlockQuote, Bullet/Ordered/Task list)
        float leftInset = indentPx;
        float rightInset = 0f;
        float topPad = 0f;
        float bottomPad = 0f;

        switch (block.Kind)
        {
            case RichTextBlockKind.BlockQuote:
                leftInset += 16f;
                rightInset += 10f;
                topPad = 6f;
                bottomPad = 6f;
                break;
            case RichTextBlockKind.BulletListItem:
            case RichTextBlockKind.TaskListItem:
                leftInset += 26f;
                break;
            case RichTextBlockKind.OrderedListItem:
                leftInset += 28f;
                break;
        }

        float textMaxW = MathF.Max(80f, contentBaseWidth - leftInset - rightInset);
        (float fontSize, FontWeight baseWeight, float lineHeightMult, float letterSpacing, Color baseColor) = block.Kind switch
        {
            RichTextBlockKind.Heading1 => (28f, FontWeight.Bold, 1.24f, -0.55f, tokens.Foreground),
            RichTextBlockKind.Heading2 => (21f, FontWeight.SemiBold, 1.30f, -0.35f, tokens.Foreground),
            RichTextBlockKind.Heading3 => (17f, FontWeight.SemiBold, 1.36f, -0.15f, tokens.Foreground),
            RichTextBlockKind.BlockQuote => (15f, FontWeight.Normal, 1.60f, -0.1f, tokens.TextSecondary),
            RichTextBlockKind.TaskListItem when block.IsChecked => (15f, FontWeight.Normal, 1.60f, -0.1f, tokens.TextMuted),
            _ => (15f, FontWeight.Normal, 1.60f, -0.1f, tokens.Foreground),
        };

        var align = block.Alignment switch
        {
            RichTextAlignment.Center => TextAlign.Center,
            RichTextAlignment.End => TextAlign.Right,
            _ => TextAlign.Start,
        };

        var baseStyle = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = baseWeight,
            FontStyle = block.Kind == RichTextBlockKind.BlockQuote ? FontStyle.Italic : FontStyle.Normal,
            Color = baseColor,
            LetterSpacing = letterSpacing,
            Decoration = block.Kind == RichTextBlockKind.TaskListItem && block.IsChecked
                ? TextDecorationLine.LineThrough
                : TextDecorationLine.None,
            LineHeight = LineHeight.Multiple(lineHeightMult),
        };

        var pStyle = new ParagraphStyle
        {
            TextStyle = baseStyle,
            TextAlign = align,
            WhiteSpace = WhiteSpace.PreWrap,
            OverflowWrap = OverflowWrap.BreakWord,
            LineHeight = LineHeight.Multiple(lineHeightMult),
        };

        var pb = new ParagraphBuilder(pStyle, textEngine);
        List<(int Start, int End)>? inlineCodeRanges = null;
        List<(int Start, int End, Color Bg)>? highlightRanges = null;

        Color defaultHighlight = isDark
            ? Color.FromRgba(0x42, 0x32, 0x0B, 0xD8)
            : Color.FromRgba(0xFE, 0xF0, 0x8A, 0xB8);

        int cursor = 0;
        bool preeditInjected = false;

        if (block.Runs.IsDefaultOrEmpty)
        {
            if (!string.IsNullOrEmpty(preedit))
            {
                AppendPreeditRun(pb, baseStyle, preedit, tokens.Accent);
                preeditInjected = true;
            }
        }
        else
        {
            for (int r = 0; r < block.Runs.Length; r++)
            {
                var run = block.Runs[r];
                int runStart = cursor;
                int runEnd = cursor + run.Text.Length;

                var runStyle = BuildRunTextStyle(run, baseStyle, tokens, isDark);

                if (!string.IsNullOrEmpty(preedit) && !preeditInjected && preeditOffset >= runStart && preeditOffset <= runEnd)
                {
                    int split = preeditOffset - runStart;
                    if (split > 0)
                    {
                        pb.PushStyle(runStyle);
                        pb.AddText(run.Text.AsSpan(0, split));
                        pb.Pop();
                    }
                    AppendPreeditRun(pb, runStyle, preedit, tokens.Accent);
                    preeditInjected = true;
                    if (split < run.Text.Length)
                    {
                        pb.PushStyle(runStyle);
                        pb.AddText(run.Text.AsSpan(split));
                        pb.Pop();
                    }
                }
                else
                {
                    pb.PushStyle(runStyle);
                    pb.AddText(run.Text);
                    pb.Pop();
                }

                // Track background pill ranges (in visual offset coordinates)
                int shift = preeditInjected && !string.IsNullOrEmpty(preedit) && runStart > preeditOffset ? preedit.Length : 0;
                int visualStart = runStart + shift;
                int visualEnd = visualStart + run.Text.Length + (preeditInjected && !string.IsNullOrEmpty(preedit) && preeditOffset >= runStart && preeditOffset <= runEnd ? preedit.Length : 0);

                if ((run.Marks & RichTextMarks.InlineCode) != 0)
                {
                    inlineCodeRanges ??= new List<(int, int)>();
                    inlineCodeRanges.Add((visualStart, visualEnd));
                }
                if ((run.Marks & RichTextMarks.Highlight) != 0 || !string.IsNullOrWhiteSpace(run.BackgroundColor))
                {
                    highlightRanges ??= new List<(int, int, Color)>();
                    Color bg = ResolveBackgroundColor(run.BackgroundColor, isDark, defaultHighlight);
                    highlightRanges.Add((visualStart, visualEnd, bg));
                }

                cursor = runEnd;
            }

            if (!string.IsNullOrEmpty(preedit) && !preeditInjected)
            {
                AppendPreeditRun(pb, baseStyle, preedit, tokens.Accent);
            }
        }

        var layout = pb.Build();
        layout.Layout(textMaxW);

        float minLineH = fontSize * lineHeightMult;
        float textH = MathF.Max(minLineH, layout.Height);

        return new BlockView
        {
            Block = block,
            Index = index,
            LayoutWidth = contentBaseWidth,
            StyleVersion = _styleVersion,
            ContentX = SurfacePaddingLeft + leftInset,
            ContentY = topPad,
            ContentWidth = textMaxW,
            Height = textH + topPad + bottomPad,
            Layout = layout,
            LayoutLength = pb.Length,
            InlineCodeRanges = inlineCodeRanges,
            HighlightRanges = highlightRanges,
            OrderedNumber = orderedNumber,
            Preedit = preedit,
            PreeditOffset = preeditOffset,
        };
    }

    private BlockView BuildCodeBlockView(
        TextEngine textEngine,
        RichTextBlock block,
        int index,
        float contentBaseWidth,
        string? preedit,
        int preeditOffset,
        ArcDesignTokens tokens,
        bool isDark)
    {
        if (!ArcHighlighting.IsEnabled)
        {
            ArcHighlighting.Enable();
        }

        float textMaxW = MathF.Max(100f, contentBaseWidth - CodePadX * 2f);
        var baseStyle = new TextStyle
        {
            FontFamilies = s_monoFonts,
            FontSize = 13f,
            FontWeight = FontWeight.Normal,
            Color = tokens.Foreground,
            LineHeight = LineHeight.Multiple(1.58f),
        };
        var pStyle = new ParagraphStyle
        {
            TextStyle = baseStyle,
            WhiteSpace = WhiteSpace.PreWrap,
            OverflowWrap = OverflowWrap.BreakWord,
            LineHeight = LineHeight.Multiple(1.58f),
        };

        string code = block.PlainText;
        string displayCode = !string.IsNullOrEmpty(preedit)
            ? code.Insert(Math.Clamp(preeditOffset, 0, code.Length), preedit)
            : code;

        var pb = new ParagraphBuilder(pStyle, textEngine);

        if (displayCode.Length > 0 && string.IsNullOrEmpty(preedit) && !string.IsNullOrWhiteSpace(block.Language) &&
            CodeBlockHighlighter.SupportsLanguage(block.Language))
        {
            try
            {
                using var session = CodeBlockHighlighter.CreateSession(block.Language);
                if (session is not null)
                {
                    var lineSpans = session.Update(displayCode);
                    int lineStart = 0;
                    for (int li = 0; li < lineSpans.Count; li++)
                    {
                        int nl = displayCode.IndexOf('\n', lineStart);
                        int lineEnd = nl >= 0 ? nl : displayCode.Length;
                        var spans = lineSpans[li];
                        int pos = lineStart;
                        for (int si = 0; si < spans.Length; si++)
                        {
                            var sp = spans[si];
                            int s0 = Math.Clamp(lineStart + sp.Start, pos, lineEnd);
                            int s1 = Math.Clamp(s0 + sp.Length, s0, lineEnd);
                            if (s0 > pos)
                            {
                                pb.AddText(displayCode.AsSpan(pos, s0 - pos));
                            }
                            if (s1 > s0)
                            {
                                var tokStyle = new TextStyle
                                {
                                    FontFamilies = s_monoFonts,
                                    FontSize = 13f,
                                    FontWeight = sp.Kind == CodeBlockSyntaxKind.Keyword ? FontWeight.Medium : FontWeight.Normal,
                                    FontStyle = sp.Kind == CodeBlockSyntaxKind.Comment ? FontStyle.Italic : FontStyle.Normal,
                                    Color = SyntaxColorOf(sp.Kind, isDark, tokens),
                                    LineHeight = LineHeight.Multiple(1.58f),
                                };
                                pb.PushStyle(tokStyle);
                                pb.AddText(displayCode.AsSpan(s0, s1 - s0));
                                pb.Pop();
                            }
                            pos = s1;
                        }
                        if (pos < lineEnd)
                        {
                            pb.AddText(displayCode.AsSpan(pos, lineEnd - pos));
                        }
                        if (nl >= 0)
                        {
                            pb.AddText("\n");
                            lineStart = nl + 1;
                        }
                        else
                        {
                            lineStart = displayCode.Length;
                        }
                    }
                }
                else
                {
                    pb.AddText(displayCode);
                }
            }
            catch
            {
                pb.Reset(pStyle);
                pb.AddText(displayCode);
            }
        }
        else if (!string.IsNullOrEmpty(preedit))
        {
            int split = Math.Clamp(preeditOffset, 0, code.Length);
            if (split > 0) pb.AddText(code.AsSpan(0, split));
            AppendPreeditRun(pb, baseStyle, preedit, tokens.Accent);
            if (split < code.Length) pb.AddText(code.AsSpan(split));
        }
        else if (displayCode.Length > 0)
        {
            pb.AddText(displayCode);
        }

        var layout = pb.Build();
        layout.Layout(textMaxW);

        float textH = MathF.Max(22f, layout.Height);
        return new BlockView
        {
            Block = block,
            Index = index,
            LayoutWidth = contentBaseWidth,
            StyleVersion = _styleVersion,
            ContentX = SurfacePaddingLeft + CodePadX,
            ContentY = CodeHeaderHeight + 8f,
            ContentWidth = textMaxW,
            Height = CodeHeaderHeight + 8f + textH + CodePadBottom,
            Layout = layout,
            LayoutLength = pb.Length,
            Preedit = preedit,
            PreeditOffset = preeditOffset,
        };
    }

    private BlockView BuildTableBlockView(
        TextEngine textEngine,
        RichTextBlock block,
        int index,
        float contentBaseWidth,
        ArcDesignTokens tokens,
        bool isDark)
    {
        var rows = block.TableRows;
        int rowCount = Math.Max(1, rows.Length);
        int colCount = Math.Max(1, rows[0].Cells.Length);

        float[] colWidths = ResolveTableColumnWidths(block.Id, colCount, contentBaseWidth);
        float[] colOffsets = new float[colCount + 1];
        for (int c = 0; c < colCount; c++)
        {
            colOffsets[c + 1] = colOffsets[c] + colWidths[c];
        }

        var cellLayouts = new TextLayout[rowCount, colCount];
        var cellLayoutLengths = new int[rowCount, colCount];
        float[] rowHeights = new float[rowCount];
        float[] rowTops = new float[rowCount + 1];

        for (int r = 0; r < rowCount; r++)
        {
            var row = rows[r];
            float maxCellH = 34f;
            for (int c = 0; c < colCount; c++)
            {
                var cell = c < row.Cells.Length ? row.Cells[c] : RichTextTableCell.Empty(row.IsHeader);
                float cellInnerW = MathF.Max(28f, colWidths[c] - TableCellPadX * 2f);
                var align = cell.Alignment switch
                {
                    RichTextAlignment.Center => TextAlign.Center,
                    RichTextAlignment.End => TextAlign.Right,
                    _ => TextAlign.Start,
                };
                var baseStyle = new TextStyle
                {
                    FontFamilies = s_bodyFonts,
                    FontSize = 13.5f,
                    FontWeight = row.IsHeader ? FontWeight.SemiBold : FontWeight.Normal,
                    Color = tokens.Foreground,
                    LineHeight = LineHeight.Multiple(1.45f),
                };
                var pStyle = new ParagraphStyle
                {
                    TextStyle = baseStyle,
                    TextAlign = align,
                    WhiteSpace = WhiteSpace.PreWrap,
                    OverflowWrap = OverflowWrap.BreakWord,
                    LineHeight = LineHeight.Multiple(1.45f),
                };

                var pb = new ParagraphBuilder(pStyle, textEngine);
                bool hasPreedit = _activeTableCell is { } tc && tc.BlockIndex == index && tc.Row == r && tc.Col == c && _preedit.Length > 0;
                string txt = cell.PlainText;
                if (hasPreedit)
                {
                    int split = Math.Clamp(_activeTableCell!.Value.FocusOffset, 0, txt.Length);
                    if (split > 0) pb.AddText(txt.AsSpan(0, split));
                    AppendPreeditRun(pb, baseStyle, _preedit, tokens.Accent);
                    if (split < txt.Length) pb.AddText(txt.AsSpan(split));
                }
                else if (!cell.Runs.IsDefaultOrEmpty)
                {
                    for (int ri = 0; ri < cell.Runs.Length; ri++)
                    {
                        var run = cell.Runs[ri];
                        pb.PushStyle(BuildRunTextStyle(run, baseStyle, tokens, isDark));
                        pb.AddText(run.Text);
                        pb.Pop();
                    }
                }

                var layout = pb.Build();
                layout.Layout(cellInnerW);
                cellLayouts[r, c] = layout;
                cellLayoutLengths[r, c] = pb.Length;
                maxCellH = MathF.Max(maxCellH, layout.Height + TableCellPadY * 2f);
            }
            rowHeights[r] = maxCellH;
        }

        float totalH = 0f;
        for (int r = 0; r < rowCount; r++)
        {
            rowTops[r] = totalH;
            totalH += rowHeights[r];
        }
        rowTops[rowCount] = totalH;

        return new BlockView
        {
            Block = block,
            Index = index,
            LayoutWidth = contentBaseWidth,
            StyleVersion = _styleVersion,
            ContentX = SurfacePaddingLeft,
            ContentY = 0f,
            ContentWidth = colOffsets[colCount],
            Height = totalH + 4f,
            Table = new TableLayoutData
            {
                ColumnWidths = colWidths,
                ColumnOffsets = colOffsets,
                RowHeights = rowHeights,
                RowTops = rowTops,
                CellLayouts = cellLayouts,
                CellLayoutLengths = cellLayoutLengths,
            },
        };
    }

    private float[] ResolveTableColumnWidths(string blockId, int colCount, float totalWidth)
    {
        var widths = new float[colCount];
        if (_customTableColumnRatios.TryGetValue(blockId, out var ratios) && ratios.Length == colCount)
        {
            float sum = 0f;
            for (int c = 0; c < colCount; c++) sum += MathF.Max(0.05f, ratios[c]);
            for (int c = 0; c < colCount; c++)
            {
                widths[c] = MathF.Max(MinColumnWidth, totalWidth * (MathF.Max(0.05f, ratios[c]) / sum));
            }
            // Normalize to exact totalWidth
            float actualSum = 0f;
            for (int c = 0; c < colCount; c++) actualSum += widths[c];
            if (actualSum > 0f)
            {
                float scale = totalWidth / actualSum;
                for (int c = 0; c < colCount; c++) widths[c] *= scale;
            }
            return widths;
        }

        float even = totalWidth / colCount;
        for (int c = 0; c < colCount; c++) widths[c] = even;
        return widths;
    }

    private static TextStyle BuildRunTextStyle(RichTextRun run, TextStyle baseStyle, ArcDesignTokens tokens, bool isDark)
    {
        var marks = run.Marks;
        bool isBold = (marks & RichTextMarks.Bold) != 0;
        bool isItalic = (marks & RichTextMarks.Italic) != 0;
        bool isUnderline = (marks & RichTextMarks.Underline) != 0;
        bool isStrike = (marks & RichTextMarks.Strikethrough) != 0;
        bool isCode = (marks & RichTextMarks.InlineCode) != 0;
        bool isSup = (marks & RichTextMarks.Superscript) != 0;
        bool isSub = (marks & RichTextMarks.Subscript) != 0;
        bool hasLink = !string.IsNullOrWhiteSpace(run.LinkUrl);

        var deco = baseStyle.Decoration;
        if (isUnderline || hasLink) deco |= TextDecorationLine.Underline;
        if (isStrike) deco |= TextDecorationLine.LineThrough;

        float fontSize = baseStyle.FontSize;
        float baselineShift = baseStyle.BaselineShift;
        if (isCode)
        {
            fontSize = MathF.Max(11f, fontSize * 0.88f);
        }
        if (isSup)
        {
            fontSize = MathF.Max(10f, fontSize * 0.74f);
            baselineShift = baseStyle.FontSize * 0.34f;
        }
        else if (isSub)
        {
            fontSize = MathF.Max(10f, fontSize * 0.74f);
            baselineShift = -baseStyle.FontSize * 0.16f;
        }

        Color fg = baseStyle.Color;
        if (hasLink) fg = tokens.AccentStrong;
        if (!string.IsNullOrWhiteSpace(run.TextColor)) fg = ResolveTextColor(run.TextColor, isDark, fg);

        return new TextStyle
        {
            FontFamilies = isCode ? s_monoFonts : baseStyle.FontFamilies,
            FontSize = fontSize,
            FontWeight = isBold ? FontWeight.Bold : baseStyle.FontWeight,
            FontStyle = isItalic ? FontStyle.Italic : baseStyle.FontStyle,
            Color = fg,
            Decoration = deco,
            DecorationColor = hasLink ? tokens.AccentStrong : null,
            BaselineShift = baselineShift,
            LetterSpacing = isCode ? 0f : baseStyle.LetterSpacing,
            LineHeight = baseStyle.LineHeight,
        };
    }

    private static void AppendPreeditRun(ParagraphBuilder pb, TextStyle baseStyle, string preedit, Color accent)
    {
        var style = new TextStyle
        {
            FontFamilies = baseStyle.FontFamilies,
            FontSize = baseStyle.FontSize,
            FontWeight = baseStyle.FontWeight,
            FontStyle = baseStyle.FontStyle,
            Color = baseStyle.Color,
            Decoration = TextDecorationLine.Underline,
            DecorationColor = accent,
            LineHeight = baseStyle.LineHeight,
        };
        pb.PushStyle(style);
        pb.AddText(preedit);
        pb.Pop();
    }

    private static float BlockGap(RichTextBlock prev, RichTextBlock next)
    {
        if (next.Kind == RichTextBlockKind.Heading1) return 18f;
        if (next.Kind == RichTextBlockKind.Heading2) return 15f;
        if (next.Kind == RichTextBlockKind.Heading3) return 12f;
        if (prev.IsListItem && next.IsListItem && prev.Kind == next.Kind) return 4f;
        if (prev.Kind == RichTextBlockKind.Table || next.Kind == RichTextBlockKind.Table) return 14f;
        if (prev.Kind == RichTextBlockKind.CodeBlock || next.Kind == RichTextBlockKind.CodeBlock) return 12f;
        if (prev.Kind == RichTextBlockKind.BlockQuote || next.Kind == RichTextBlockKind.BlockQuote) return 10f;
        return 8f;
    }

    private bool TryGetImageBitmap(string src, out Bitmap bitmap)
    {
        if (_decodedImages.TryGetValue(src, out bitmap!))
        {
            return true;
        }
        if (src.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
        {
            int comma = src.IndexOf(',');
            if (comma > 0 && src.AsSpan(0, comma).Contains(";base64", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    byte[] bytes = Convert.FromBase64String(src[(comma + 1)..]);
                    var decoded = AwAUI.Imaging.ImageDecoder.Decode(bytes);
                    if (decoded is not null)
                    {
                        _decodedImages[src] = decoded;
                        bitmap = decoded;
                        return true;
                    }
                }
                catch
                {
                    // Fallback to placeholder card
                }
            }
        }
        bitmap = null!;
        return false;
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Coordinate & Anchor Queries for Caret, Floating Toolbar, Slash Menu, Block Handle & Popovers
     * -------------------------------------------------------------------------------------------------------- */

    public Rect GetCaretLocalRect()
    {
        if (_activeTableCell is { } tc && tc.BlockIndex >= 0 && tc.BlockIndex < _views.Count)
        {
            var tv = _views[tc.BlockIndex];
            if (tv.Table is { } tbl && tc.Row < tbl.RowHeights.Length && tc.Col < tbl.ColumnWidths.Length)
            {
                var cellLayout = tbl.CellLayouts[tc.Row, tc.Col];
                int cellLen = tbl.CellLayoutLengths[tc.Row, tc.Col];
                int off = tc.FocusOffset + (_preedit.Length > 0 ? _preeditCaretOffset : 0);
                var c = cellLayout.GetCaretRect(new TextPosition(Math.Clamp(off, 0, cellLen)));
                float x = tv.ContentX + tbl.ColumnOffsets[tc.Col] + TableCellPadX + c.X;
                float y = tv.Top + tbl.RowTops[tc.Row] + TableCellPadY + c.Y;
                return new Rect(x, y, 2f, MathF.Max(16f, c.Height));
            }
        }

        if (_views.Count == 0)
        {
            return new Rect(SurfacePaddingLeft, SurfacePaddingTop, 2f, 22f);
        }

        var focus = Engine.Selection.Focus;
        int idx = Math.Clamp(focus.BlockIndex, 0, _views.Count - 1);
        var view = _views[idx];
        if (view.Layout is null)
        {
            return new Rect(view.ContentX, view.Top + 2f, 2f, MathF.Max(18f, view.Height - 4f));
        }

        int visualOff = Math.Clamp(focus.Offset + (_preedit.Length > 0 ? _preeditCaretOffset : 0), 0, view.LayoutLength);
        var caret = view.Layout.GetCaretRect(new TextPosition(visualOff));
        return new Rect(view.ContentX + caret.X, view.Top + view.ContentY + caret.Y, 2f, MathF.Max(16f, caret.Height));
    }

    public Rect GetImeCaretWindowRect()
    {
        var local = GetCaretLocalRect();
        if (_element is null) return local;
        var origin = _element.GetBoundingClientRect();
        return new Rect(origin.X + local.X, origin.Y + local.Y, local.Width, local.Height);
    }

    public bool TryGetSelectionAnchorRect(out Rect anchor)
    {
        anchor = default;
        if (_activeTableCell is not null || Engine.Selection.IsCollapsed || _views.Count == 0)
        {
            return false;
        }

        var sel = Engine.Selection;
        int bIdx = Math.Clamp(sel.Start.BlockIndex, 0, _views.Count - 1);
        var view = _views[bIdx];
        if (view.Layout is null || view.Block.Kind == RichTextBlockKind.CodeBlock)
        {
            return false;
        }

        int s0 = Math.Clamp(sel.Start.Offset, 0, view.LayoutLength);
        int s1 = sel.End.BlockIndex == bIdx ? Math.Clamp(sel.End.Offset, s0, view.LayoutLength) : view.LayoutLength;
        if (s1 <= s0) return false;

        var rects = new List<Rect>(4);
        view.Layout.GetSelectionRects(new TextRange(s0, s1), rects);
        if (rects.Count == 0) return false;

        var first = rects[0];
        anchor = new Rect(view.ContentX + first.X, view.Top + view.ContentY + first.Y, first.Width, first.Height);
        return true;
    }

    public bool TryGetBlockBounds(int blockIndex, out Rect bounds)
    {
        if (blockIndex >= 0 && blockIndex < _views.Count)
        {
            var v = _views[blockIndex];
            bounds = new Rect(SurfacePaddingLeft, v.Top, MathF.Max(100f, _layoutWidth - SurfacePaddingLeft - SurfacePaddingRight), v.Height);
            return true;
        }
        bounds = default;
        return false;
    }

    public bool TryGetCodeLangRect(int blockIndex, out Rect rect)
    {
        if (blockIndex >= 0 && blockIndex < _views.Count && _views[blockIndex].Block.Kind == RichTextBlockKind.CodeBlock)
        {
            rect = _views[blockIndex].CodeLangRect;
            return true;
        }
        rect = default;
        return false;
    }

    public bool TryGetActiveTableRect(out int blockIndex, out Rect rect)
    {
        if (_activeTableCell is { } tc && tc.BlockIndex >= 0 && tc.BlockIndex < _views.Count && _views[tc.BlockIndex].Table is not null)
        {
            var v = _views[tc.BlockIndex];
            blockIndex = tc.BlockIndex;
            rect = new Rect(v.ContentX, v.Top, v.ContentWidth, v.Height);
            return true;
        }
        blockIndex = -1;
        rect = default;
        return false;
    }

    internal bool TryGetTableCellLocalRect(int blockIndex, int row, int col, out Rect rect)
    {
        if (blockIndex >= 0 && blockIndex < _views.Count && _views[blockIndex].Table is { } tbl &&
            row >= 0 && row < tbl.RowHeights.Length && col >= 0 && col < tbl.ColumnWidths.Length)
        {
            var v = _views[blockIndex];
            rect = new Rect(
                v.ContentX + tbl.ColumnOffsets[col],
                v.Top + tbl.RowTops[row],
                tbl.ColumnWidths[col],
                tbl.RowHeights[row]);
            return true;
        }
        rect = default;
        return false;
    }
}
