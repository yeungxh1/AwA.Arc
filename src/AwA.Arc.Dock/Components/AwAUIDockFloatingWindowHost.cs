using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Dock;

/// <summary>
/// Built-in <see cref="IDockFloatingWindowHost"/> backed by AwAUI's cross-platform <see cref="WindowManager"/>
/// and <see cref="Window"/>. Lifts <see cref="DockFloatingMode.Window"/> (and <see cref="DockFloatingMode.Auto"/>
/// on multi-window desktop hosts) dock containers into real independent OS windows with automatic Arc theme
/// synchronization, two-way bounds/activation/close tracking, and one-click redocking back into the main workspace.
/// </summary>
public sealed class AwAUIDockFloatingWindowHost : IDockFloatingWindowHost, IDisposable
{
    private readonly Func<WindowManager?> _windowManagerProvider;
    private readonly Func<Window?>? _ownerWindowProvider;
    private readonly Dictionary<string, NativeWindowHandle> _handles = new(StringComparer.Ordinal);
    private bool _disposed;

    /// <summary>
    /// Creates a floating window host that dynamically resolves <see cref="WindowManager"/> (defaulting to
    /// <see cref="Application.Current"/>'s <see cref="Application.WindowManager"/>).
    /// </summary>
    /// <param name="windowManagerProvider">Optional resolver for the active <see cref="WindowManager"/>.</param>
    /// <param name="ownerWindowProvider">Optional resolver for the main/owner <see cref="Window"/>.</param>
    /// <param name="attachToOwnerWindow">When <c>true</c> (default), floating OS windows are owned by the main window; set <c>false</c> for fully unowned top-level windows.</param>
    public AwAUIDockFloatingWindowHost(
        Func<WindowManager?>? windowManagerProvider = null,
        Func<Window?>? ownerWindowProvider = null,
        bool attachToOwnerWindow = true)
    {
        _windowManagerProvider = windowManagerProvider ?? (() => Application.Current?.WindowManager);
        _ownerWindowProvider = ownerWindowProvider;
        AttachToOwnerWindow = attachToOwnerWindow;
    }

    /// <summary>Creates a floating window host bound to an explicit <paramref name="windowManager"/>.</summary>
    public AwAUIDockFloatingWindowHost(
        WindowManager windowManager,
        Window? ownerWindow = null,
        bool attachToOwnerWindow = true)
        : this(
            () => windowManager ?? throw new ArgumentNullException(nameof(windowManager)),
            ownerWindow is not null ? () => ownerWindow : null,
            attachToOwnerWindow)
    {
        ArgumentNullException.ThrowIfNull(windowManager);
    }

    /// <summary>When <c>true</c>, popped-out floating windows are owned by the main window.</summary>
    public bool AttachToOwnerWindow { get; set; }

    /// <inheritdoc />
    public bool SupportsNativeWindows => !_disposed && ResolveWindowManager() is { SupportsMultipleWindows: true };

    /// <summary>Looks up the underlying <see cref="Window"/> currently hosting <paramref name="floatId"/>, if open.</summary>
    public bool TryGetWindow(string floatId, out Window? window)
    {
        if (!string.IsNullOrEmpty(floatId) && _handles.TryGetValue(floatId, out var handle) && !handle.Window.IsClosed)
        {
            window = handle.Window;
            return true;
        }
        window = null;
        return false;
    }

    /// <inheritdoc />
    public IDockFloatingWindowHandle OpenOrUpdate(
        DockFloat dockFloat,
        DockWorkspace workspace,
        Func<Node> contentFactory,
        Action onRedock,
        Action onClose)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(dockFloat);
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(contentFactory);
        ArgumentNullException.ThrowIfNull(onRedock);
        ArgumentNullException.ThrowIfNull(onClose);

        var manager = ResolveWindowManager()
            ?? throw new InvalidOperationException("No AwAUI WindowManager is available to host native floating dock windows.");
        if (!manager.SupportsMultipleWindows)
        {
            throw new PlatformNotSupportedException("The active AwAUI WindowManager does not support multiple native windows.");
        }

        if (_handles.TryGetValue(dockFloat.Id, out var existing) && !existing.Window.IsClosed)
        {
            existing.UpdateContent(dockFloat.Title, contentFactory, onRedock, onClose);
            return existing;
        }

        var owner = ResolveOwnerWindow(manager);
        var handle = new NativeWindowHandle(
            this,
            manager,
            AttachToOwnerWindow ? owner : null,
            dockFloat,
            workspace,
            contentFactory,
            onRedock,
            onClose);
        _handles[dockFloat.Id] = handle;
        handle.Show();
        return handle;
    }

    /// <inheritdoc />
    public void Close(string floatId)
    {
        if (string.IsNullOrEmpty(floatId)) return;
        if (_handles.Remove(floatId, out var handle))
        {
            handle.CloseProgrammatically();
        }
    }

    /// <summary>Closes all open native floating windows hosted by this instance.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_handles.Count == 0) return;
        var copy = new List<NativeWindowHandle>(_handles.Values);
        _handles.Clear();
        for (int i = 0; i < copy.Count; i++)
        {
            copy[i].CloseProgrammatically();
        }
    }

    internal void RemoveHandle(string floatId, NativeWindowHandle handle)
    {
        if (_handles.TryGetValue(floatId, out var current) && ReferenceEquals(current, handle))
        {
            _handles.Remove(floatId);
        }
    }

    private WindowManager? ResolveWindowManager() => _windowManagerProvider();

    private Window? ResolveOwnerWindow(WindowManager manager)
    {
        var explicitOwner = _ownerWindowProvider?.Invoke();
        if (explicitOwner is { IsShown: true, IsClosed: false }) return explicitOwner;
        var active = manager.ActiveWindow;
        if (active is { IsShown: true, IsClosed: false }) return active;
        var main = manager.MainWindow;
        if (main is { IsShown: true, IsClosed: false }) return main;
        return null;
    }

    internal sealed class NativeWindowHandle : IDockFloatingWindowHandle
    {
        private readonly AwAUIDockFloatingWindowHost _host;
        private readonly WindowManager _manager;
        private readonly Window? _owner;
        private readonly DockFloat _dockFloat;
        private readonly DockWorkspace _workspace;
        private readonly State<int> _revision = new(0);
        private Func<Node> _contentFactory;
        private Action _onRedock;
        private Action _onClose;
        private bool _closingProgrammatically;
        private bool _syncingFromModel;
        private bool _themeAttached;
        private bool _disposed;

        public NativeWindowHandle(
            AwAUIDockFloatingWindowHost host,
            WindowManager manager,
            Window? owner,
            DockFloat dockFloat,
            DockWorkspace workspace,
            Func<Node> contentFactory,
            Action onRedock,
            Action onClose)
        {
            _host = host;
            _manager = manager;
            _owner = owner;
            _dockFloat = dockFloat;
            _workspace = workspace;
            _contentFactory = contentFactory;
            _onRedock = onRedock;
            _onClose = onClose;

            var initialAppearance = ArcThemeManager.Peek().Appearance;
            var options = new WindowOptions
            {
                Title = dockFloat.Title,
                Size = new Size((float)Math.Max(DockFloat.MinWidth, dockFloat.Width), (float)Math.Max(DockFloat.MinHeight, dockFloat.Height)),
                MinWidth = DockFloat.MinWidth,
                MinHeight = DockFloat.MinHeight,
                Resizable = true,
                StartupLocation = WindowStartupLocation.Manual,
                Position = new Point((float)dockFloat.X, (float)dockFloat.Y),
                Theme = initialAppearance == ArcAppearance.Dark ? WindowTheme.Dark : WindowTheme.Light,
            };

            Window = new Window(options)
            {
                Key = "arc-dock-float:" + dockFloat.Id,
                Tag = dockFloat,
                Content = new DockNativeFloatingChrome
                {
                    FloatId = dockFloat.Id,
                    Revision = _revision,
                    TitleProvider = () => _dockFloat.Title,
                    ContentFactoryProvider = () => _contentFactory,
                    RedockProvider = () => _onRedock,
                },
            };

            Window.Opened += OnWindowOpened;
            Window.PositionChanged += OnWindowPositionChanged;
            Window.Activated += OnWindowActivated;
            Window.Closed += OnWindowClosed;
            ArcThemeManager.Changed += OnThemeChanged;
        }

        public string FloatId => _dockFloat.Id;

        public Window Window { get; }

        public void Show()
        {
            if (Window.IsClosed) return;
            if (_owner is { IsShown: true, IsClosed: false })
            {
                _manager.Show(Window, _owner);
            }
            else
            {
                _manager.Show(Window);
            }
            AttachThemeIfReady();
        }

        public void UpdateContent(string title, Func<Node> contentFactory, Action onRedock, Action onClose)
        {
            _contentFactory = contentFactory;
            _onRedock = onRedock;
            _onClose = onClose;
            if (!Window.IsClosed)
            {
                UpdateTitle(title);
                _revision.Value = _revision.Peek() + 1;
            }
        }

        public void UpdateBounds(double x, double y, double width, double height)
        {
            if (Window.IsClosed) return;
            _syncingFromModel = true;
            try
            {
                double clampedW = Math.Max(DockFloat.MinWidth, width);
                double clampedH = Math.Max(DockFloat.MinHeight, height);
                var currentSize = Window.ClientSize;
                if (Math.Abs(currentSize.Width - clampedW) > 0.5 || Math.Abs(currentSize.Height - clampedH) > 0.5)
                {
                    Window.Resize(new Size((float)clampedW, (float)clampedH));
                }

                var currentPos = Window.Position;
                if (double.IsFinite(x) && double.IsFinite(y)
                    && (Math.Abs(currentPos.X - x) > 0.5 || Math.Abs(currentPos.Y - y) > 0.5))
                {
                    Window.Position = new Point((float)x, (float)y);
                }
            }
            finally
            {
                _syncingFromModel = false;
            }
        }

        public void UpdateTitle(string title)
        {
            if (Window.IsClosed) return;
            string next = title ?? "";
            if (!string.Equals(Window.Title, next, StringComparison.Ordinal))
            {
                Window.Title = next;
            }
        }

        public void BringToFront()
        {
            if (!Window.IsClosed) Window.BringToFront();
        }

        public void Focus()
        {
            if (!Window.IsClosed) Window.Activate();
        }

        public void CloseProgrammatically()
        {
            if (_disposed) return;
            _closingProgrammatically = true;
            UnsubscribeEvents();
            if (!Window.IsClosed)
            {
                Window.Close();
            }
            _disposed = true;
        }

        public void Dispose()
        {
            _host.RemoveHandle(FloatId, this);
            CloseProgrammatically();
        }

        private void OnWindowOpened(Window _) => AttachThemeIfReady();

        private void AttachThemeIfReady()
        {
            if (_themeAttached || Window.IsClosed) return;
            if (Window.Host is { } host)
            {
                _themeAttached = true;
                ArcTheme.Attach(host.Root);
            }
        }

        private void OnThemeChanged(ArcThemeState state)
        {
            if (Window.IsClosed) return;
            Window.Theme = state.Appearance == ArcAppearance.Dark ? WindowTheme.Dark : WindowTheme.Light;
        }

        private void OnWindowPositionChanged(Window w)
        {
            if (_syncingFromModel || w.IsClosed) return;
            var pos = w.Position;
            var size = w.ClientSize;
            _dockFloat.SetBoundsQuiet(pos.X, pos.Y, size.Width, size.Height);
        }

        private void OnWindowActivated(Window _)
        {
            if (_closingProgrammatically) return;
            var floats = _workspace.Floats;
            for (int i = 0; i < floats.Count; i++)
            {
                if (ReferenceEquals(floats[i], _dockFloat))
                {
                    _workspace.BringFloatToFront(_dockFloat);
                    break;
                }
            }
        }

        private void OnWindowClosed(Window _)
        {
            UnsubscribeEvents();
            _host.RemoveHandle(FloatId, this);
            _disposed = true;
            if (!_closingProgrammatically)
            {
                _onClose();
            }
        }

        private void UnsubscribeEvents()
        {
            Window.Opened -= OnWindowOpened;
            Window.PositionChanged -= OnWindowPositionChanged;
            Window.Activated -= OnWindowActivated;
            Window.Closed -= OnWindowClosed;
            ArcThemeManager.Changed -= OnThemeChanged;
        }
    }
}

/// <summary>Root component mounted inside a native OS floating dock window, providing a compact redock bar and live content.</summary>
internal sealed partial class DockNativeFloatingChrome : Component
{
    public string FloatId { get; set; } = "";
    public State<int>? Revision { get; set; }
    public Func<string>? TitleProvider { get; set; }
    public Func<Func<Node>>? ContentFactoryProvider { get; set; }
    public Func<Action>? RedockProvider { get; set; }

    private double _lastBarClickMs;
    private bool _hasLastBarClick;

    protected override Node Build()
    {
        _ = Revision?.Value;
        string title = TitleProvider?.Invoke() ?? "Floating Window";
        Node content = ContentFactoryProvider?.Invoke()?.Invoke() ?? new Div { Class = "flex-1" };

        var redockBtn = ArcDockParts.ActionButton(
            ArcDockParts.RedockGlyph,
            "Redock " + title,
            _ => RedockProvider?.Invoke()?.Invoke(),
            "arc-dock-native-redock");

        var header = new Div
        {
            Class = "flex h-8 shrink-0 items-center justify-between gap-2 border-b border-border bg-surface-muted/85 px-2.5 select-none",
            OnPointerDown = e =>
            {
                if (e.Button != PointerButtons.Left) return;
                double now = e.Timestamp.TotalMilliseconds;
                bool doubleClick = _hasLastBarClick && now - _lastBarClickMs <= 380;
                _hasLastBarClick = true;
                _lastBarClickMs = now;
                if (doubleClick)
                {
                    RedockProvider?.Invoke()?.Invoke();
                }
            },
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 items-center gap-1.5",
                    Children =
                    [
                        ArcDockParts.Glyph(ArcIcons.GripHorizontal, "size-3.5 shrink-0 text-muted pointer-events-none"),
                        new UIText(title) { Class = "truncate text-xs font-semibold text-foreground" },
                    ],
                },
                new Div
                {
                    Class = "flex shrink-0 items-center gap-0.5",
                    OnPointerDown = e => e.StopPropagation(),
                    Children = [redockBtn],
                },
            ],
        };
        header.Attributes["data-slot"] = "arc-dock-native-header";
        header.Attributes["data-float-id"] = FloatId;

        var body = new Div
        {
            Class = "flex min-h-0 min-w-0 flex-1 flex-col overflow-hidden bg-surface p-1",
            Children = [content],
        };
        body.Attributes["data-slot"] = "arc-dock-native-body";

        var root = new Div
        {
            Class = "flex h-full w-full min-h-0 min-w-0 flex-col overflow-hidden bg-background text-foreground",
            Children = [header, body],
        };
        root.Attributes["data-slot"] = "arc-dock-native-window";
        root.Attributes["data-float-id"] = FloatId;
        return root;
    }
}
