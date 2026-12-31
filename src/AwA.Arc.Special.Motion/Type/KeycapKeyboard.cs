using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special;

/// <summary>
/// A board of sculpted mechanical keycaps with the typed text above it. Real typing and clicks press the matching cap
/// into its housing, light a soft glow under it and add the character to <see cref="Value"/>. <see cref="Layout"/> picks
/// a compact 60% board or letters only, and <see cref="Rows"/> builds any custom board such as a macro pad.
/// Rendered via <see cref="DrawingSurface"/> + <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame
/// DOM rebuilds.
/// </summary>
public sealed partial class KeycapKeyboard : Component
{
    private static readonly TimeSpan FrameStep = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _textOverlayRef = new();
    private readonly KeycapKeyboardPainter _painter = new();
    private readonly List<KeycapTextArrival> _arrivals = new(8);

    // Current board & per-key animation state (all imperative — NEVER mutated via State<T> per frame!)
    private KeycapBoard _board = KeycapBoard.Empty;
    private KeycapRow?[] _rowOf = [];
    private KeycapKeyboardKey[] _keys = [];
    private Ref<Element>[] _keyRefs = [];
    private Rect[] _keyRects = [];
    private bool[] _held = [];
    private bool[] _lit = [];
    private bool[] _hover = [];
    private KeycapBinding?[] _bindingOf = [];
    private KeycapTween[] _offset = [];
    private KeycapTween[] _tint = [];
    private KeycapTween[] _legend = [];
    private KeycapTween[] _glow = [];
    private KeycapBoardMetrics _metrics;

    // Input & modifier state
    private string _internalValue = string.Empty;
    private string _syncedValue = string.Empty;
    private string? _lastControlledValue;
    private int _pointerKey = -1;
    private long _pointerId = -1;
    private int _buttonKey = -1;
    private int _tapKey = -1;
    private int _windowTapKey = -1;
    private int _focusedKeyIndex = -1;
    private bool _textFocused;
    private bool _spaceDown;
    private bool _enterDown;
    private KeyModifiers _pointerModifiers;
    private KeyModifiers _sticky;
    private KeyModifiers _physical;
    private KeyModifiers _lastKeyModifiers;
    private KeyModifiers _lastReportedModifiers;

    // Layout, morph, caret, and animation loop state
    private double _layoutWidth;
    private double _clock;
    private double _textScroll;
    private bool _caretVisible = true;
    private bool _caretBlinking;
    private Size _plateShown;
    private Size _morphFrom;
    private double _morphStart;
    private bool _morphPending;
    private bool _morphing;
    private double _fadeStart;
    private bool _fading;
    private float _rowOpacity = 1f;
    private bool _hasMounted;

    // Timers & root watch
    private IDisposable? _frameTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private IDisposable? _caretTimer;
    private DemoViewport? _viewport;
    private IDisposable? _tapTimer;
    private IDisposable? _windowTapTimer;
    private UIRoot? _watchedRoot;

    // Last committed root attribute overrides to avoid redundant root style invalidation on every hover
    private bool? _lastAttrPressing;
    private string? _lastAttrValue;
    private KeyModifiers? _lastAttrModifiers;

    // Change-detection snapshots for prop syncing
    private string? _lastBoardSignature;
    private string? _lastShortcut;
    private int _lastBindingsHash;
    private KeyModifiers? _lastControlledModifiers;
    private KeycapTracking _lastTracking = KeycapTracking.WhenFocused;
    private bool _lastShowsText = true;
    private int _lastMaxLength = 280;

    // --- Public Properties (100% backwards-compatible + full TKCode.Arc surface) --------------------------------------

    /// <summary>Accessible name of the board.</summary>
    public string Label { get; set; } = "Keyboard";

    /// <summary>Shown in the text area while the text is empty.</summary>
    public string Placeholder { get; set; } = "Type something";

    /// <summary>Optional controlled typed text. When null, the keyboard manages its own value starting empty.</summary>
    public string? Value { get; set; }

    /// <summary>The built-in board: a compact 60% board (default) or letters only. <see cref="Rows"/> replaces it when non-empty.</summary>
    public KeycapLayout Layout { get; set; } = KeycapLayout.Compact;

    /// <summary>The shortcut to light up in the accent, such as "Ctrl+Shift+P" or "⌘K". Null or empty lights up nothing.</summary>
    public string? Shortcut { get; set; }

    /// <summary>The longest text kept; older characters drop off the start. 0 or less keeps everything.</summary>
    public int MaxLength { get; set; } = 280;

    /// <summary>Whether the text area above the board is shown. Turn it off when you show <see cref="Value"/> yourself.</summary>
    public bool ShowsText { get; set; } = true;

    /// <summary>Whether the compact board has a row of Esc and F1 to F12 on top.</summary>
    public bool ShowsFunctionRow { get; set; }

    /// <summary>Which labels the modifier keys of the compact board carry, and in which order they sit.</summary>
    public new KeycapPlatform Platform { get; set; } = KeycapPlatform.Mac;

    /// <summary>Which real key presses the keyboard hears: none, presses while focused (default), or every press in the window.</summary>
    public KeycapTracking Tracking { get; set; } = KeycapTracking.WhenFocused;

    /// <summary>Whether keys can be clicked and focused. Real presses still light them when false.</summary>
    public bool IsClickable { get; set; } = true;

    /// <summary>Disables pointer and keyboard interaction and dims the keyboard to 50% opacity.</summary>
    public bool IsDisabled { get; set; }

    /// <summary>Largest key unit in px when set; keys shrink below it to fit. When null, keys grow up to 54 px.</summary>
    public double? KeySize { get; set; }

    /// <summary>Maximum board width in px (defaults to 760 px).</summary>
    public double MaxBoardWidth { get; set; } = KeycapKeyboardSkin.DefaultMaxBoardWidth;

    /// <summary>Optional controlled active modifiers. When null, modifiers are driven by real keys and clicked sticky modifiers.</summary>
    public KeyModifiers? ActiveModifiers { get; set; }

    /// <summary>Shortcuts whose labels print small on their keys while their modifiers are held.</summary>
    public IReadOnlyList<KeycapBinding>? Bindings { get; set; }

    /// <summary>Custom rows that replace <see cref="Layout"/>, top first, such as a single row "g o ! backspace" for a macro pad.</summary>
    public IReadOnlyList<KeycapRow>? Rows { get; set; }

    /// <summary>Optional accent override for the accent key, glow, press tint, and caret. Defaults to the theme accent.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Optional motion level override (defaults to theme <see cref="ArcThemeState.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Raised with the invoked key name when a non-modifier key is activated.</summary>
    public Action<string>? OnKeyInvoked { get; set; }

    /// <summary>Raised with detailed key, modifier, and matching binding info when a non-modifier key is activated.</summary>
    public Action<KeycapKeyInvokedEventArgs>? OnKeyInvokedDetail { get; set; }

    /// <summary>Raised with the new typed text whenever the value changes.</summary>
    public Action<string>? OnValueChanged { get; set; }

    /// <summary>Raised with old and new text whenever the value changes.</summary>
    public Action<KeycapKeyboardValueChangedEventArgs>? OnValueChangedDetail { get; set; }

    /// <summary>Raised whenever the effective active modifiers change.</summary>
    public Action<KeyModifiers>? OnActiveModifiersChanged { get; set; }

    /// <summary>Optional controller callback invoked with this instance when mounted.</summary>
    public Action<KeycapKeyboard>? ControllerRef { get; set; }

    /// <summary>Optional CSS classes appended to the outer container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // --- Public Inspectable State & Imperative API --------------------------------------------------------------------

    /// <summary>The current typed text.</summary>
    public string CurrentValue => CoerceText(Value ?? _internalValue);

    /// <summary>The currently active modifiers.</summary>
    public KeyModifiers CurrentModifiers => ActiveModifiers ?? (_sticky | _physical);

    /// <summary>Whether the board uses Mac modifier labels (ctrl, opt, cmd) or Windows ones (ctrl, win, alt).</summary>
    public bool IsMac => Platform switch
    {
        KeycapPlatform.Mac => true,
        KeycapPlatform.Windows => false,
        _ => OperatingSystem.IsMacOS() || OperatingSystem.IsIOS(),
    };

    /// <summary>
    /// Presses a key as a click would: a modifier holds until the next key, Shift shifts the next character, any other key
    /// types (or deletes, or starts a line) and raises <see cref="OnKeyInvoked"/>. A key not on the board does nothing.
    /// </summary>
    public void Invoke(PhysicalKey key)
    {
        EnsureBoardSynced(animate: false);
        int index = KeycapKeyboardLayout.IndexOf(_keys, key);
        if (index < 0)
        {
            return;
        }
        var entry = _keys[index];
        if (entry.IsModifier)
        {
            _sticky ^= entry.Modifier;
            UpdateModifiers();
            return;
        }
        Tap(index);
    }

    /// <summary>Clears the typed text.</summary>
    public void Clear() => ApplyValue(string.Empty, typedCount: 0, noteTyping: false);

    // --- Internal inspection helpers for tests ------------------------------------------------------------------------

    internal KeycapBoard Board => _board;
    internal KeycapBoardMetrics Metrics => _metrics;
    internal double Unit => _metrics.Unit;
    internal Rect PlateBounds => _metrics.PlateRect;
    internal int AccentIndex => _board.AccentIndex;
    internal int RowCount => _board.Rows;
    internal bool IsCaretVisible => _caretVisible;
    internal int ArrivingCount => _arrivals.Count;
    internal bool IsMorphing => _morphing;
    internal bool IsLit(PhysicalKey key) => KeycapKeyboardLayout.IndexOf(_keys, key) is >= 0 and var i && _lit[i];
    internal bool IsDown(PhysicalKey key) => KeycapKeyboardLayout.IndexOf(_keys, key) is >= 0 and var i && (IsKeyDown(i) || IsLatched(i));
    internal double PressOf(PhysicalKey key) => KeycapKeyboardLayout.IndexOf(_keys, key) is >= 0 and var i ? _offset[i].Value : 0.0;
    internal double GlowOf(PhysicalKey key) => KeycapKeyboardLayout.IndexOf(_keys, key) is >= 0 and var i ? _glow[i].Value : 0.0;
    internal double TintOf(PhysicalKey key) => KeycapKeyboardLayout.IndexOf(_keys, key) is >= 0 and var i ? _tint[i].Value : 0.0;
    internal double LegendOf(PhysicalKey key) => KeycapKeyboardLayout.IndexOf(_keys, key) is >= 0 and var i ? _legend[i].Value : 0.0;
    internal string? BindingLabelOf(PhysicalKey key) => KeycapKeyboardLayout.IndexOf(_keys, key) is >= 0 and var i ? _bindingOf[i]?.Label : null;
    internal Rect KeyRectOf(int index) => index >= 0 && index < _keyRects.Length ? _keyRects[index] : default;

    internal string Describe()
    {
        var parts = new List<string>();
        if (KeycapKeyboardLayout.TryParse(Shortcut, out var modifiers, out var key))
        {
            parts.Add("Shortcut " + KeycapKeyboardLayout.Describe(modifiers, key, IsMac, _keys) + ".");
        }
        var activeMods = CurrentModifiers;
        for (int i = 0; i < _keys.Length; i++)
        {
            if (_bindingOf[i] is { Label: { Length: > 0 } label })
            {
                parts.Add(KeycapKeyboardLayout.Describe(activeMods, _keys[i].Physical, IsMac, _keys) + ": " + label + ".");
            }
        }
        return string.Join(" ", parts);
    }

    // --- Lifecycle ----------------------------------------------------------------------------------------------------

    protected override void OnMount()
    {
        _hasMounted = true;
        ControllerRef?.Invoke(this);
        SyncWindowWatch();
        StartCaretBlink(initial: true);
        SyncLayoutFromSurface();
    }

    protected override void OnUnmount()
    {
        _hasMounted = false;
        StopFrameLoop();
        StopCaretBlink();
        _tapTimer?.Dispose();
        _tapTimer = null;
        _windowTapTimer?.Dispose();
        _windowTapTimer = null;
        UnsubscribeWindowWatch();
        ReleaseHeld();
    }

    // --- Board & Prop Sync --------------------------------------------------------------------------------------------

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private bool IsFullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;

    private bool HasLitShortcut => Array.IndexOf(_lit, true) >= 0;

    private string ComputeBoardSignature()
    {
        if (Rows is { Count: > 0 } rows)
        {
            var sb = new System.Text.StringBuilder("custom:");
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                sb.Append(r.IsVisible ? '1' : '0');
                sb.Append(r.IsEnabled ? '1' : '0');
                sb.Append('|');
                sb.Append(r.Keys ?? string.Empty);
                sb.Append(';');
            }
            return sb.ToString();
        }
        return $"{(int)Layout}:{(IsMac ? 1 : 0)}:{(ShowsFunctionRow ? 1 : 0)}";
    }

    private int ComputeBindingsHash()
    {
        if (Bindings is null || Bindings.Count == 0) return 0;
        var hc = new HashCode();
        hc.Add(Bindings.Count);
        for (int i = 0; i < Bindings.Count; i++)
        {
            hc.Add(Bindings[i].Gesture, StringComparer.Ordinal);
            hc.Add(Bindings[i].Label, StringComparer.Ordinal);
        }
        return hc.ToHashCode();
    }

    private void EnsureBoardSynced(bool animate)
    {
        // 1. Structural board changes
        string sig = ComputeBoardSignature();
        if (!string.Equals(sig, _lastBoardSignature, StringComparison.Ordinal))
        {
            _lastBoardSignature = sig;
            RebuildBoard(animate && _hasMounted);
        }

        // 2. Shortcut changes
        if (!string.Equals(_lastShortcut, Shortcut, StringComparison.Ordinal))
        {
            _lastShortcut = Shortcut;
            UpdateLit();
        }

        // 3. Bindings or controlled ActiveModifiers changes
        int bindingsHash = ComputeBindingsHash();
        if (bindingsHash != _lastBindingsHash || _lastControlledModifiers != ActiveModifiers)
        {
            _lastBindingsHash = bindingsHash;
            _lastControlledModifiers = ActiveModifiers;
            UpdateBindingLabels();
            UpdateModifierKeyVisuals();
        }

        // 4. MaxLength or controlled Value changes
        if (_lastMaxLength != MaxLength)
        {
            _lastMaxLength = MaxLength;
            _internalValue = CoerceText(_internalValue);
        }
        if (Value is not null && !string.Equals(_lastControlledValue, Value, StringComparison.Ordinal))
        {
            _lastControlledValue = Value;
            string coerced = CoerceText(Value);
            if (!string.Equals(_syncedValue, coerced, StringComparison.Ordinal))
            {
                _syncedValue = coerced;
                _arrivals.Clear();
                _textScroll = 0.0;
                InvalidateSurface();
            }
        }
        else if (Value is null)
        {
            _lastControlledValue = null;
            _syncedValue = _internalValue;
        }

        // 5. Tracking changes
        if (_lastTracking != Tracking)
        {
            _lastTracking = Tracking;
            ReleaseHeld();
            SyncWindowWatch();
        }

        // 6. ShowsText changes
        if (_lastShowsText != ShowsText)
        {
            _lastShowsText = ShowsText;
            if (ShowsText)
            {
                StartCaretBlink(initial: true);
            }
            else
            {
                StopCaretBlink();
            }
            InvalidateSurfaceLayout();
        }
    }

    private KeycapBoard ComputeBoard(out KeycapRow?[] rowOf)
    {
        if (Rows is { Count: > 0 } rows)
        {
            var custom = new List<IReadOnlyList<string>>(rows.Count);
            var owners = new List<KeycapRow?>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (!row.IsVisible) continue;
                var tokens = KeycapKeyboardLayout.Tokens(row.Keys);
                if (tokens.Length > 0)
                {
                    custom.Add(tokens);
                    owners.Add(row);
                }
            }
            if (custom.Count > 0)
            {
                var board = KeycapKeyboardLayout.Custom(custom);
                if (board.Keys.Length > 0)
                {
                    rowOf = owners.ToArray();
                    return board;
                }
            }
        }
        var builtIn = KeycapKeyboardLayout.Board(Layout, IsMac, ShowsFunctionRow);
        rowOf = new KeycapRow?[builtIn.Rows];
        return builtIn;
    }

    private void RebuildBoard(bool animate)
    {
        var board = ComputeBoard(out var rowOf);
        bool morph = animate && IsFullMotion && _metrics.PlateWidth > 0.5;
        if (morph)
        {
            _morphFrom = _plateShown.Width > 0.5f ? _plateShown : new Size((float)_metrics.PlateWidth, (float)_metrics.PlateHeight);
        }

        ReleaseHeld();
        _board = board;
        _rowOf = rowOf;
        _keys = board.Keys;
        int count = _keys.Length;
        _keyRefs = new Ref<Element>[count];
        for (int i = 0; i < count; i++)
        {
            _keyRefs[i] = new Ref<Element>();
        }
        _held = new bool[count];
        _lit = new bool[count];
        _hover = new bool[count];
        _bindingOf = new KeycapBinding?[count];
        _offset = new KeycapTween[count];
        _tint = new KeycapTween[count];
        _legend = new KeycapTween[count];
        _glow = new KeycapTween[count];
        _pointerKey = -1;
        _pointerId = -1;
        _buttonKey = -1;
        _tapKey = -1;
        _windowTapKey = -1;
        _focusedKeyIndex = -1;
        _spaceDown = false;
        _enterDown = false;

        UpdateLit();
        UpdateBindingLabels();
        UpdateModifierKeyVisuals();

        double width = ResolveEffectiveWidth();
        _metrics = KeycapKeyboardPainter.ComputeMetrics(_board, width, KeySize, ShowsText);
        _keyRects = KeycapKeyboardPainter.ComputeKeyRects(_board, _metrics);

        if (morph)
        {
            _morphPending = true;
            _fading = true;
            _fadeStart = _clock;
            _rowOpacity = 0f;
            if (MathF.Abs(_morphFrom.Width - (float)_metrics.PlateWidth) > 0.5f ||
                MathF.Abs(_morphFrom.Height - (float)_metrics.PlateHeight) > 0.5f)
            {
                _morphing = true;
                _morphStart = _clock;
                _plateShown = _morphFrom;
                _morphPending = false;
            }
            EnsureFrameLoop();
        }
        else
        {
            _morphPending = false;
            _morphing = false;
            _fading = false;
            _rowOpacity = 1f;
            _plateShown = new Size((float)_metrics.PlateWidth, (float)_metrics.PlateHeight);
        }

        InvalidateSurfaceLayout();
    }

    private double ResolveEffectiveWidth()
    {
        if (_layoutWidth > 1.0)
        {
            return _layoutWidth;
        }
        double maxW = MaxBoardWidth > 1.0 ? MaxBoardWidth : KeycapKeyboardSkin.DefaultMaxBoardWidth;
        return maxW;
    }

    private void UpdateLit()
    {
        Array.Clear(_lit);
        if (KeycapKeyboardLayout.TryParse(Shortcut, out var modifiers, out var key))
        {
            Light(key);
            if (modifiers.HasFlag(KeyModifiers.Control)) Light(KeycapKeyboardLayout.KeyOf(KeyModifiers.Control));
            if (modifiers.HasFlag(KeyModifiers.Shift)) Light(KeycapKeyboardLayout.KeyOf(KeyModifiers.Shift));
            if (modifiers.HasFlag(KeyModifiers.Alt)) Light(KeycapKeyboardLayout.KeyOf(KeyModifiers.Alt));
            if (modifiers.HasFlag(KeyModifiers.Meta)) Light(KeycapKeyboardLayout.KeyOf(KeyModifiers.Meta));
        }
        InvalidateSurface();

        void Light(PhysicalKey physical)
        {
            int idx = KeycapKeyboardLayout.IndexOf(_keys, physical);
            if (idx >= 0) _lit[idx] = true;
        }
    }

    private void UpdateBindingLabels()
    {
        Array.Clear(_bindingOf);
        if (Bindings is not { Count: > 0 } bindings)
        {
            InvalidateSurface();
            return;
        }
        KeyModifiers held = CurrentModifiers;
        for (int i = 0; i < bindings.Count; i++)
        {
            var binding = bindings[i];
            if (!KeycapKeyboardLayout.TryParse(binding.Gesture, out var modifiers, out var key) || modifiers != held)
            {
                continue;
            }
            int idx = KeycapKeyboardLayout.IndexOf(_keys, key);
            if (idx >= 0 && _bindingOf[idx] is null)
            {
                _bindingOf[idx] = binding;
            }
        }
        InvalidateSurface();
    }

    private KeycapBinding? BindingFor(PhysicalKey key, KeyModifiers modifiers)
    {
        if (Bindings is not { Count: > 0 } bindings) return null;
        for (int i = 0; i < bindings.Count; i++)
        {
            var b = bindings[i];
            if (KeycapKeyboardLayout.TryParse(b.Gesture, out var m, out var k) && k == key && m == modifiers)
            {
                return b;
            }
        }
        return null;
    }

    private bool CanClick(int index)
        => IsClickable && !IsDisabled &&
           (index < 0 || index >= _keys.Length || _keys[index].Row >= _rowOf.Length ||
            _rowOf[_keys[index].Row] is not { IsEnabled: false });

    // --- Key State & Motion -------------------------------------------------------------------------------------------

    private bool IsKeyDown(int index)
        => _held[index] || _pointerKey == index || _buttonKey == index || _tapKey == index || _windowTapKey == index;

    private bool IsLatched(int index)
        => _keys[index].IsModifier && (_sticky & _keys[index].Modifier) != 0;

    private void SetHover(int index, bool hover)
    {
        if (index >= 0 && index < _hover.Length && _hover[index] != hover)
        {
            _hover[index] = hover;
            UpdateKey(index);
        }
    }

    private void UpdateKey(int index)
    {
        if (index < 0 || index >= _keys.Length)
        {
            return;
        }
        ArcMotionLevel level = EffectiveMotionLevel;
        bool instant = !_hasMounted || level != ArcMotionLevel.Full;
        bool down = IsKeyDown(index);
        bool latched = IsLatched(index);
        double now = _clock;

        // Reduced motion removes physical travel; the tint, glow and legend still answer immediately.
        double targetOffset = level == ArcMotionLevel.Reduced
            ? 0.0
            : latched
                ? KeycapKeyboardSkin.LatchDepth
                : down
                    ? KeycapKeyboardSkin.PressDepth
                    : 0.0;
        bool deeper = targetOffset > _offset[index].Value;
        bool changed = _offset[index].Set(
            targetOffset,
            now,
            deeper ? KeycapKeyboardSkin.DownSeconds : KeycapKeyboardSkin.UpSeconds,
            deeper ? KeycapEaseKind.Down : KeycapEaseKind.Up,
            instant);

        bool active = down || latched;
        changed |= _tint[index].Set(
            active ? 1.0 : 0.0,
            now,
            active ? KeycapKeyboardSkin.QuickSeconds : KeycapKeyboardSkin.TintOutSeconds,
            KeycapEaseKind.Fade,
            instant);

        bool lit = active || _hover[index];
        changed |= _legend[index].Set(
            lit ? 1.0 : 0.0,
            now,
            active ? KeycapKeyboardSkin.QuickSeconds : KeycapKeyboardSkin.LegendSeconds,
            KeycapEaseKind.Fade,
            instant);

        bool glowChanged = _glow[index].Set(
            down ? 1.0 : 0.0,
            now,
            down ? KeycapKeyboardSkin.QuickSeconds : KeycapKeyboardSkin.GlowOutSeconds,
            down ? KeycapEaseKind.Linear : KeycapEaseKind.Fade,
            instant);

        if (changed || glowChanged)
        {
            InvalidateSurface();
            if (_offset[index].Active || _tint[index].Active || _legend[index].Active || _glow[index].Active)
            {
                EnsureFrameLoop();
            }
        }

        UpdateRootDataAttributes();
    }

    private bool AnyDown()
    {
        for (int i = 0; i < _keys.Length; i++)
        {
            if (IsKeyDown(i)) return true;
        }
        return false;
    }

    private void UpdateModifiers()
    {
        KeyModifiers next = CurrentModifiers;
        if (next != _lastReportedModifiers)
        {
            _lastReportedModifiers = next;
            OnActiveModifiersChanged?.Invoke(next);
        }
        UpdateBindingLabels();
        UpdateModifierKeyVisuals();
        UpdateRootDataAttributes();
    }

    private void UpdateModifierKeyVisuals()
    {
        for (int i = 0; i < _keys.Length; i++)
        {
            if (_keys[i].IsModifier)
            {
                UpdateKey(i);
            }
        }
    }

    private void UpdateRootDataAttributes()
    {
        if (_rootRef.Current is { } rootEl)
        {
            bool pressing = AnyDown();
            if (_lastAttrPressing != pressing)
            {
                _lastAttrPressing = pressing;
                rootEl.SetAttributeOverride("data-pressing", pressing ? "true" : "false");
            }
            string val = CurrentValue;
            if (!string.Equals(_lastAttrValue, val, StringComparison.Ordinal))
            {
                _lastAttrValue = val;
                rootEl.SetAttributeOverride("data-value", val);
            }
            KeyModifiers mods = CurrentModifiers;
            if (_lastAttrModifiers != mods)
            {
                _lastAttrModifiers = mods;
                rootEl.SetAttributeOverride("data-active-modifiers", mods.ToString());
            }
        }
    }

    // --- Typing & Activation ------------------------------------------------------------------------------------------

    private string CoerceText(string? raw)
    {
        string value = raw ?? string.Empty;
        int max = MaxLength;
        if (max > 0 && value.Length > max)
        {
            int start = value.Length - max;
            if (start < value.Length && char.IsLowSurrogate(value[start]))
            {
                start++;
            }
            value = value[start..];
        }
        return value;
    }

    private void ApplyValue(string nextRaw, int typedCount, bool noteTyping)
    {
        string oldValue = CurrentValue;
        string newValue = CoerceText(nextRaw);

        if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
        {
            int grown = newValue.Length - oldValue.Length;
            for (int i = _arrivals.Count - 1; i >= 0; i--)
            {
                var a = _arrivals[i];
                a.FromEnd += grown;
                if (a.FromEnd <= 0 || a.FromEnd > newValue.Length)
                {
                    _arrivals.RemoveAt(i);
                }
                else
                {
                    _arrivals[i] = a;
                }
            }
            if (typedCount > 0 && IsFullMotion && _hasMounted)
            {
                int added = Math.Min(typedCount, newValue.Length);
                for (int k = added; k >= 1; k--)
                {
                    if (!char.IsWhiteSpace(newValue[newValue.Length - k]))
                    {
                        _arrivals.Add(new KeycapTextArrival { FromEnd = k, Start = _clock });
                    }
                }
                if (_arrivals.Count > 0)
                {
                    EnsureFrameLoop();
                }
            }
            else if (typedCount == 0)
            {
                _arrivals.Clear();
            }

            _internalValue = newValue;
            _syncedValue = newValue;
            _textScroll = 0.0;
            UpdateRootDataAttributes();
            InvalidateSurface();

            OnValueChanged?.Invoke(newValue);
            OnValueChangedDetail?.Invoke(new KeycapKeyboardValueChangedEventArgs(oldValue, newValue));
        }

        if (noteTyping)
        {
            NoteTyping();
        }
    }

    private void TypeText(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        ApplyValue(CurrentValue + text, typedCount: text.Length, noteTyping: true);
    }

    private void DeleteLast()
    {
        string value = CurrentValue;
        if (value.Length > 0)
        {
            int cut = value.Length >= 2 && char.IsLowSurrogate(value[^1]) && char.IsHighSurrogate(value[^2]) ? 2 : 1;
            ApplyValue(value[..^cut], typedCount: 0, noteTyping: true);
        }
        else
        {
            NoteTyping();
        }
    }

    private void RaiseInvoked(KeycapKeyboardKey key, KeyModifiers modifiers)
    {
        string name = KeycapKeyboardLayout.NameOf(key);
        OnKeyInvoked?.Invoke(name);
        OnKeyInvokedDetail?.Invoke(new KeycapKeyInvokedEventArgs(key.Physical, name, modifiers, BindingFor(key.Physical, modifiers)));
    }

    private void Activate(int index, bool raise = true)
    {
        var key = _keys[index];
        var modifiers = CurrentModifiers;
        bool types = (modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) == 0;
        bool shifted = (_sticky & KeyModifiers.Shift) != 0;
        if (types)
        {
            switch (key.Kind)
            {
                case KeycapKind.Character:
                case KeycapKind.Space:
                    TypeText((shifted ? key.ShiftText : key.Text) ?? key.Label);
                    break;
                case KeycapKind.Backspace:
                    DeleteLast();
                    break;
                case KeycapKind.Enter:
                    TypeText("\n");
                    break;
            }
        }
        if (raise)
        {
            RaiseInvoked(key, modifiers);
        }
        // Delete leaves a latched Shift for the next character; every other key consumes held sticky modifiers.
        if (_sticky != KeyModifiers.None && key.Kind != KeycapKind.Backspace)
        {
            _sticky = KeyModifiers.None;
            UpdateModifiers();
        }
    }

    private void Press(int index, bool raise = true)
    {
        var key = _keys[index];
        if (key.Kind == KeycapKind.Shift || (key.IsModifier && Bindings is { Count: > 0 }))
        {
            _sticky ^= key.Modifier;
            UpdateModifiers();
            return;
        }
        if (key.IsModifier)
        {
            return;
        }
        Activate(index, raise);
    }

    private void PointerDownKey(int index, PointerEvent e)
    {
        if (!CanClick(index)) return;
        bool isLeft = e.Button == PointerButtons.Left || (e.Buttons & PointerButtons.Left) != 0 || e.IsSynthetic;
        if (!isLeft) return;

        if (_keyRefs[index].Current is { } keyEl)
        {
            keyEl.SetPointerCapture(e.PointerId);
        }
        _pointerKey = index;
        _pointerId = e.PointerId;
        _pointerModifiers = CurrentModifiers;
        // Key acts on press down; KeyInvoked fires when the pointer lifts over the key.
        Press(index, raise: false);
        UpdateKey(index);
        e.StopPropagation();
    }

    private void PointerUpKey(int index, PointerEvent e)
    {
        if (_pointerKey != index) return;
        bool over = true;
        if (!e.IsSynthetic && _keyRefs[index].Current is { } keyEl)
        {
            var r = keyEl.GetBoundingClientRect();
            over = r.Contains(e.Position);
            if (_pointerId >= 0)
            {
                keyEl.ReleasePointerCapture(_pointerId);
            }
        }
        _pointerKey = -1;
        _pointerId = -1;
        if (over && !_keys[index].IsModifier)
        {
            RaiseInvoked(_keys[index], _pointerModifiers);
        }
        UpdateKey(index);
        e.StopPropagation();
    }

    private void PointerCancelKey(int index)
    {
        if (_pointerKey != index) return;
        if (_pointerId >= 0 && _keyRefs[index].Current is { } keyEl)
        {
            keyEl.ReleasePointerCapture(_pointerId);
        }
        _pointerKey = -1;
        _pointerId = -1;
        UpdateKey(index);
    }

    private void ButtonDown(int index, bool first)
    {
        if (!CanClick(index)) return;
        if (first)
        {
            _buttonKey = index;
            Press(index);
            UpdateKey(index);
        }
        else if (_keys[index].Kind is KeycapKind.Character or KeycapKind.Space or KeycapKind.Backspace)
        {
            Activate(index);
        }
    }

    private void ButtonUp(int index)
    {
        if (_buttonKey == index)
        {
            _buttonKey = -1;
            UpdateKey(index);
        }
    }

    private void Tap(int index)
    {
        if (index < 0 || index >= _keys.Length) return;
        Press(index);
        int previous = _tapKey;
        _tapKey = index;
        UpdateKey(previous);
        UpdateKey(index);

        _tapTimer?.Dispose();
        _tapTimer = null;
        if (Root?.Clock is { } clock)
        {
            int captured = index;
            _tapTimer = clock.Schedule(KeycapKeyboardSkin.TapHold, () =>
            {
                _tapTimer = null;
                if (_tapKey == captured && captured < _keys.Length)
                {
                    _tapKey = -1;
                    UpdateKey(captured);
                }
            });
        }
    }

    // --- Real Keyboard Mirroring & Window Tracking --------------------------------------------------------------------

    private bool HearsOwnEvents => Tracking is KeycapTracking.WhenFocused or KeycapTracking.Window;

    private void SyncWindowWatch()
    {
        UIRoot? target = Tracking == KeycapTracking.Window && _hasMounted ? Root : null;
        if (ReferenceEquals(target, _watchedRoot))
        {
            return;
        }
        UnsubscribeWindowWatch();
        if (target is not null)
        {
            target.Input.PreviewKeyDown += OnRootPreviewKeyDown;
            _watchedRoot = target;
        }
    }

    private void UnsubscribeWindowWatch()
    {
        if (_watchedRoot is not null)
        {
            _watchedRoot.Input.PreviewKeyDown -= OnRootPreviewKeyDown;
            _watchedRoot = null;
        }
    }

    private bool IsInsideKeyboard(Element? el)
    {
        if (el is null || _rootRef.Current is not { } rootEl) return false;
        return rootEl.IsInclusiveAncestorOf(el);
    }

    private void OnRootPreviewKeyDown(KeyEvent e)
    {
        if (!_hasMounted || Tracking != KeycapTracking.Window) return;
        if (IsInsideKeyboard(e.Target)) return;

        // Presses meant for a text field still light their keycap, but never type into the keyboard's text area.
        bool isTextField = e.Target is InputElement;
        int litIndex = KeyDownCore(e, mayType: !isTextField, fromWindow: true);
        if (litIndex >= 0 && !_keys[litIndex].IsModifier && Root?.Clock is { } clock)
        {
            // AwAUI InputManager currently exposes PreviewKeyDown without PreviewKeyUp; auto-release external taps cleanly.
            int prev = _windowTapKey;
            _windowTapKey = litIndex;
            _held[litIndex] = false;
            if (prev >= 0 && prev != litIndex) UpdateKey(prev);
            UpdateKey(litIndex);

            _windowTapTimer?.Dispose();
            int captured = litIndex;
            _windowTapTimer = clock.Schedule(KeycapKeyboardSkin.TapHold, () =>
            {
                _windowTapTimer = null;
                if (_windowTapKey == captured && captured < _keys.Length)
                {
                    _windowTapKey = -1;
                    UpdateKey(captured);
                }
            });
        }
    }

    private void OnRootKeyDown(KeyEvent e)
    {
        if (!HearsOwnEvents || e.DefaultPrevented) return;
        KeyDownCore(e, mayType: true, fromWindow: false);
        if (e.PhysicalKey != PhysicalKey.Tab && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) == 0)
        {
            e.PreventDefault();
        }
    }

    private void OnRootKeyUp(KeyEvent e)
    {
        if (!HearsOwnEvents) return;
        KeyUpCore(e);
    }

    private int KeyDownCore(KeyEvent e, bool mayType, bool fromWindow)
    {
        _lastKeyModifiers = e.Modifiers;
        int index = KeycapKeyboardLayout.IndexOf(_keys, e.PhysicalKey);
        if (index >= 0 && !_held[index])
        {
            _held[index] = true;
            var key = _keys[index];
            if (key.IsModifier)
            {
                _physical |= key.Modifier;
                UpdateModifiers();
            }
            else
            {
                RaiseInvoked(key, CurrentModifiers);
            }
            UpdateKey(index);
        }

        if (!mayType || (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0)
        {
            return index;
        }

        if (e.PhysicalKey == PhysicalKey.Backspace || string.Equals(e.Key, "Backspace", StringComparison.Ordinal))
        {
            DeleteLast();
        }
        else if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.NumpadEnter || string.Equals(e.Key, "Enter", StringComparison.Ordinal))
        {
            TypeText("\n");
        }
        else
        {
            string? printable = ResolvePrintableText(e);
            if (!string.IsNullOrEmpty(printable))
            {
                if ((_sticky & KeyModifiers.Shift) != 0)
                {
                    if (printable.Length == 1)
                    {
                        printable = KeycapKeyboardLayout.CharacterKey(printable[0]).Shifted;
                    }
                    _sticky &= ~KeyModifiers.Shift;
                    UpdateModifiers();
                }
                TypeText(printable);
            }
        }
        return index;
    }

    private static string? ResolvePrintableText(KeyEvent e)
    {
        string? candidate = !string.IsNullOrEmpty(e.Text) ? e.Text : (e.Key.Length == 1 ? e.Key : null);
        if (string.IsNullOrEmpty(candidate)) return null;
        for (int i = 0; i < candidate.Length; i++)
        {
            if (char.IsControl(candidate[i])) return null;
        }
        return candidate;
    }

    private void KeyUpCore(KeyEvent e)
    {
        int index = KeycapKeyboardLayout.IndexOf(_keys, e.PhysicalKey);
        if (index < 0 || !_held[index]) return;
        _held[index] = false;
        if (_keys[index].IsModifier)
        {
            _physical = PhysicalModifiers();
            UpdateModifiers();
        }
        UpdateKey(index);
    }

    private KeyModifiers PhysicalModifiers()
    {
        var modifiers = KeyModifiers.None;
        for (int i = 0; i < _keys.Length; i++)
        {
            if (_held[i]) modifiers |= _keys[i].Modifier;
        }
        return modifiers;
    }

    private void ReleaseHeld()
    {
        if (Array.IndexOf(_held, true) < 0 && _physical == KeyModifiers.None)
        {
            return;
        }
        Array.Clear(_held);
        _physical = KeyModifiers.None;
        UpdateModifiers();
        for (int i = 0; i < _keys.Length; i++)
        {
            UpdateKey(i);
        }
    }

    private void OnTextWheel(WheelEvent e)
    {
        if (!ShowsText) return;
        double lineHeight = _metrics.FontSize * 1.3;
        double maxScroll = Math.Max(0.0, _painter.LastTextContentHeight - _metrics.TextHeight);
        if (maxScroll <= 0.0) return;
        // Negative DeltaY scrolls up toward older lines.
        double delta = Math.Abs(e.DeltaY) < 4.0 ? -e.DeltaY * lineHeight : -e.DeltaY;
        double next = Math.Clamp(_textScroll + delta, 0.0, maxScroll);
        if (Math.Abs(next - _textScroll) > 0.01)
        {
            _textScroll = next;
            InvalidateSurface();
            e.PreventDefault();
        }
    }

    // --- Caret Blink & Frame Loop -------------------------------------------------------------------------------------

    private void NoteTyping()
    {
        _caretVisible = true;
        _caretBlinking = false;
        StopCaretBlink();
        StartCaretBlink(initial: false);
        InvalidateSurface();
    }

    private void StartCaretBlink(bool initial)
    {
        if (!ShowsText || !_hasMounted || !IsFullMotion || Root?.Clock is not { } clock)
        {
            _caretVisible = true;
            return;
        }
        if (_caretTimer is not null) return;
        if (initial) _caretBlinking = true;
        TimeSpan delay = _caretBlinking ? KeycapKeyboardSkin.CaretBlinkHalf : KeycapKeyboardSkin.CaretIdleDelay;
        _caretTimer = clock.Schedule(delay, OnCaretTick);
    }

    private void StopCaretBlink()
    {
        _viewport?.Cancel();
        _caretTimer?.Dispose();
        _caretTimer = null;
    }

    private void OnCaretTick()
    {
        _caretTimer = null;
        if (!_hasMounted || !ShowsText || !IsFullMotion)
        {
            _caretVisible = true;
            InvalidateSurface();
            return;
        }
        if (DemoViewport.Enabled && (_viewport ??= new(_rootRef, () => StartCaretBlink(initial: true))).WaitIfHidden(Root))
            return;

        if (!_caretBlinking)
        {
            _caretBlinking = true;
            StartCaretBlink(initial: false);
            return;
        }
        _caretVisible = !_caretVisible;
        InvalidateSurface();
        StartCaretBlink(initial: false);
    }

    private void EnsureFrameLoop()
    {
        if (_frameTimer is not null || !_hasMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        if (!IsFullMotion)
        {
            SettleMotion();
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _frameTimer = clock.Schedule(FrameStep, OnFrameTick);
    }

    private void StopFrameLoop()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasLastTickTime = false;
    }

    private void OnFrameTick()
    {
        _frameTimer = null;
        if (!_hasMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        if (!IsFullMotion)
        {
            SettleMotion();
            return;
        }

        double dt = _hasLastTickTime
            ? Math.Clamp((clock.Now - _lastTickTime).TotalSeconds, 0.001, 0.05)
            : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;

        bool moving = StepAnimation(dt);
        if (moving)
        {
            _frameTimer = clock.Schedule(FrameStep, OnFrameTick);
        }
    }

    private bool StepAnimation(double seconds)
    {
        _clock += seconds;
        double now = _clock;
        bool moving = false;
        bool dirty = false;

        for (int i = 0; i < _keys.Length; i++)
        {
            bool changed = _offset[i].Step(now) | _tint[i].Step(now) | _legend[i].Step(now) | _glow[i].Step(now);
            dirty |= changed;
            moving |= _offset[i].Active || _tint[i].Active || _legend[i].Active || _glow[i].Active;
        }

        if (_fading)
        {
            double t = (now - _fadeStart) / KeycapKeyboardSkin.RowFadeSeconds;
            _rowOpacity = t >= 1.0 ? 1f : (float)KeycapKeyboardSkin.Ease(KeycapEaseKind.Fade, Math.Max(0.0, t));
            _fading = t < 1.0;
            dirty = true;
            moving |= _fading;
        }

        if (_morphing)
        {
            double t = now - _morphStart;
            if (t >= KeycapKeyboardSkin.MorphSeconds)
            {
                _morphing = false;
                _plateShown = new Size((float)_metrics.PlateWidth, (float)_metrics.PlateHeight);
            }
            else
            {
                double w = KeycapKeyboardSkin.MorphOmega * t;
                double s = 1.0 - Math.Exp(-w) * (1.0 + w);
                _plateShown = new Size(
                    (float)(_morphFrom.Width + (_metrics.PlateWidth - _morphFrom.Width) * s),
                    (float)(_morphFrom.Height + (_metrics.PlateHeight - _morphFrom.Height) * s));
                moving = true;
            }
            dirty = true;
        }

        if (_arrivals.Count > 0)
        {
            for (int i = _arrivals.Count - 1; i >= 0; i--)
            {
                if (now - _arrivals[i].Start >= KeycapKeyboardSkin.ArrivalSeconds)
                {
                    _arrivals.RemoveAt(i);
                }
            }
            dirty = true;
            moving |= _arrivals.Count > 0;
        }

        if (dirty)
        {
            InvalidateSurface();
        }
        return moving;
    }

    private void SettleMotion()
    {
        for (int i = 0; i < _keys.Length; i++)
        {
            _offset[i].Settle();
            _tint[i].Settle();
            _legend[i].Settle();
            _glow[i].Settle();
        }
        _fading = false;
        _rowOpacity = 1f;
        _morphing = false;
        _morphPending = false;
        _plateShown = new Size((float)_metrics.PlateWidth, (float)_metrics.PlateHeight);
        _arrivals.Clear();
        StopFrameLoop();
        InvalidateSurface();
    }

    // --- Surface Measure, Paint & Hit-Overlay Sync --------------------------------------------------------------------

    private void InvalidateSurface()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement surface)
        {
            surface.InvalidatePaint();
        }
    }

    private void InvalidateSurfaceLayout()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement surface)
        {
            surface.InvalidateLayout();
        }
    }

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        EnsureBoardSynced(animate: false);
        double maxW = MaxBoardWidth > 1.0 ? MaxBoardWidth : KeycapKeyboardSkin.DefaultMaxBoardWidth;
        double availW = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 1f
            ? Math.Min(ctx.AvailableWidth, maxW)
            : maxW;

        var m = KeycapKeyboardPainter.ComputeMetrics(_board, availW, KeySize, ShowsText);
        return new Size((float)m.Width, (float)m.TotalHeight);
    }

    private void OnSurfaceContentBoxChanged(Rect rect, float scale)
    {
        if (rect.Width <= 1f) return;
        UpdateLayoutWidth(rect.Width);
    }

    private void SyncLayoutFromSurface()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement surface)
        {
            var r = surface.GetBoundingClientRect();
            if (r.Width > 1f)
            {
                UpdateLayoutWidth(r.Width);
            }
        }
    }

    private void UpdateLayoutWidth(double width)
    {
        if (Math.Abs(width - _layoutWidth) < 0.25 && _keyRects.Length == _keys.Length)
        {
            SyncOverlayPositions();
            return;
        }
        _layoutWidth = width;
        _metrics = KeycapKeyboardPainter.ComputeMetrics(_board, width, KeySize, ShowsText);
        _keyRects = KeycapKeyboardPainter.ComputeKeyRects(_board, _metrics);

        if (_morphPending)
        {
            _morphPending = false;
            if (_morphFrom.Width > 0.5f &&
                (MathF.Abs(_morphFrom.Width - (float)_metrics.PlateWidth) > 0.5f ||
                 MathF.Abs(_morphFrom.Height - (float)_metrics.PlateHeight) > 0.5f))
            {
                _morphing = true;
                _morphStart = _clock;
                EnsureFrameLoop();
            }
        }
        if (!_morphing)
        {
            _plateShown = new Size((float)_metrics.PlateWidth, (float)_metrics.PlateHeight);
        }

        SyncOverlayPositions();
        InvalidateSurface();
    }

    private void SyncOverlayPositions()
    {
        if (_textOverlayRef.Current is { } textEl)
        {
            textEl.SetStyleOverride("width", Px(_metrics.Width));
            textEl.SetStyleOverride("height", Px(_metrics.TextHeight));
        }
        int count = Math.Min(_keyRefs.Length, _keyRects.Length);
        for (int i = 0; i < count; i++)
        {
            if (_keyRefs[i].Current is { } btnEl)
            {
                var r = _keyRects[i];
                btnEl.SetStyleOverride("left", Px(r.X));
                btnEl.SetStyleOverride("top", Px(r.Y));
                btnEl.SetStyleOverride("width", Px(r.Width));
                btnEl.SetStyleOverride("height", Px(r.Height));
            }
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        EnsureBoardSynced(animate: false);
        if (ctx.ContentBox.Width > 1f && Math.Abs(ctx.ContentBox.Width - _layoutWidth) >= 0.25)
        {
            _layoutWidth = ctx.ContentBox.Width;
            _metrics = KeycapKeyboardPainter.ComputeMetrics(_board, _layoutWidth, KeySize, ShowsText);
            _keyRects = KeycapKeyboardPainter.ComputeKeyRects(_board, _metrics);
        }

        ArcDesignTokens tokens = ArcThemeManager.PeekTokens();
        var state = new KeycapPaintState
        {
            Board = _board,
            Metrics = _metrics,
            KeyRects = _keyRects,
            Offsets = _offset,
            Tints = _tint,
            Legends = _legend,
            Glows = _glow,
            Lit = _lit,
            Bindings = _bindingOf,
            HasLitShortcut = HasLitShortcut,
            ShowsText = ShowsText,
            Text = CurrentValue,
            Placeholder = Placeholder ?? string.Empty,
            Arrivals = _arrivals,
            Clock = _clock,
            TextScroll = _textScroll,
            CaretVisible = _caretVisible,
            TextFocused = _textFocused,
            FocusedKeyIndex = _focusedKeyIndex,
            Morphing = _morphing,
            PlateShown = _plateShown,
            RowOpacity = _rowOpacity,
            IsDisabled = IsDisabled,
        };

        _painter.Paint(ctx.DrawingContext, ctx.TextEngine, tokens, AccentColor, state);
    }

    // --- Component Tree -----------------------------------------------------------------------------------------------

    protected override Node Build()
    {
        _ = ArcTheme.Tokens;
        EnsureBoardSynced(animate: true);

        var surface = new DrawingSurface
        {
            Ref = _surfaceRef,
            Class = "block w-full select-none outline-none",
            Measure = MeasureSurface,
            Draw = PaintSurface,
            ClipToBounds = false,
            OnContentBoxChanged = OnSurfaceContentBoxChanged,
        };
        surface.Attributes["data-slot"] = "arc-keycap-keyboard-surface";
        surface.Attributes["aria-hidden"] = "true";

        var overlayChildren = new NodeList(_keys.Length + (ShowsText ? 1 : 0));

        if (ShowsText)
        {
            var textHit = new Div
            {
                Ref = _textOverlayRef,
                Key = "kb-text-overlay",
                TabIndex = IsDisabled ? -1 : 0,
                Class = "absolute top-0 left-0 outline-none select-none cursor-text",
                Style = string.Create(CultureInfo.InvariantCulture, $"width:{_metrics.Width:0.##}px;height:{_metrics.TextHeight:0.##}px;"),
                OnWheel = OnTextWheel,
                OnFocus = _ =>
                {
                    _textFocused = true;
                    InvalidateSurface();
                },
                OnBlur = _ =>
                {
                    _textFocused = false;
                    InvalidateSurface();
                },
            };
            textHit.Attributes["data-slot"] = "arc-keycap-keyboard-text";
            textHit.Attributes["role"] = "textbox";
            textHit.Attributes["aria-readonly"] = "true";
            textHit.Attributes["aria-label"] = "Text typed so far";
            overlayChildren.Add(textHit);
        }

        for (int i = 0; i < _keys.Length; i++)
        {
            int idx = i;
            var key = _keys[i];
            var rect = i < _keyRects.Length ? _keyRects[i] : default;
            bool canClick = CanClick(idx);

            var btn = new UIButton
            {
                Ref = _keyRefs[i],
                Key = string.Create(CultureInfo.InvariantCulture, $"k-{_lastBoardSignature}-{i}"),
                TabIndex = canClick ? 0 : -1,
                Class = canClick
                    ? "absolute m-0 border-0 bg-transparent p-0 outline-none select-none cursor-pointer"
                    : "absolute m-0 border-0 bg-transparent p-0 outline-none select-none pointer-events-none",
                Style = string.Create(
                    CultureInfo.InvariantCulture,
                    $"left:{rect.X:0.##}px;top:{rect.Y:0.##}px;width:{rect.Width:0.##}px;height:{rect.Height:0.##}px;"),
                OnPointerEnter = e =>
                {
                    if (e.PointerType != PointerType.Touch) SetHover(idx, true);
                },
                OnPointerLeave = _ => SetHover(idx, false),
                OnPointerDown = e => PointerDownKey(idx, e),
                OnPointerUp = e => PointerUpKey(idx, e),
                OnPointerCancel = _ => PointerCancelKey(idx),
                OnKeyDown = e =>
                {
                    if (e.Modifiers == KeyModifiers.None &&
                        e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.NumpadEnter or PhysicalKey.Space)
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        bool isSpace = e.PhysicalKey == PhysicalKey.Space;
                        bool first = isSpace ? !_spaceDown : !_enterDown;
                        if (isSpace) _spaceDown = true;
                        else _enterDown = true;
                        ButtonDown(idx, first);
                    }
                },
                OnKeyUp = e =>
                {
                    if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.NumpadEnter or PhysicalKey.Space &&
                        (_spaceDown || _enterDown))
                    {
                        if (e.PhysicalKey == PhysicalKey.Space) _spaceDown = false;
                        else _enterDown = false;
                        e.PreventDefault();
                        e.StopPropagation();
                        if (!_spaceDown && !_enterDown)
                        {
                            ButtonUp(idx);
                        }
                    }
                },
                OnFocus = e =>
                {
                    _focusedKeyIndex = e.Origin == FocusOrigin.Keyboard ? idx : -1;
                    InvalidateSurface();
                },
                OnBlur = _ =>
                {
                    if (_focusedKeyIndex == idx) _focusedKeyIndex = -1;
                    if (_spaceDown || _enterDown)
                    {
                        _spaceDown = false;
                        _enterDown = false;
                        ButtonUp(idx);
                    }
                    InvalidateSurface();
                },
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-keycap-keyboard-key";
            btn.Attributes["data-key"] = key.Physical != PhysicalKey.Unknown ? key.Physical.ToString() : key.Label;
            btn.Attributes["data-row"] = key.Row.ToString(CultureInfo.InvariantCulture);
            btn.Attributes["aria-label"] = key.AccessibleName;
            overlayChildren.Add(btn);
        }

        var root = new Div
        {
            Ref = _rootRef,
            TabIndex = -1,
            Style = string.Create(CultureInfo.InvariantCulture, $"max-width:{(MaxBoardWidth > 1.0 ? MaxBoardWidth : KeycapKeyboardSkin.DefaultMaxBoardWidth):0.##}px;"),
            OnKeyDown = OnRootKeyDown,
            OnKeyUp = OnRootKeyUp,
            OnFocusOut = e =>
            {
                if (Tracking == KeycapTracking.WhenFocused && !IsInsideKeyboard(e.RelatedTarget))
                {
                    ReleaseHeld();
                }
            },
            Children = [surface, .. overlayChildren],
        };
        root.Attributes["role"] = "group";
        root.Attributes["aria-label"] = string.IsNullOrEmpty(Label) ? "Keyboard" : Label;
        root.Attributes["data-layout"] = Rows is { Count: > 0 } ? "custom" : Layout.ToString().ToLowerInvariant();
        root.Attributes["data-platform"] = IsMac ? "mac" : "windows";
        root.Attributes["data-pressing"] = AnyDown() ? "true" : "false";
        root.Attributes["data-value"] = CurrentValue;
        root.Attributes["data-active-modifiers"] = CurrentModifiers.ToString();

        return ArcSpecialParts.Style(
            root,
            "arc-keycap-keyboard",
            "relative block w-full select-none outline-none",
            Class,
            Rest);
    }

    private static string Px(double value) => string.Create(CultureInfo.InvariantCulture, $"{value:0.##}px");
}
