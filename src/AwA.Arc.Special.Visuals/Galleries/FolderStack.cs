using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One file card inside a <see cref="FolderStack"/>.</summary>
public sealed class FolderStackItem
{
    /// <summary>Optional stable identifier for the file.</summary>
    public string Id { get; set; } = "";

    /// <summary>Short file name or title shown under the fly-out preview and announced by assistive technology.</summary>
    public string Title { get; set; } = "";

    /// <summary>Optional secondary caption or metadata (preserved for backwards compatibility).</summary>
    public string? Caption { get; set; }

    /// <summary>Accessible description of the image, also used as fallback caption when <see cref="Title"/> is empty.</summary>
    public string? Alt { get; set; }

    /// <summary>Optional bitmap displayed on the card with UniformToFill cropping.</summary>
    public Bitmap? Image { get; set; }

    /// <summary>Optional custom vector painter for procedural card artwork.</summary>
    public Action<DrawingContext, Rect>? Painter { get; set; }

    /// <summary>Optional built-in ArcGallery landscape scene index (0–11) rendered natively in vector space.</summary>
    public int? SceneIndex { get; set; }

    /// <summary>Optional accent tint for the built-in OKLab placeholder artwork when no image/scene is supplied.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Whether the file card can be focused, hovered for lift, and opened in preview (default true).</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Whether the file is counted and eligible to be fanned from the folder (default true).</summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>Display label used for the preview caption and accessible name.</summary>
    internal string DisplayTitle(int fallbackIndex)
    {
        if (!string.IsNullOrWhiteSpace(Title))
        {
            return Title;
        }
        if (!string.IsNullOrWhiteSpace(Alt))
        {
            return Alt!;
        }
        if (!string.IsNullOrWhiteSpace(Id))
        {
            return Id;
        }
        return $"File {fallbackIndex + 1}";
    }

    /// <summary>Deterministic hash seed used for placeholder artwork when <see cref="Image"/> and <see cref="SceneIndex"/> are omitted.</summary>
    internal int StableSeed(int fallbackIndex)
    {
        string? key = !string.IsNullOrEmpty(Id) ? Id : !string.IsNullOrEmpty(Title) ? Title : Alt;
        if (!string.IsNullOrEmpty(key))
        {
            unchecked
            {
                int hash = (int)2166136261;
                foreach (char c in key)
                {
                    hash = (hash ^ c) * 16777619;
                }
                return hash & 0x7fffffff;
            }
        }
        unchecked
        {
            uint x = (uint)(fallbackIndex + 1) * 2654435761u;
            x ^= x >> 16;
            x *= 2246822519u;
            x ^= x >> 13;
            return (int)(x & 0x7fffffff);
        }
    }
}

/// <summary>
/// A tactile folder with photos peeking over its frosted glass rim. Hovering or clicking swings the front flap open
/// in 3D perspective while files fan out into an arc like a hand of cards; hovering or focusing a card lifts it and
/// nudges its neighbours apart; clicking a card flies it to the centre into a blurred preview while the remaining
/// cards tuck back into the folder.
/// All per-frame spring physics and 3D flap perspective paint directly on a <see cref="DrawingSurface"/> with zero
/// per-frame DOM rebuilds.
/// </summary>
public sealed partial class FolderStack : Component
{
    private readonly record struct LabelCacheKey(string Text, int WidthDeci, int SizeDeci, FontWeight Weight, uint ColorArgb);

    private static readonly ConditionalWeakTable<TextEngine, ConcurrentDictionary<LabelCacheKey, TextLayout>> s_labelCaches = new();
    private static readonly Filter s_flapBlurFilter = CreateBackdropBlurFilter((float)FolderStackGeometry.FlapBlurRadius, saturate: 1.15f);
    private static readonly Filter s_scrimBlurFilter = CreateBackdropBlurFilter((float)FolderStackGeometry.ScrimBlurRadius, saturate: 1.0f);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _triggerRef = new();
    private readonly Ref<Element> _previewChromeRef = new();
    private readonly Ref<Element> _closeButtonRef = new();

    // Discrete caption update only when SelectedItem changes (never mutated during animation ticks).
    private readonly State<string> _previewCaption = new("");

    private readonly List<FolderStackItem> _visibleItems = new();
    private readonly List<FolderStackItem> _fannedItems = new();

    private FolderStackMotion.CardMotionSlot[] _cardMotion = new FolderStackMotion.CardMotionSlot[8];
    private FolderStackMotion.ScalarSpring _backScaleY;
    private FolderStackMotion.ScalarSpring _flapRotateX;
    private FolderStackMotion.ScalarTween _scrimOpacity;
    private FolderStackMotion.ScalarTween _chromeOpacity;

    private bool _initialized;
    private bool _isOpen;
    private bool? _lastControlledOpen;
    private FolderStackItem? _selectedItem;
    private FolderStackItem? _lastControlledSelected;
    private bool _hasControlledSelected;

    private int _activeIndex = -1;
    private int _focusedCardIndex = -1;
    private bool _focusVisible;
    private int _previewIndex = -1;
    private int _returningPreviewIndex = -1;
    private bool _pinnedByClick;
    private bool _suppressHoverUntilLeave;
    private bool _cardConsumedDown;

    private Size _stageSize = new((float)FolderStackGeometry.DefaultStageWidth, (float)FolderStackGeometry.DefaultStageHeight);
    private Rect _renderedStageRect;
    private bool _motionInitialized;
    private bool _isMotionRunning;
    private IDisposable? _animTimer;

    private Bitmap? _restBitmap;
    private IDisposable? _restTimer;
    private UIRoot? _waitingForView;
    private (float Width, float Height, float Scale) _restSize;

    /// <summary>Files inside the folder; defaults to the seven official ArcGallery Moodboard files when null or empty.</summary>
    public IReadOnlyList<FolderStackItem>? Items { get; set; }

    /// <summary>Folder name displayed under the folder and used for its accessible name (default "Folder").</summary>
    public string Label { get; set; } = "Folder";

    /// <summary>Format string for the total file count shown under the folder (default "{0} files").</summary>
    public string CountFormat { get; set; } = "{0} files";

    /// <summary>Accessible name format for each file card; {0} is the file title (default "Preview {0}").</summary>
    public string PreviewLabelFormat { get; set; } = "Preview {0}";

    /// <summary>Accessible label for the preview close button (default "Close preview").</summary>
    public string CloseLabel { get; set; } = "Close preview";

    /// <summary>Controlled open state; when null, the folder manages open/close internally starting from <see cref="DefaultIsOpen"/>.</summary>
    public bool? IsOpen { get; set; }

    /// <summary>Initial open state when uncontrolled (default false).</summary>
    public bool DefaultIsOpen { get; set; }

    /// <summary>
    /// Whether hovering a mouse pointer over the folder opens it and leaving the stage closes it, unless pinned open by
    /// a click (default true). Touch and keyboard always toggle via click/activation.
    /// </summary>
    public bool OpenOnHover { get; set; } = true;

    /// <summary>Maximum number of visible files fanned at once (default 5; clamped to 1–12). The label counts all visible files.</summary>
    public int MaxVisible { get; set; } = 5;

    /// <summary>Controlled file currently open in the fly-out preview, or null when unmanaged/closed.</summary>
    public FolderStackItem? SelectedItem { get; set; }

    /// <summary>Fixed height of the folder stack stage in px (default 400).</summary>
    public float StageHeight { get; set; } = (float)FolderStackGeometry.DefaultStageHeight;

    /// <summary>Optional solid background for the stage. The default leaves the surrounding surface visible.</summary>
    public Color? StageBackground { get; set; }

    /// <summary>When true, disables backdrop blur on the front flap and preview scrim and renders opaque surfaces.</summary>
    public bool ReduceTransparency { get; set; }

    /// <summary>Raised whenever the open state changes (by hover, click, keyboard or code).</summary>
    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>Raised whenever the previewed file changes (old item, new item).</summary>
    public Action<FolderStackItem?, FolderStackItem?>? OnSelectionChanged { get; set; }

    /// <summary>Raised when the user activates an enabled file card via click, tap, Enter or Space.</summary>
    public Action<FolderStackItem, int>? OnItemInvoked { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current open state (for callers and tests).</summary>
    public bool CurrentIsOpen => _isOpen;

    /// <summary>Currently previewed file, or null.</summary>
    public FolderStackItem? CurrentSelectedItem => _selectedItem;

    /// <summary>Visible items currently counted by the folder label.</summary>
    internal IReadOnlyList<FolderStackItem> VisibleItems => _visibleItems;

    /// <summary>Visible items currently fanned in the hand (at most <see cref="MaxVisible"/>).</summary>
    internal IReadOnlyList<FolderStackItem> FannedItems => _fannedItems;

    /// <summary>Currently hovered or keyboard-focused card index, or -1.</summary>
    internal int ActiveCardIndex => _activeIndex;

    /// <summary>Index of the currently previewed card in <see cref="FannedItems"/>, or -1.</summary>
    internal int PreviewCardIndex => _previewIndex;

    /// <summary>True while any spring or tween is actively running.</summary>
    internal bool IsMotionActive => _isMotionRunning;

    /// <summary>Current animated flap tilt angle in degrees (0 closed, -34 open).</summary>
    internal double CurrentFlapAngle => _flapRotateX.Value;

    /// <summary>Current animated back plate vertical scale (1 closed, 1.04 open).</summary>
    internal double CurrentBackScaleY => _backScaleY.Value;

    /// <summary>Current animated preview scrim opacity (0..1).</summary>
    internal double CurrentScrimOpacity => _scrimOpacity.Value;

    /// <summary>Current animated preview chrome opacity (0..1).</summary>
    internal double CurrentChromeOpacity => _chromeOpacity.Value;

    /// <summary>Current animated pose of card <paramref name="index"/>.</summary>
    internal FolderCardPose CurrentCardPose(int index)
    {
        if ((uint)index >= (uint)_cardMotion.Length)
        {
            return default;
        }
        ref readonly var slot = ref _cardMotion[index];
        return new FolderCardPose(slot.X, slot.Y, slot.Rot, slot.Scale);
    }

    /// <summary>Advances the motion engine deterministically in tests.</summary>
    internal bool StepMotionForTest(double deltaSeconds) => OnMotionTick(deltaSeconds);

    /// <summary>Opens the folder and pins it open until closed.</summary>
    public void Open()
    {
        _pinnedByClick = true;
        SetOpenInternal(true, notify: true);
    }

    /// <summary>Closes any active preview and tucks all files back into the folder.</summary>
    public void Close()
    {
        if (_selectedItem is not null || _previewIndex >= 0)
        {
            ClosePreviewInternal(restoreFocus: false);
        }
        _pinnedByClick = false;
        SetOpenInternal(false, notify: true);
    }

    /// <summary>Toggles the folder between open and closed.</summary>
    public void Toggle()
    {
        if (_isOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>Opens <paramref name="item"/> in the fly-out preview (opening the folder first if needed).</summary>
    public void OpenPreview(FolderStackItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!item.IsEnabled || !item.IsVisible)
        {
            return;
        }
        int idx = _fannedItems.IndexOf(item);
        if (idx < 0)
        {
            return;
        }
        if (!_isOpen)
        {
            _pinnedByClick = true;
            SetOpenInternal(true, notify: true);
        }
        SetSelectedItemInternal(item, idx, notify: true);
    }

    /// <summary>Closes the fly-out preview if one is open.</summary>
    public void ClosePreview() => ClosePreviewInternal(restoreFocus: false);

    protected override void OnUnmount()
    {
        ClearRestSurface();
        StopMotionLoop();
    }

    private float EffectiveStageHeight =>
        float.IsFinite(StageHeight) && StageHeight >= 220f ? StageHeight : (float)FolderStackGeometry.DefaultStageHeight;

    private int EffectiveMaxVisible => Math.Clamp(MaxVisible, 1, 12);

    protected override Node Build()
    {
        // Parameters, item content and theme can all change on a rebuild.
        ClearRestSurface();
        // Subscribe to theme tokens so appearance/accent switches trigger repaint.
        _ = ArcThemeManager.Tokens;

        float stageH = EffectiveStageHeight;
        SyncItems();

        if (!_initialized)
        {
            _initialized = true;
            _isOpen = IsOpen ?? DefaultIsOpen;
            _lastControlledOpen = IsOpen;
            _pinnedByClick = _isOpen;
            _stageSize = new Size(_stageSize.Width > 0f ? _stageSize.Width : (float)FolderStackGeometry.DefaultStageWidth, stageH);

            if (SelectedItem is { } initialSel && initialSel.IsVisible && initialSel.IsEnabled)
            {
                int idx = _fannedItems.IndexOf(initialSel);
                if (idx >= 0)
                {
                    _isOpen = true;
                    _pinnedByClick = true;
                    _selectedItem = initialSel;
                    _previewIndex = idx;
                }
            }
            _lastControlledSelected = SelectedItem;
            _hasControlledSelected = SelectedItem is not null;

            UpdateMotionTargets(MotionTrigger.Layout, immediate: true);
        }
        else
        {
            if (MathF.Abs(_stageSize.Height - stageH) > 0.25f)
            {
                _stageSize = new Size(_stageSize.Width, stageH);
                UpdateMotionTargets(MotionTrigger.Layout, immediate: true);
            }

            if (IsOpen.HasValue && _lastControlledOpen != IsOpen)
            {
                _lastControlledOpen = IsOpen;
                SetOpenInternal(IsOpen.Value, notify: false);
            }
            else if (!IsOpen.HasValue)
            {
                _lastControlledOpen = null;
            }

            if (SelectedItem is not null || _hasControlledSelected)
            {
                if (!ReferenceEquals(_lastControlledSelected, SelectedItem))
                {
                    _lastControlledSelected = SelectedItem;
                    _hasControlledSelected = SelectedItem is not null;
                    if (SelectedItem is { } next && next.IsVisible && next.IsEnabled)
                    {
                        int idx = _fannedItems.IndexOf(next);
                        if (idx >= 0)
                        {
                            if (!_isOpen)
                            {
                                _isOpen = true;
                                _pinnedByClick = true;
                            }
                            SetSelectedItemInternal(next, idx, notify: false);
                        }
                    }
                    else if (_selectedItem is not null)
                    {
                        SetSelectedItemInternal(null, -1, notify: false);
                    }
                }
            }

            EnsureMotionSlotsSynced();
        }

        double anchorY = FolderStackGeometry.AnchorY(stageH);
        double triggerTop = anchorY + FolderStackGeometry.TriggerTopOffset;
        double previewScale = FolderStackGeometry.PreviewScale(_stageSize.Width, stageH);
        double titleTop = Math.Max(0.0, FolderStackGeometry.PreviewTitleTop(stageH, previewScale));

        string label = Label ?? string.Empty;
        string countText = FormatCount(_visibleItems.Count);
        string triggerAccessibleName = string.IsNullOrWhiteSpace(label) ? countText : $"{label}, {countText}";

        var surface = new DrawingSurface(PaintStageSurface)
        {
            Ref = _surfaceRef,
            AlwaysRepaint = false,
            Measure = mc =>
            {
                float avail = mc.AvailableWidth;
                float measuredW = float.IsPositiveInfinity(avail)
                    ? (float)FolderStackGeometry.DefaultStageWidth
                    : avail > 0f
                        ? avail
                        : (float)FolderStackGeometry.DefaultStageWidth;
                return new Size(measuredW, stageH);
            },
            Class = "block w-full h-full pointer-events-none",
        };

        var trigger = new UIButton
        {
            Ref = _triggerRef,
            Style = FormattableString.Invariant(
                $"left: 50%; margin-left: -{FolderStackGeometry.TriggerWidth * 0.5:0.##}px; top: {triggerTop:0.##}px; width: {FolderStackGeometry.TriggerWidth:0.##}px; height: {FolderStackGeometry.TriggerHeight:0.##}px; pointer-events: {(_previewIndex >= 0 ? "none" : "auto")};"),
            Class = "absolute rounded-[18px] bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            OnPointerEnter = e => OnTriggerPointerEntered(e.PointerType),
            OnPointerDown = e =>
            {
                if (_previewIndex < 0)
                {
                    e.StopPropagation();
                }
            },
            OnClick = _ =>
            {
                if (_cardConsumedDown)
                {
                    _cardConsumedDown = false;
                    return;
                }
                if (_previewIndex >= 0)
                {
                    return;
                }
                OnTriggerActivated(byPointer: true);
            },
            OnKeyDown = e => HandleTriggerKeyDown(e),
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["aria-expanded"] = _isOpen ? "true" : "false";
        trigger.Attributes["aria-label"] = triggerAccessibleName;
        trigger.Attributes["data-slot"] = "arc-folder-stack-trigger";

        double chromeOp = _chromeOpacity.Value;
        bool chromeActive = chromeOp > 0.001 && _previewIndex >= 0;
        string activeCaption = _previewIndex >= 0 && _previewIndex < _fannedItems.Count
            ? _fannedItems[_previewIndex].DisplayTitle(_previewIndex)
            : _previewCaption.Value;

        var previewTitle = new UIText(activeCaption)
        {
            Style = FormattableString.Invariant($"top: {titleTop:0.##}px; left: 16px; right: 16px;"),
            Class = "absolute text-center text-sm font-medium text-foreground truncate pointer-events-none",
        };
        previewTitle.Attributes["data-slot"] = "arc-folder-stack-preview-title";

        var closeBtn = new UIButton
        {
            Ref = _closeButtonRef,
            Style = FormattableString.Invariant($"top: 12px; right: 12px; pointer-events: {(chromeActive ? "auto" : "none")};"),
            Class = "absolute flex size-8 items-center justify-center rounded-full border border-border-subtle bg-surface-raised/85 text-secondary hover:bg-surface-muted hover:text-foreground shadow-sm transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnPointerDown = e => e.StopPropagation(),
            OnClick = _ => ClosePreviewInternal(restoreFocus: true),
            Children = [ArcSpecialParts.Glyph(ArcIcons.X, "size-4 pointer-events-none")],
        };
        closeBtn.Attributes["type"] = "button";
        closeBtn.Attributes["aria-label"] = string.IsNullOrWhiteSpace(CloseLabel) ? "Close preview" : CloseLabel;
        closeBtn.Attributes["data-slot"] = "arc-folder-stack-close";

        var previewChrome = new Div
        {
            Ref = _previewChromeRef,
            Style = FormattableString.Invariant($"opacity: {chromeOp:0.###}; pointer-events: none;"),
            Class = "absolute inset-0",
            Children = [previewTitle, closeBtn],
        };
        previewChrome.Attributes["aria-hidden"] = _previewIndex >= 0 ? "false" : "true";
        previewChrome.Attributes["data-slot"] = "arc-folder-stack-preview";

        var stage = new Div
        {
            Ref = _stageRef,
            TabIndex = 0,
            Style = FormattableString.Invariant($"height: {stageH:0.##}px;"),
            Class = "relative w-full overflow-hidden select-none outline-none",
            OnPointerMove = HandleStagePointerMove,
            OnPointerDown = HandleStagePointerDown,
            OnPointerLeave = HandleStagePointerLeave,
            OnKeyDown = HandleStageKeyDown,
            Children = [surface, trigger, previewChrome],
        };
        stage.Attributes["data-slot"] = "arc-folder-stack-stage";

        var root = ArcSpecialParts.Style(
            new Div
            {
                Ref = _rootRef,
                Class = "relative block w-full",
                Children = [stage],
            },
            "arc-folder-stack",
            "relative block w-full",
            Class,
            Rest);
        root.Attributes["role"] = "group";
        root.Attributes["aria-label"] = string.IsNullOrWhiteSpace(label) ? "Folder" : label;
        root.Attributes["data-state"] = _isOpen ? "open" : "closed";
        root.Attributes["data-preview"] = _previewIndex >= 0 ? "true" : "false";
        return root;
    }

    // Item synchronization ----------------------------------------------------------------------------------------

    private void SyncItems()
    {
        var source = Items is { Count: > 0 } custom ? custom : FolderStackArt.DefaultMoodboard;
        int max = EffectiveMaxVisible;

        _visibleItems.Clear();
        _fannedItems.Clear();

        for (int i = 0; i < source.Count; i++)
        {
            var item = source[i];
            if (!item.IsVisible)
            {
                continue;
            }
            _visibleItems.Add(item);
            if (_fannedItems.Count < max)
            {
                _fannedItems.Add(item);
            }
        }

        if (_activeIndex >= _fannedItems.Count || (_activeIndex >= 0 && !_fannedItems[_activeIndex].IsEnabled))
        {
            _activeIndex = -1;
        }
        if (_focusedCardIndex >= _fannedItems.Count || (_focusedCardIndex >= 0 && !_fannedItems[_focusedCardIndex].IsEnabled))
        {
            _focusedCardIndex = -1;
        }

        if (_selectedItem is not null)
        {
            int idx = _selectedItem.IsVisible && _selectedItem.IsEnabled ? _fannedItems.IndexOf(_selectedItem) : -1;
            if (idx < 0)
            {
                _selectedItem = null;
                _previewIndex = -1;
                _returningPreviewIndex = -1;
            }
            else
            {
                _previewIndex = idx;
            }
        }
        else
        {
            _previewIndex = -1;
        }

        if (_returningPreviewIndex >= _fannedItems.Count)
        {
            _returningPreviewIndex = -1;
        }
    }

    private void EnsureMotionSlotsSynced()
    {
        EnsureMotionSlotCapacity(_fannedItems.Count);
        bool anyUninitialized = false;
        for (int i = 0; i < _fannedItems.Count; i++)
        {
            if (!_cardMotion[i].Initialized)
            {
                anyUninitialized = true;
                break;
            }
        }
        if (anyUninitialized)
        {
            UpdateMotionTargets(MotionTrigger.Layout, immediate: true);
        }
    }

    // State transitions (zero per-frame DOM rebuilds) -------------------------------------------------------------

    private void SetOpenInternal(bool open, bool notify)
    {
        if (_isOpen == open)
        {
            return;
        }

        _isOpen = open;
        if (!open)
        {
            _activeIndex = -1;
            _focusedCardIndex = -1;
            _focusVisible = false;
            _pinnedByClick = false;
            if (_selectedItem is not null || _previewIndex >= 0)
            {
                var prevItem = _selectedItem;
                _returningPreviewIndex = _previewIndex;
                _selectedItem = null;
                _previewIndex = -1;
                if (notify && prevItem is not null)
                {
                    OnSelectionChanged?.Invoke(prevItem, null);
                }
            }
        }

        SyncDomAttributesImperative();
        UpdateMotionTargets(MotionTrigger.OpenState);

        if (notify)
        {
            OnOpenChange?.Invoke(open);
        }
    }

    private void SetSelectedItemInternal(FolderStackItem? item, int resolvedIndex, bool notify)
    {
        var oldItem = _selectedItem;
        if (ReferenceEquals(oldItem, item) && _previewIndex == resolvedIndex)
        {
            return;
        }

        int oldIndex = _previewIndex;
        if (resolvedIndex < 0 && oldIndex >= 0 && _returningPreviewIndex < 0)
        {
            _returningPreviewIndex = oldIndex;
        }
        else if (resolvedIndex >= 0)
        {
            _returningPreviewIndex = -1;
            _activeIndex = -1;
        }

        _selectedItem = item;
        _previewIndex = resolvedIndex;

        if (notify && resolvedIndex >= 0 && item is not null)
        {
            _previewCaption.Value = item.DisplayTitle(resolvedIndex);
        }

        SyncDomAttributesImperative();
        UpdateMotionTargets(MotionTrigger.Preview);

        if (notify)
        {
            OnSelectionChanged?.Invoke(oldItem, item);
        }
    }

    private void ClosePreviewInternal(bool restoreFocus)
    {
        int previousIndex = _previewIndex;
        if (_selectedItem is null && previousIndex < 0)
        {
            return;
        }
        _returningPreviewIndex = previousIndex;
        SetSelectedItemInternal(null, -1, notify: true);

        if (restoreFocus && previousIndex >= 0 && previousIndex < _fannedItems.Count && _fannedItems[previousIndex].IsEnabled)
        {
            _focusedCardIndex = previousIndex;
            _activeIndex = previousIndex;
            _focusVisible = true;
            UpdateMotionTargets(MotionTrigger.Hover);
        }
    }

    private void SyncDomAttributesImperative()
    {
        _rootRef.Current?.SetAttributeOverride("data-state", _isOpen ? "open" : "closed");
        _rootRef.Current?.SetAttributeOverride("data-preview", _previewIndex >= 0 ? "true" : "false");

        if (_triggerRef.Current is { } trigger)
        {
            trigger.SetAttributeOverride("aria-expanded", _isOpen ? "true" : "false");
            trigger.SetStyleOverride("pointer-events", _previewIndex >= 0 ? "none" : "auto");
        }

        if (_previewChromeRef.Current is { } chrome)
        {
            chrome.SetAttributeOverride("aria-hidden", _previewIndex >= 0 ? "false" : "true");
        }
    }

    // Input handling (exact TKCode.Arc FolderStack.Input.cs state machine) ----------------------------------------

    private void OnTriggerPointerEntered(PointerType pointerType)
    {
        if (OpenOnHover && pointerType == PointerType.Mouse && !_suppressHoverUntilLeave && !_isOpen)
        {
            SetOpenInternal(true, notify: true);
        }
    }

    private void OnTriggerActivated(bool byPointer)
    {
        if (_isOpen && _pinnedByClick)
        {
            SetOpenInternal(false, notify: true);
            if (byPointer)
            {
                _suppressHoverUntilLeave = true;
            }
            return;
        }
        if (_isOpen)
        {
            // Opened via hover; clicking pins it open so leaving the stage keeps the fan open.
            _pinnedByClick = true;
            return;
        }
        _pinnedByClick = true;
        SetOpenInternal(true, notify: true);
    }

    private void HandleStagePointerMove(PointerEvent e)
    {
        if (!_isOpen || _previewIndex >= 0)
        {
            if (_activeIndex >= 0)
            {
                _activeIndex = -1;
                UpdateMotionTargets(MotionTrigger.Hover);
            }
            return;
        }

        if (!TryGetStageLocalPoint(e.Position, out var local))
        {
            return;
        }

        // Trigger sits at Z = 51 above non-previewed cards (Z = 1..count), so cards behind the trigger are not hovered.
        int hit = IsPointInsideTrigger(local) ? -1 : HitTestFannedCard(local);
        if (hit >= 0 && !_fannedItems[hit].IsEnabled)
        {
            hit = -1;
        }

        if (_activeIndex != hit)
        {
            _activeIndex = hit;
            _focusVisible = false;
            UpdateMotionTargets(MotionTrigger.Hover);
        }

        _stageRef.Current?.SetStyleOverride("cursor", hit >= 0 ? "pointer" : "default");
    }

    private void HandleStagePointerDown(PointerEvent e)
    {
        _cardConsumedDown = false;
        if (!TryGetStageLocalPoint(e.Position, out var local))
        {
            return;
        }

        if (_previewIndex >= 0)
        {
            // Clicking the previewed card invokes & closes preview; clicking anywhere on the scrim closes preview.
            int hitPreview = HitTestSingleCard(_previewIndex, local);
            if (hitPreview == _previewIndex && _previewIndex < _fannedItems.Count)
            {
                var item = _fannedItems[_previewIndex];
                if (item.IsEnabled)
                {
                    OnItemInvoked?.Invoke(item, _previewIndex);
                }
            }
            ClosePreviewInternal(restoreFocus: false);
            return;
        }

        if (!_isOpen)
        {
            return;
        }

        int hit = HitTestFannedCard(local);
        if (hit >= 0 && hit < _fannedItems.Count && _fannedItems[hit].IsEnabled)
        {
            _cardConsumedDown = true;
            _focusVisible = false;
            ActivateCard(hit);
        }
    }

    private void HandleStagePointerLeave(PointerEvent e)
    {
        if (e.PointerType != PointerType.Mouse)
        {
            return;
        }
        _suppressHoverUntilLeave = false;
        _stageRef.Current?.SetStyleOverride("cursor", "default");

        if (_activeIndex >= 0 && !_focusVisible)
        {
            _activeIndex = -1;
            UpdateMotionTargets(MotionTrigger.Hover);
        }

        if (OpenOnHover && !_pinnedByClick && _previewIndex < 0 && _isOpen)
        {
            SetOpenInternal(false, notify: true);
        }
    }

    private void HandleTriggerKeyDown(KeyEvent e)
    {
        switch (e.Key)
        {
            case "Enter" or " ":
                e.PreventDefault();
                e.StopPropagation();
                if (_isOpen && _focusedCardIndex >= 0 && _focusedCardIndex < _fannedItems.Count)
                {
                    ActivateCard(_focusedCardIndex);
                }
                else
                {
                    OnTriggerActivated(byPointer: false);
                }
                break;

            case "Escape" or "ArrowLeft" or "ArrowRight" or "ArrowUp" or "ArrowDown":
                HandleStageKeyDown(e);
                break;
        }
    }

    private void HandleStageKeyDown(KeyEvent e)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            if (_previewIndex >= 0)
            {
                e.PreventDefault();
                e.StopPropagation();
                ClosePreviewInternal(restoreFocus: true);
                return;
            }
            if (_isOpen)
            {
                e.PreventDefault();
                e.StopPropagation();
                SetOpenInternal(false, notify: true);
                return;
            }
            return;
        }

        if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal))
        {
            if (_previewIndex >= 0)
            {
                e.PreventDefault();
                e.StopPropagation();
                ClosePreviewInternal(restoreFocus: true);
                return;
            }
            if (_isOpen && _focusedCardIndex >= 0 && _focusedCardIndex < _fannedItems.Count && _fannedItems[_focusedCardIndex].IsEnabled)
            {
                e.PreventDefault();
                e.StopPropagation();
                ActivateCard(_focusedCardIndex);
                return;
            }
            if (!_isOpen)
            {
                e.PreventDefault();
                e.StopPropagation();
                OnTriggerActivated(byPointer: false);
                return;
            }
        }

        if (_previewIndex >= 0 || !_isOpen || _fannedItems.Count == 0)
        {
            return;
        }

        int step = e.Key switch
        {
            "ArrowRight" or "ArrowDown" => 1,
            "ArrowLeft" or "ArrowUp" => -1,
            _ => 0,
        };
        if (step == 0)
        {
            return;
        }

        e.PreventDefault();
        e.StopPropagation();

        int next = _focusedCardIndex < 0
            ? (step > 0 ? FindFirstEnabledCard() : FindLastEnabledCard())
            : FindNextEnabledCard(_focusedCardIndex, step);

        if (next >= 0)
        {
            _focusedCardIndex = next;
            _activeIndex = next;
            _focusVisible = true;
            UpdateMotionTargets(MotionTrigger.Hover);
            InvalidateStagePaint();
        }
    }

    private void ActivateCard(int index)
    {
        if (!_isOpen || index < 0 || index >= _fannedItems.Count)
        {
            return;
        }
        var item = _fannedItems[index];
        if (!item.IsEnabled)
        {
            return;
        }

        OnItemInvoked?.Invoke(item, index);

        if (_previewIndex == index)
        {
            ClosePreviewInternal(restoreFocus: true);
        }
        else
        {
            _pinnedByClick = true;
            SetSelectedItemInternal(item, index, notify: true);
        }
    }

    private int FindFirstEnabledCard()
    {
        for (int i = 0; i < _fannedItems.Count; i++)
        {
            if (_fannedItems[i].IsEnabled) return i;
        }
        return -1;
    }

    private int FindLastEnabledCard()
    {
        for (int i = _fannedItems.Count - 1; i >= 0; i--)
        {
            if (_fannedItems[i].IsEnabled) return i;
        }
        return -1;
    }

    private int FindNextEnabledCard(int fromIndex, int step)
    {
        int count = _fannedItems.Count;
        if (count == 0) return -1;
        for (int offset = 1; offset <= count; offset++)
        {
            int candidate = ((fromIndex + step * offset) % count + count) % count;
            if (_fannedItems[candidate].IsEnabled)
            {
                return candidate;
            }
        }
        return fromIndex;
    }

    // Exact inverse-affine hit-testing against live animated cards ------------------------------------------------

    private bool TryGetStageLocalPoint(Point viewportPoint, out Point local)
    {
        if (_stageRef.Current is not { } stageEl)
        {
            local = default;
            return false;
        }
        var rect = stageEl.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            rect = stageEl.GetBoundingClientRect();
        }
        if (!rect.IsFinite || rect.Width <= 0f || rect.Height <= 0f)
        {
            local = default;
            return false;
        }
        SyncStageSizeFromLayout(new Size(rect.Width, rect.Height));
        local = new Point(viewportPoint.X - rect.Left, viewportPoint.Y - rect.Top);
        return true;
    }

    private void SyncStageSizeFromLayout(Size size)
    {
        if (size.Width <= 0f || size.Height <= 0f)
        {
            return;
        }
        if (MathF.Abs(size.Width - _stageSize.Width) > 0.25f || MathF.Abs(size.Height - _stageSize.Height) > 0.25f)
        {
            _stageSize = size;
            UpdateMotionTargets(MotionTrigger.Layout, immediate: true);
        }
    }

    internal int HitTestFannedCard(Point stageLocalPoint)
    {
        int count = _fannedItems.Count;
        if (count == 0)
        {
            return -1;
        }

        // Reverse Z-order (front-most card first).
        for (int i = count - 1; i >= 0; i--)
        {
            if (HitTestSingleCard(i, stageLocalPoint) == i)
            {
                return i;
            }
        }
        return -1;
    }

    private bool IsPointInsideTrigger(Point stageLocalPoint)
    {
        double stageW = _stageSize.Width;
        double stageH = _stageSize.Height;
        double left = stageW * 0.5 - FolderStackGeometry.TriggerWidth * 0.5;
        double top = FolderStackGeometry.AnchorY(stageH) + FolderStackGeometry.TriggerTopOffset;
        return stageLocalPoint.X >= left
            && stageLocalPoint.X <= left + FolderStackGeometry.TriggerWidth
            && stageLocalPoint.Y >= top
            && stageLocalPoint.Y <= top + FolderStackGeometry.TriggerHeight;
    }

    private int HitTestSingleCard(int index, Point stageLocalPoint)
    {
        if (index < 0 || index >= _fannedItems.Count || index >= _cardMotion.Length)
        {
            return -1;
        }

        double stageW = _stageSize.Width;
        double stageH = _stageSize.Height;
        if (_stageRef.Current is { } stageEl)
        {
            var r = stageEl.BoundingRect;
            if (!r.IsFinite || r.Width <= 0f) r = stageEl.GetBoundingClientRect();
            if (r.IsFinite && r.Width > 0f && r.Height > 0f)
            {
                stageW = r.Width;
                stageH = r.Height;
            }
        }
        else if (_renderedStageRect.Width > 0f && _renderedStageRect.Height > 0f)
        {
            stageW = _renderedStageRect.Width;
            stageH = _renderedStageRect.Height;
        }

        double anchorX = stageW * 0.5;
        double anchorY = FolderStackGeometry.AnchorY(stageH);

        ref readonly var slot = ref _cardMotion[index];
        var m = FolderStackGeometry.CardMatrix(anchorX, anchorY, slot.X, slot.Y, slot.Rot, slot.Scale);
        if (FolderStackGeometry.TryUnprojectCard(in m, stageLocalPoint, out var local)
            && local.X >= 0f && local.X <= (float)FolderStackGeometry.CardWidth
            && local.Y >= 0f && local.Y <= (float)FolderStackGeometry.CardHeight)
        {
            return index;
        }
        return -1;
    }

    // Spring & tween motion engine (1:1 TKCode.Arc FolderStack.Motion.cs) -----------------------------------------

    private void EnsureMotionSlotCapacity(int count)
    {
        if (count > _cardMotion.Length)
        {
            Array.Resize(ref _cardMotion, Math.Max(count, _cardMotion.Length * 2));
        }
    }

    private void UpdateMotionTargets(MotionTrigger trigger, bool immediate = false)
    {
        var level = IsMounted && Root?.Clock is not null ? ArcThemeManager.Peek().MotionLevel : ArcMotionLevel.Off;
        bool animatePoses = !immediate && _motionInitialized && level == ArcMotionLevel.Full;
        bool animateFades = !immediate && _motionInitialized && level != ArcMotionLevel.Off;

        int count = _fannedItems.Count;
        EnsureMotionSlotCapacity(count);

        bool isOpen = _isOpen;
        int previewIndex = _previewIndex;
        bool hasPreview = previewIndex >= 0;

        // 1. Back plate vertical scale & 3D front flap rotateX.
        double targetBackScaleY = isOpen ? FolderStackGeometry.BackOpenScaleY : 1.0;
        double targetFlapAngle = isOpen ? FolderStackGeometry.FlapOpenAngleDegrees : 0.0;
        if (animatePoses)
        {
            _backScaleY.Retarget(targetBackScaleY, in FolderStackMotion.BackSpring, 0, 0.0005, 0.002);
            ref readonly var flapSpring = ref (isOpen ? ref FolderStackMotion.FlapOpenSpring : ref FolderStackMotion.FlapCloseSpring);
            _flapRotateX.Retarget(targetFlapAngle, in flapSpring, 0, 0.04, 0.15);
        }
        else
        {
            _backScaleY.Jump(targetBackScaleY);
            _flapRotateX.Jump(targetFlapAngle);
        }

        // 2. Cards (synchronized 4-axis springs + staggered open/close delays).
        for (int i = 0; i < count; i++)
        {
            var pose = FolderStackGeometry.ComputeCardPose(
                i,
                count,
                isOpen,
                _activeIndex,
                previewIndex,
                _stageSize.Width,
                _stageSize.Height);

            if (animatePoses && _cardMotion[i].Initialized)
            {
                bool isMorphCard = previewIndex == i || _returningPreviewIndex == i;
                ref readonly FolderStackMotion.BakedSpring spec = ref FolderStackMotion.FanCloseSpring;
                double delay;
                if (isMorphCard)
                {
                    spec = ref FolderStackMotion.MorphSpring;
                    delay = 0;
                }
                else if (trigger == MotionTrigger.Hover)
                {
                    spec = ref FolderStackMotion.HoverSpring;
                    delay = 0;
                }
                else if (isOpen && !hasPreview)
                {
                    spec = ref FolderStackMotion.FanOpenSpring;
                    delay = trigger == MotionTrigger.OpenState
                        ? FolderStackGeometry.StaggerDelaySeconds(i, count, fanningOpen: true)
                        : 0;
                }
                else
                {
                    delay = trigger == MotionTrigger.OpenState
                        ? FolderStackGeometry.StaggerDelaySeconds(i, count, fanningOpen: false)
                        : 0;
                }

                _cardMotion[i].Retarget(in pose, in spec, delay);
            }
            else
            {
                _cardMotion[i].Jump(in pose);
            }
        }

        // 3. Scrim & preview chrome opacity tweens.
        double targetScrim = hasPreview ? 1.0 : 0.0;
        double targetChrome = hasPreview ? 1.0 : 0.0;
        if (animateFades)
        {
            bool isFull = level == ArcMotionLevel.Full;
            double scrimDur = isFull ? FolderStackMotion.ScrimDurationFullSeconds : FolderStackMotion.ScrimDurationReducedSeconds;
            _scrimOpacity.Start(targetScrim, scrimDur, 0, FolderStackMotion.TweenCurve.Standard);

            if (hasPreview)
            {
                _chromeOpacity.Start(
                    targetChrome,
                    isFull ? FolderStackMotion.ChromeEnterDurationSeconds : FolderStackMotion.ScrimDurationReducedSeconds,
                    isFull ? FolderStackMotion.ChromeEnterDelaySeconds : 0,
                    FolderStackMotion.TweenCurve.Standard);
            }
            else
            {
                _chromeOpacity.Start(targetChrome, FolderStackMotion.ChromeExitDurationSeconds, 0, FolderStackMotion.TweenCurve.Exit);
            }
        }
        else
        {
            _scrimOpacity.Jump(targetScrim);
            _chromeOpacity.Jump(targetChrome);
        }

        _motionInitialized = true;

        bool anyActive = HasAnyActiveMotion(count);
        if (!anyActive && _returningPreviewIndex >= 0)
        {
            _returningPreviewIndex = -1;
        }

        ApplyChromeFrameImperative();
        InvalidateStagePaint();

        if (anyActive)
        {
            StartMotionLoop();
        }
        else
        {
            StopMotionLoop();
        }
    }

    private bool HasAnyActiveMotion(int count)
    {
        if (_backScaleY.Active || _flapRotateX.Active || _scrimOpacity.Active || _chromeOpacity.Active)
        {
            return true;
        }
        for (int i = 0; i < count; i++)
        {
            if (_cardMotion[i].Active)
            {
                return true;
            }
        }
        return false;
    }

    private void StartMotionLoop()
    {
        _isMotionRunning = true;
        if (_animTimer is not null)
        {
            return;
        }
        ScheduleTick();
    }

    private void StopMotionLoop()
    {
        _isMotionRunning = false;
        _animTimer?.Dispose();
        _animTimer = null;
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _animTimer = null;
            if (!IsMounted)
            {
                _isMotionRunning = false;
                return;
            }

            bool keepRunning = OnMotionTick(1.0 / 60.0);
            if (keepRunning)
            {
                ScheduleTick();
            }
            else
            {
                _isMotionRunning = false;
            }
        });
    }

    private bool OnMotionTick(double deltaSeconds)
    {
        double dt = Math.Clamp(deltaSeconds, 0.0, 0.05);
        if (dt <= 0)
        {
            return true;
        }

        int count = _fannedItems.Count;
        bool anyActive = false;

        if (_backScaleY.Step(dt, out _)) anyActive = true;
        if (_flapRotateX.Step(dt, out _)) anyActive = true;

        for (int i = 0; i < count; i++)
        {
            if (_cardMotion[i].Step(dt, out _))
            {
                anyActive = true;
            }
        }

        if (_scrimOpacity.Step(dt, out _)) anyActive = true;
        if (_chromeOpacity.Step(dt, out _)) anyActive = true;

        if (_returningPreviewIndex >= 0 &&
            (_returningPreviewIndex >= count || !_cardMotion[_returningPreviewIndex].Active))
        {
            _returningPreviewIndex = -1;
        }

        if (!anyActive)
        {
            _isMotionRunning = false;
        }

        ApplyChromeFrameImperative();
        InvalidateStagePaint();
        return anyActive;
    }

    private void ApplyChromeFrameImperative()
    {
        double chromeOp = Math.Clamp(_chromeOpacity.Value, 0.0, 1.0);
        bool chromeHit = chromeOp > 0.001 && _previewIndex >= 0;

        if (_previewChromeRef.Current is { } chrome)
        {
            chrome.SetStyleOverride("opacity", chromeOp.ToString("0.###", CultureInfo.InvariantCulture));
        }
        if (_closeButtonRef.Current is { } closeBtn)
        {
            closeBtn.SetStyleOverride("pointer-events", chromeHit ? "auto" : "none");
        }
    }

    private void InvalidateStagePaint()
    {
        ClearRestSurface();
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void ClearRestSurface()
    {
        if (_waitingForView is { } root)
        {
            root.LayoutCompleted -= OnRestLayout;
            _waitingForView = null;
        }
        _restTimer?.Dispose();
        _restTimer = null;
        _restBitmap?.Dispose();
        _restBitmap = null;
        _restSize = default;
    }

    private bool TryDrawRestSurface(DrawingSurfacePaintContext ctx)
    {
        // Replaying transformed shadows in the web renderer uploads one raster
        // mask per card on every scroll. Only retain the closed, static artwork.
        if (_isMotionRunning || _isOpen || _returningPreviewIndex >= 0 || _previewIndex >= 0 ||
            Root is not { Clock: not null } root) return false;

        var box = ctx.ContentBox;
        var size = (box.Width, box.Height, ctx.Scale);
        if (_restSize != size)
        {
            ClearRestSurface();
            _restSize = size;
            if (!CanRetainClosedStage(StageBackground, box.Width, box.Height, ctx.Scale, _fannedItems)) return false;
            // Don't allocate a bitmap for a demo below the fold. The surface is
            // retained, so a scroll alone need not re-enter this paint callback.
            _waitingForView = root;
            root.LayoutCompleted += OnRestLayout;
            OnRestLayout(root);
        }
        if (_restBitmap is not { } bitmap) return false;
        ctx.DrawingContext.DrawImage(bitmap, box);
        return true;
    }

    internal static bool CanRetainClosedStage(Color? background, float width, float height, float scale,
        IReadOnlyList<FolderStackItem> items)
    {
        // Translucent stages depend on whatever is behind the frosted glass.
        if (background is not { A: 1f }) return false;
        float w = MathF.Ceiling(width * scale), h = MathF.Ceiling(height * scale);
        if (w is not (> 1 and <= 4096) || h is not (> 1 and <= 4096) || w * h > 1_572_864) return false;
        for (int i = 0; i < items.Count; ++i)
            if (items[i].Image is not null || items[i].Painter is not null) return false;
        return true;
    }

    internal static bool IsFolderInView(Rect trigger, Rect clip)
    {
        // The artwork sits near the bottom of the stage. A mostly visible
        // stage can still leave the folder itself clipped below the fold.
        if (trigger.IsEmpty || clip.IsEmpty) return false;
        return trigger.Left >= clip.Left && trigger.Right <= clip.Right &&
            trigger.Top >= clip.Top && trigger.Bottom <= clip.Bottom;
    }

    private bool IsFolderInView() =>
        _triggerRef.Current is { IsAttached: true } trigger &&
        IsFolderInView(trigger.GetBoundingClientRect(), trigger.GetClippingRect());

    private void OnRestLayout(UIRoot root)
    {
        if (!ReferenceEquals(root, _waitingForView) || _restTimer is not null ||
            root.Clock is not { } clock || !IsFolderInView()) return;
        _restTimer = clock.Schedule(TimeSpan.FromMilliseconds(16), CaptureClosedFolder);
    }

    private void CaptureClosedFolder()
    {
        _restTimer = null;
        if (_waitingForView is not { } root || _isOpen || _isMotionRunning || !IsFolderInView() ||
            _surfaceRef.Current is not DrawingSurfaceElement { IsAttached: true } surface)
            return;
        root.LayoutCompleted -= OnRestLayout;
        _waitingForView = null;
        try
        {
            _restBitmap = surface.CaptureSubtreeSnapshot(_restSize.Scale, Color.Transparent);
        }
        catch (InvalidOperationException) { return; }
        catch (NotSupportedException) { return; }
        if (_restBitmap is not null) surface.InvalidatePaint();
    }

    // High-fidelity DrawingSurface Painter ------------------------------------------------------------------------

    private void PaintStageSurface(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }

        // Sync responsive stage width on first paint or viewport resize (without rebuilding DOM).
        if (MathF.Abs(rect.Width - _stageSize.Width) > 0.25f || MathF.Abs(rect.Height - _stageSize.Height) > 0.25f)
        {
            _stageSize = new Size(rect.Width, rect.Height);
            UpdateMotionTargets(MotionTrigger.Layout, immediate: true);
        }
        _renderedStageRect = rect;
        if (OperatingSystem.IsBrowser() && TryDrawRestSurface(ctx)) return;
        if (StageBackground is { } color) dc.FillRect(rect, color);

        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = tokens.IsDark;
        bool reduceTransparency = ReduceTransparency;

        double anchorX = rect.X + rect.Width * 0.5;
        double anchorY = rect.Y + FolderStackGeometry.AnchorY(rect.Height);

        // 1. Folder Back Plate + Top-Left Tab (Z = 0)
        PaintFolderBack(dc, anchorX, anchorY, isDark, tokens);

        // 2. Non-previewed Photo Cards (Z = 1..count)
        int fannedCount = _fannedItems.Count;
        int topPreviewIdx = _previewIndex >= 0 ? _previewIndex : _returningPreviewIndex;
        for (int i = 0; i < fannedCount; i++)
        {
            if (i == topPreviewIdx)
            {
                continue;
            }
            PaintCard(dc, i, anchorX, anchorY, isDark, tokens, drawFocusRing: _focusVisible && _focusedCardIndex == i && _isOpen && _previewIndex < 0);
        }

        // 3. 3D-Hinged Frosted Glass Front Flap (Z = 50)
        PaintFolderFlap(dc, anchorX, anchorY, isDark, reduceTransparency, tokens);

        // 4. Folder Name + File Count Label Zone (Z = 52 — sits below preview scrim so scrim blurs it naturally!)
        PaintLabelZone(dc, ctx.TextEngine, rect, anchorY, tokens);

        // 5. Blurred Preview Scrim (Z = 60)
        double scrimOp = Math.Clamp(_scrimOpacity.Value, 0.0, 1.0);
        if (scrimOp > 0.001)
        {
            PaintPreviewScrim(dc, rect, (float)scrimOp, reduceTransparency, tokens);
        }

        // 6. Previewed or Returning Card (Z = 61 — floats crisp above the blurred scrim!)
        if (topPreviewIdx >= 0 && topPreviewIdx < fannedCount)
        {
            PaintCard(dc, topPreviewIdx, anchorX, anchorY, isDark, tokens, drawFocusRing: false);
        }
    }

    private void PaintFolderBack(DrawingContext dc, double anchorX, double anchorY, bool isDark, ArcDesignTokens tokens)
    {
        // Official uiarc.dev OKLab tint mix:
        // Light: oklch(97% 0 0) mixed 22% with Accent; Dark: oklch(26% 0 0) mixed 44% with Accent.
        Color baseColor = isDark ? Oklch.ToColor(0.26, 0, 0) : Oklch.ToColor(0.97, 0, 0);
        double mixWeight = isDark ? 0.44 : 0.22;
        Color fillColor = Oklch.MixOklab(baseColor, tokens.Accent, mixWeight);
        Color edgeColor = isDark
            ? new Color(1f, 1f, 1f, 0x12 / 255f)
            : new Color(0f, 0f, 0f, 0x12 / 255f);

        var backMatrix = FolderStackGeometry.BackMatrix(
            anchorX,
            anchorY,
            FolderStackGeometry.BackWidth,
            FolderStackGeometry.BackTotalHeight,
            _backScaleY.Value);

        dc.Save();
        dc.Transform(in backMatrix);
        dc.FillPath(FolderStackGeometry.DefaultBackSilhouette, fillColor);
        dc.StrokePath(FolderStackGeometry.DefaultBackEdgePath, edgeColor, new Stroke(1f));
        dc.Restore();
    }

    private void PaintCard(
        DrawingContext dc,
        int index,
        double anchorX,
        double anchorY,
        bool isDark,
        ArcDesignTokens tokens,
        bool drawFocusRing)
    {
        if (index < 0 || index >= _fannedItems.Count || index >= _cardMotion.Length)
        {
            return;
        }

        ref readonly var slot = ref _cardMotion[index];
        var item = _fannedItems[index];

        var cardMatrix = FolderStackGeometry.CardMatrix(anchorX, anchorY, slot.X, slot.Y, slot.Rot, slot.Scale);
        var cardRect = new Rect(0f, 0f, (float)FolderStackGeometry.CardWidth, (float)FolderStackGeometry.CardHeight);
        var cardOuter = new RoundRect(cardRect, FolderStackGeometry.CardCornerRadius);
        var cardRing = new RoundRect(cardRect.Inflate(0.5f), FolderStackGeometry.CardCornerRadius + 0.5f);

        var shadow = isDark
            ? new BoxShadow(0f, 12f, 32f, 0f, new Color(0f, 0f, 0f, 0x73 / 255f))
            : new BoxShadow(0f, 10f, 30f, 0f, new Color(0f, 0f, 0f, 0x24 / 255f));

        Color edgeColor = isDark
            ? new Color(1f, 1f, 1f, 0x14 / 255f)
            : new Color(0f, 0f, 0f, 0x0F / 255f);

        dc.Save();
        dc.Transform(in cardMatrix);

        // 1. Soft Gaussian drop shadow (drawn outside the card shape)
        dc.DrawBoxShadow(in cardOuter, in shadow);

        // 2. Clipped photo / scene / OKLab placeholder artwork
        dc.Save();
        dc.ClipRoundRect(in cardOuter);
        FolderStackArt.PaintCardContent(dc, cardRect, item, index, isDark, tokens.SurfaceMuted);
        dc.Restore();

        // 3. 1px outer hairline ring matching CSS `box-shadow: 0 0 0 1px`
        dc.StrokeRoundRect(in cardRing, edgeColor, new Stroke(1f));

        // 4. Optional keyboard focus ring (`FocusRingMargin = -3`)
        if (drawFocusRing)
        {
            var focusShape = new RoundRect(cardRect.Inflate(3f), FolderStackGeometry.CardCornerRadius + 3f);
            dc.StrokeRoundRect(in focusShape, tokens.FocusRing, new Stroke(2.5f));
        }

        dc.Restore();
    }

    private void PaintFolderFlap(
        DrawingContext dc,
        double anchorX,
        double anchorY,
        bool isDark,
        bool reduceTransparency,
        ArcDesignTokens tokens)
    {
        const float w = (float)FolderStackGeometry.FrontWidth;
        const float h = (float)FolderStackGeometry.FrontHeight;

        var flapMatrix = FolderStackGeometry.FlapPerspectiveMatrix4x4(
            anchorX,
            anchorY,
            w,
            h,
            _flapRotateX.Value,
            FolderStackGeometry.FlapPerspective);

        // Step 1: True real-time backdrop blur behind the 3D-tilted frosted glass flap (BEFORE flap's own shadows!).
        if (!reduceTransparency)
        {
            if (Math.Abs(_flapRotateX.Value) < 1e-3)
            {
                var flatRect = new Rect((float)(anchorX - w * 0.5), (float)anchorY, w, h);
                var flatRR = new RoundRect(flatRect, 14f, 14f, 18f, 18f);
                dc.DrawBackdrop(in flatRR, s_flapBlurFilter, 1f);
            }
            else
            {
                var projectedPath = FolderStackGeometry.BuildProjectedFlapPath(in flapMatrix, w, h, 14f, 14f, 18f, 18f);
                var boundsRR = new RoundRect(projectedPath.Bounds, 0f);
                dc.Save();
                dc.ClipPath(projectedPath);
                dc.DrawBackdrop(in boundsRR, s_flapBlurFilter, 1f);
                dc.Restore();
            }
        }

        // Step 2: Flap surface (2-layer shadow, translucent glass fill, 55% top gloss sheen, crisp top rim highlight,
        //         1px inner edge) projected through exact 4×4 perspective transform.
        var layerBounds = new Rect(-44f, -44f, w + 88f, h + 88f);
        dc.PushPerspectiveLayer(
            in flapMatrix,
            new LayerOptions(1f, BlendMode.SrcOver, layerBounds),
            backfaceHidden: false);

        var outerRect = new Rect(0f, 0f, w, h);
        var outerRR = new RoundRect(outerRect, 14f, 14f, 18f, 18f);
        var innerRR = new RoundRect(outerRect.Inflate(-0.5f), 13.5f, 13.5f, 17.5f, 17.5f);

        // Dual drop shadows matching FolderStackToken.FlapShadow
        if (isDark)
        {
            dc.DrawBoxShadow(in outerRR, new BoxShadow(0f, 12f, 30f, 0f, new Color(0f, 0f, 0f, 0x73 / 255f)));
            dc.DrawBoxShadow(in outerRR, new BoxShadow(0f, 1f, 3f, 0f, new Color(0f, 0f, 0f, 0x4D / 255f)));
        }
        else
        {
            dc.DrawBoxShadow(in outerRR, new BoxShadow(0f, 10f, 28f, 0f, new Color(0f, 0f, 0f, 0x14 / 255f)));
            dc.DrawBoxShadow(in outerRR, new BoxShadow(0f, 1f, 3f, 0f, new Color(0f, 0f, 0f, 0x0D / 255f)));
        }

        Color edgeColor = isDark
            ? new Color(1f, 1f, 1f, 0x1A / 255f)
            : new Color(0f, 0f, 0f, 0x14 / 255f);

        if (reduceTransparency)
        {
            dc.FillRoundRect(in outerRR, tokens.SurfaceRaised);
        }
        else
        {
            Color glassFill = isDark
                ? Oklch.ToColor(0.22, 0, 0, 0.58)
                : new Color(1f, 1f, 1f, 0x9E / 255f);
            Color highlightColor = isDark
                ? new Color(1f, 1f, 1f, 0x29 / 255f)
                : new Color(1f, 1f, 1f, 0xF2 / 255f);

            dc.FillRoundRect(in outerRR, glassFill);

            // Top 55% optical gloss sheen: `.front:before { inset: 0 0 45%; background: linear-gradient(to bottom, highlight, transparent); opacity: .35; }`
            var sheenRR = new RoundRect(new Rect(0f, 0f, w, h * 0.55f), 14f, 14f, 0f, 0f);
            Color sheenTop = new(highlightColor.R, highlightColor.G, highlightColor.B, highlightColor.A * 0.35f);
            Color sheenBottom = new(highlightColor.R, highlightColor.G, highlightColor.B, 0f);
            var sheenGrad = new LinearGradientBrush(
                new Point(w * 0.5f, 0f),
                new Point(w * 0.5f, h * 0.55f),
                [new GradientStop(0f, sheenTop), new GradientStop(1f, sheenBottom)]);
            dc.FillRoundRect(in sheenRR, new Paint(sheenGrad));

            // Crisp 1px top highlight chord (`inset 0 1px 0 var(--folder-highlight)`)
            float insetL = FolderStackGeometry.TopEdgeCornerInset(14f, 0.5f);
            float insetR = FolderStackGeometry.TopEdgeCornerInset(14f, 0.5f);
            dc.DrawLine(new Point(insetL, 0.5f), new Point(MathF.Max(insetL, w - insetR), 0.5f), highlightColor, new Stroke(1f));
        }

        // Subtle 1px inner rim hairline
        dc.StrokeRoundRect(in innerRR, edgeColor, new Stroke(1f));

        dc.PopLayer();
    }

    private void PaintLabelZone(DrawingContext dc, TextEngine textEngine, Rect stageRect, double anchorY, ArcDesignTokens tokens)
    {
        string label = Label ?? string.Empty;
        string countText = FormatCount(_visibleItems.Count);
        float maxW = MathF.Max(40f, stageRect.Width - 24f);

        // Matches FolderStackTheme.axaml: StackPanel VerticalAlignment="Bottom" Spacing="2" inside bottom 52px zone.
        var nameLayout = GetOrCreateLabelLayout(textEngine, label, maxW, fontSize: 14f, FontWeight.Medium, tokens.Foreground);
        var countLayout = GetOrCreateLabelLayout(textEngine, countText, maxW, fontSize: 12f, FontWeight.Normal, tokens.TextMuted);

        float nameH = string.IsNullOrEmpty(label) ? 0f : nameLayout.Height;
        float countH = countLayout.Height;
        float spacing = nameH > 0f ? 2f : 0f;
        float totalH = nameH + spacing + countH;

        float flapBottom = (float)(anchorY + FolderStackGeometry.FrontHeight);
        float zoneBottom = stageRect.Bottom;
        float zoneH = MathF.Max(totalH, zoneBottom - flapBottom);
        float startY = flapBottom + MathF.Max(6f, (zoneH - totalH) * 0.55f);
        float x = stageRect.X + 12f;

        if (nameH > 0f)
        {
            nameLayout.Paint(dc, new Point(x, startY));
        }
        countLayout.Paint(dc, new Point(x, startY + nameH + spacing));
    }

    private static void PaintPreviewScrim(
        DrawingContext dc,
        Rect stageRect,
        float opacity,
        bool reduceTransparency,
        ArcDesignTokens tokens)
    {
        if (!reduceTransparency)
        {
            var fullRR = new RoundRect(stageRect, 0f);
            dc.DrawBackdrop(in fullRR, s_scrimBlurFilter, opacity);
        }

        double tintAlpha = reduceTransparency ? 0.92 : 0.62;
        Color scrimColor = Oklch.WithAlpha(tokens.Background, tintAlpha * opacity);
        dc.FillRect(stageRect, scrimColor);
    }

    // Text & Filter caches ----------------------------------------------------------------------------------------

    private string FormatCount(int count)
    {
        string fmt = string.IsNullOrEmpty(CountFormat) ? "{0} files" : CountFormat;
        try
        {
            return string.Format(CultureInfo.CurrentCulture, fmt, count);
        }
        catch (FormatException)
        {
            return FormattableString.Invariant($"{count} files");
        }
    }

    private static Filter CreateBackdropBlurFilter(float blurRadius, float saturate)
    {
        float sigma = blurRadius * 0.57735f + 0.5f;
        return MathF.Abs(saturate - 1f) > 0.01f
            ? new Filter(FilterOperation.Blur(sigma), FilterOperation.Saturate(saturate))
            : new Filter(FilterOperation.Blur(sigma));
    }

    private static TextLayout GetOrCreateLabelLayout(
        TextEngine engine,
        string text,
        float maxWidth,
        float fontSize,
        FontWeight weight,
        Color color)
    {
        var cache = s_labelCaches.GetOrCreateValue(engine);
        var key = new LabelCacheKey(
            text,
            (int)MathF.Round(maxWidth * 10f),
            (int)MathF.Round(fontSize * 10f),
            weight,
            PackColor(color));

        if (cache.TryGetValue(key, out var existing))
        {
            return existing;
        }

        if (cache.Count > 256)
        {
            cache.Clear();
        }

        var style = new ParagraphStyle
        {
            TextAlign = TextAlign.Center,
            MaxLines = 1,
            Ellipsis = "…",
            TextStyle = new TextStyle
            {
                FontSize = fontSize,
                FontWeight = weight,
                Color = color,
            },
        };

        var layout = engine.CreateLayout(text, style, maxWidth);
        cache[key] = layout;
        return layout;
    }

    private static uint PackColor(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (a << 24) | (r << 16) | (g << 8) | b;
    }

    private enum MotionTrigger
    {
        OpenState,
        Hover,
        Preview,
        Layout,
    }
}
