// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Connects to a compositor, binds the globals windows need and routes seat input to windows.</summary>
internal sealed partial class WaylandClient : IDisposable
{
    /// <summary>The clipboard manager interface name.</summary>
    internal const string DataDeviceManagerInterface = "wl_data_device_manager";

    /// <summary>The newest wl_compositor version used, which adds preferred buffer scale.</summary>
    private const uint CompositorVersion = 6;

    /// <summary>The newest wl_shm version used.</summary>
    private const uint ShmVersion = 1;

    /// <summary>The newest xdg_wm_base version used.</summary>
    private const uint WmBaseVersion = 6;

    /// <summary>The newest wl_seat version used, which adds high-resolution wheel events.</summary>
    private const uint SeatVersion = 8;

    /// <summary>The newest data-device manager version used.</summary>
    private const uint DataDeviceManagerVersion = 3;

    /// <summary>The newest wl_output version used, which adds the scale event.</summary>
    private const uint OutputVersion = 3;

    /// <summary>The key repeat rate used until the compositor reports one.</summary>
    private const int DefaultRepeatRate = 25;

    /// <summary>The key repeat delay used until the compositor reports one, in milliseconds.</summary>
    private const int DefaultRepeatDelay = 600;

    /// <summary>The surface id used when no window has the focus.</summary>
    private const uint NoSurface = 0;

    /// <summary>Maps surface ids to the window that owns them.</summary>
    private readonly Dictionary<uint, WaylandWindow> _windows = [];

    /// <summary>The advertised globals by interface name, keeping the first of each.</summary>
    private readonly Dictionary<string, (uint Name, uint Version)> _globals = [];

    /// <summary>The currently advertised seat globals by registry name.</summary>
    private readonly Dictionary<uint, uint> _seats = [];

    /// <summary>Produces text for key presses from the compositor's keymap.</summary>
    private readonly XkbKeyboard _xkb = new();

    /// <summary>The version each bound global was bound at, by interface name.</summary>
    private readonly Dictionary<string, uint> _boundVersions = [];

    /// <summary>The modifier keys currently held, by evdev code.</summary>
    private readonly HashSet<uint> _heldModifierKeys = [];

    /// <summary>Whether initial global discovery has completed.</summary>
    private readonly bool _seatBindingEnabled;

    /// <summary>The clipboard, created on first use.</summary>
    private WaylandClipboard? _clipboard;

    /// <summary>The data-device manager, shared across seat replacements.</summary>
    private WlDataDeviceManager? _clipboardManager;

    /// <summary>Whether clipboard creation has been attempted.</summary>
    private bool _clipboardCreated;

    /// <summary>The optional foreign-surface exporter, bound on first use.</summary>
    private XdgExporter? _exporter;

    /// <summary>The optional GPU buffer importer.</summary>
    private ZwpLinuxDmabuf? _dmabuf;

    /// <summary>The text input protocol state of the seat, created on first use.</summary>
    private WaylandTextInput? _textInput;

    /// <summary>The manager that creates the text input of the seat.</summary>
    private ZwpTextInputManagerV3? _textInputManager;

    /// <summary>The pointer associated with the current seat capability.</summary>
    private WlPointer? _pointer;

    /// <summary>The keyboard associated with the current seat capability.</summary>
    private WlKeyboard? _keyboard;

    /// <summary>The negotiated version of the bound seat and its devices.</summary>
    private uint _seatVersion;

    /// <summary>The registry name of the bound seat, or zero when none is bound.</summary>
    private uint _seatName;

    /// <summary>The surface holding pointer focus.</summary>
    private uint _pointerSurface;

    /// <summary>The surface holding keyboard focus.</summary>
    private uint _keyboardSurface;

    /// <summary>The XKB modifier mask that the compositor reported last: the depressed, latched and locked modifiers.</summary>
    private uint _modifierMask;

    /// <summary>Initializes a new instance of the <see cref="WaylandClient"/> class over a connection.</summary>
    /// <param name="connection">The connected compositor.</param>
    internal WaylandClient(WaylandConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        Connection = connection;
        Registry = connection.Display.GetRegistry();
        Registry.GlobalAdded = OnGlobalAdded;
        Registry.GlobalRemoved = OnGlobalRemoved;
        connection.Roundtrip();
        Compositor = Bind("wl_compositor"u8, "wl_compositor", CompositorVersion, static c => new WlCompositor(c));
        Shm = Bind("wl_shm"u8, "wl_shm", ShmVersion, static c => new WlShm(c));
        WmBase = Bind("xdg_wm_base"u8, "xdg_wm_base", WmBaseVersion, static c => new XdgWmBase(c));
        _seatBindingEnabled = true;
        BindSeat();
        connection.Roundtrip();

        // The seat's devices are requested while its capabilities are handled, so their first events need one more round trip.
        connection.Roundtrip();
    }

    /// <summary>Occurs when the compositor reports a change to an output, the key repeat or the devices of the seat, which the system metrics follow.</summary>
    internal event EventHandler? MetricsChanged;

    /// <summary>Occurs when the compositor sends a keymap, or the layout of the keyboard changes.</summary>
    internal event EventHandler? KeyboardLayoutChanged
    {
        add => _xkb.LayoutChanged += value;
        remove => _xkb.LayoutChanged -= value;
    }

    /// <summary>Gets the compositor connection.</summary>
    internal WaylandConnection Connection { get; }

    /// <summary>Gets the global registry.</summary>
    internal WlRegistry Registry { get; }

    /// <summary>Gets the compositor global.</summary>
    internal WlCompositor Compositor { get; }

    /// <summary>Gets the shared memory global.</summary>
    internal WlShm Shm { get; }

    /// <summary>Gets the desktop shell global.</summary>
    internal XdgWmBase WmBase { get; }

    /// <summary>Gets the seat, or null when the compositor offers none.</summary>
    internal WlSeat? Seat { get; private set; }

    /// <summary>Gets a value indicating whether the seat offers a pointer.</summary>
    internal bool HasPointer => _pointer is not null;

    /// <summary>Gets a value indicating whether the seat offers a keyboard.</summary>
    internal bool HasKeyboard => _keyboard is not null;

    /// <summary>Gets the names of the layouts of the keymap of the compositor, such as "English (US)"; empty before the compositor sent a keymap.</summary>
    internal IReadOnlyList<string> KeyboardLayouts => _xkb.Layouts;

    /// <summary>Gets the index in <see cref="KeyboardLayouts"/> of the layout in use.</summary>
    internal int KeyboardGroup => _xkb.Group;

    /// <summary>Gets a value indicating whether the compositor's keymap loaded so keys produce text.</summary>
    internal bool CanProduceText => _xkb.IsLoaded;

    /// <summary>Gets the key repeat rate in keys per second, or zero when repeat is disabled.</summary>
    internal int RepeatRate { get; private set; } = DefaultRepeatRate;

    /// <summary>Gets the delay before key repeat starts, in milliseconds.</summary>
    internal int RepeatDelay { get; private set; } = DefaultRepeatDelay;

    /// <summary>Gets the held modifier flags in the host packet encoding: alt 1, control 2, shift 4, super 8.</summary>
    internal uint Modifiers { get; private set; }

    /// <summary>Gets or sets the filter that sees key events before the focused window, or null to send them to the window directly.</summary>
    internal IWaylandKeyFilter? KeyFilter { get; set; }

    /// <summary>Gets the surface that has keyboard focus, or zero.</summary>
    internal uint KeyboardSurface => _keyboardSurface;

    /// <inheritdoc />
    public void Dispose()
    {
        _cursorBuffers?.Dispose();
        _xkb.Dispose();
        Connection.Dispose();
    }

    /// <summary>Connects using the process environment.</summary>
    /// <returns>The client.</returns>
    internal static WaylandClient Connect() => new(WaylandConnection.Connect());

    /// <summary>Gives a window a key event that a <see cref="KeyFilter"/> took and did not consume.</summary>
    /// <param name="window">The window.</param>
    /// <param name="key">The key event.</param>
    internal static void Deliver(WaylandWindow window, in WaylandKeyEvent key)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.OnKey(key.EvdevCode, key.Pressed, key.Modifiers, key.Scalar, key.DeadAccent);
    }

    /// <summary>Finds the window of a surface.</summary>
    /// <param name="surfaceId">The surface id.</param>
    /// <returns>The window, or null when no window owns the surface.</returns>
    internal WaylandWindow? FindWindow(uint surfaceId) => _windows.GetValueOrDefault(surfaceId);

    /// <summary>Registers a window so input for its surface reaches it.</summary>
    /// <param name="surfaceId">The window's surface id.</param>
    /// <param name="window">The window.</param>
    internal void Attach(uint surfaceId, WaylandWindow window) => _windows[surfaceId] = window;

    /// <summary>Determines whether keyboard focus belongs to a window or one of its popups.</summary>
    /// <param name="window">The prospective dialog owner.</param>
    /// <returns>True when focused, false for another live top-level, or null when focus is indeterminate.</returns>
    internal bool? HasDialogOwnerFocus(WaylandWindow window)
    {
        if (!HasSingleKeyboardSeat() ||
            !IsAttached(window) || KeyboardWindow() is not { } focused)
        {
            return null;
        }

        var found = false;
        var remaining = _windows.Count;
        for (WaylandWindow? current = focused; current is not null; current = current.Owner)
        {
            if (remaining == 0 || !IsAttached(current))
            {
                return null;
            }

            remaining--;
            found |= ReferenceEquals(current, window);
        }

        if (found)
        {
            return true;
        }

        return window.Owner is null ? false : null;
    }

    /// <summary>Removes a window.</summary>
    /// <param name="surfaceId">The window's surface id.</param>
    internal void Detach(uint surfaceId)
    {
        if (_keyboardSurface == surfaceId)
        {
            OnKeyboardLeft(surfaceId);
        }

        _ = _windows.Remove(surfaceId);
        _textInput?.Forget(surfaceId);
        _pointerSurface = _pointerSurface == surfaceId ? NoSurface : _pointerSurface;
    }

    /// <summary>Binds a global when the compositor offers it.</summary>
    /// <typeparam name="T">The object type.</typeparam>
    /// <param name="interfaceBytes">The UTF-8 interface name.</param>
    /// <param name="interfaceName">The interface name.</param>
    /// <param name="wanted">The newest version this client supports.</param>
    /// <param name="create">Creates the object for the new id.</param>
    /// <param name="created">The bound object.</param>
    /// <returns>Whether the compositor offers the global.</returns>
    internal bool TryBindGlobal<T>(ReadOnlySpan<byte> interfaceBytes, string interfaceName, uint wanted, Func<WaylandConnection, T> create, out T created)
        where T : WaylandObject
    {
        if (!_globals.TryGetValue(interfaceName, out var global))
        {
            created = default!;
            return false;
        }

        created = Connection.Add(create(Connection));
        var version = Math.Min(global.Version, wanted);
        Registry.Bind(global.Name, interfaceBytes, version, created);
        _boundVersions[interfaceName] = version;
        return true;
    }

    /// <summary>Gets the version at which a global was bound.</summary>
    /// <param name="interfaceName">The interface name.</param>
    /// <returns>The bound version, or zero when the global was not bound.</returns>
    internal uint BoundVersion(string interfaceName) => _boundVersions.GetValueOrDefault(interfaceName);

    /// <summary>Binds the optional DMA-BUF global and consumes its advertised format pairs.</summary>
    /// <returns>The manager, or null when the compositor cannot import DMA-BUFs.</returns>
    internal ZwpLinuxDmabuf? GetDmaBufferManager()
    {
        if (_dmabuf is null && TryBindGlobal("zwp_linux_dmabuf_v1"u8, ZwpLinuxDmabuf.InterfaceName, ZwpLinuxDmabuf.Version, static connection => new ZwpLinuxDmabuf(connection), out var manager))
        {
            _dmabuf = manager;
            Connection.Roundtrip();
        }

        return _dmabuf;
    }

    /// <summary>Gets the clipboard, or null when the compositor offers no data device.</summary>
    /// <returns>The clipboard.</returns>
    internal WaylandClipboard? GetClipboard()
    {
        if (_clipboardCreated)
        {
            return _clipboard;
        }

        _clipboardCreated = true;
        var seat = Seat;
        var clipboard = WaylandClipboard.TryCreate(this);
        if (!ReferenceEquals(seat, Seat))
        {
            clipboard?.Retire();
            return null;
        }

        _clipboard = clipboard;
        return _clipboard;
    }

    /// <summary>Gets the shared data-device manager when advertised.</summary>
    /// <returns>The manager, or null when unavailable.</returns>
    internal WlDataDeviceManager? GetClipboardManager()
    {
        if (_clipboardManager is null && TryBindGlobal("wl_data_device_manager"u8, DataDeviceManagerInterface, DataDeviceManagerVersion, static c => new WlDataDeviceManager(c), out var manager))
        {
            _clipboardManager = manager;
        }

        return _clipboardManager;
    }

    /// <summary>Gets the text input of the seat, which sends input method state and receives preedit and commit text.</summary>
    /// <returns>The text input, or null when the compositor offers no text input protocol or no seat.</returns>
    internal WaylandTextInput? GetTextInput()
    {
        if (_textInput is not null || Seat is not { } seat)
        {
            return _textInput;
        }

        if (_textInputManager is null && TryBindGlobal("zwp_text_input_manager_v3"u8, ZwpTextInputManagerV3.InterfaceName, 1, static c => new ZwpTextInputManagerV3(c), out var manager))
        {
            _textInputManager = manager;
        }

        if (_textInputManager is null)
        {
            return null;
        }

        _textInput = new(_textInputManager.GetTextInput(seat));
        if (_keyboardSurface != NoSurface)
        {
            _textInput.Focus(_keyboardSurface);
        }

        return _textInput;
    }

    /// <summary>Gets the optional foreign-surface exporter.</summary>
    /// <returns>The exporter, or null when unavailable.</returns>
    internal XdgExporter? GetExporter()
    {
        if (_exporter is null && TryBindGlobal("zxdg_exporter_v2"u8, "zxdg_exporter_v2", 1, static c => new XdgExporter(c), out var exporter))
        {
            _exporter = exporter;
        }

        return _exporter;
    }

    /// <summary>Gets the text a key produces with no modifiers held, in the compositor's current layout.</summary>
    /// <param name="evdevCode">The Linux key code.</param>
    /// <returns>The Unicode scalar, or zero.</returns>
    internal uint TextFor(uint evdevCode) => _xkb.Utf32(evdevCode);

    /// <summary>Processes pending compositor events without blocking.</summary>
    /// <returns><see langword="true"/> when any event was handled.</returns>
    internal bool Pump() => Connection.Pump(0);

    /// <summary>Checks that exactly one advertised seat is bound with a keyboard.</summary>
    /// <returns>Whether the keyboard can identify the client's focus.</returns>
    private bool HasSingleKeyboardSeat() => _seats.Count == 1 && Seat is not null &&
        _seats.ContainsKey(_seatName) && _keyboard is not null;

    /// <summary>Checks that the window is still open and registered on this connection.</summary>
    /// <param name="window">The window to check.</param>
    /// <returns>Whether the window is live and attached.</returns>
    private bool IsAttached(WaylandWindow window) => window.IsOpen &&
        _windows.TryGetValue(window.SurfaceId, out var attached) && ReferenceEquals(window, attached);

    /// <summary>Records an advertised global and binds outputs as they appear.</summary>
    /// <param name="name">The numeric name.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="version">The advertised version.</param>
    private void OnGlobalAdded(uint name, string interfaceName, uint version)
    {
        _ = _globals.TryAdd(interfaceName, (name, version));
        if (interfaceName == "wl_seat")
        {
            _ = _seats.TryAdd(name, version);
            if (_seatBindingEnabled && Seat is null)
            {
                BindSeat();
            }

            return;
        }

        if (interfaceName == DataDeviceManagerInterface && _clipboard is null)
        {
            _clipboardCreated = false;
        }

        if (interfaceName == ZxdgOutputManagerV1.InterfaceName)
        {
            AttachLogicalGeometryToOutputs();
            return;
        }

        if (interfaceName == "wl_output")
        {
            AddOutput(name, version);
        }
    }

    /// <summary>Forgets a withdrawn global so a later lazy bind does not use its stale name.</summary>
    /// <param name="name">The numeric name.</param>
    private void OnGlobalRemoved(uint name)
    {
        _ = RemoveOutput(name);

        if (_seats.Remove(name) && name == _seatName && Seat is { } seat)
        {
            _textInput?.Retire();
            _textInput = null;
            _clipboard?.Retire();
            _clipboard = null;
            _clipboardCreated = false;
            RetireTablets();
            RetireDragDrop();
            OnCapabilities(seat, 0);
            seat.Release(_seatVersion);
            Seat = null;
            _seatName = 0;
            _seatVersion = 0;
            Connection.InputSerial = 0;
            BindSeat();
        }

        string? removed = null;
        foreach (var global in _globals)
        {
            if (global.Value.Name != name)
            {
                continue;
            }

            removed = global.Key;
            break;
        }

        if (removed is null)
        {
            return;
        }

        _ = _globals.Remove(removed);
    }

    /// <summary>Binds a required singleton global.</summary>
    /// <typeparam name="T">The object type.</typeparam>
    /// <param name="interfaceBytes">The UTF-8 interface name.</param>
    /// <param name="interfaceName">The interface name.</param>
    /// <param name="wanted">The newest version this client supports.</param>
    /// <param name="create">Creates the object for the new id.</param>
    /// <returns>The bound object.</returns>
    private T Bind<T>(ReadOnlySpan<byte> interfaceBytes, string interfaceName, uint wanted, Func<WaylandConnection, T> create)
        where T : WaylandObject => TryBindGlobal(interfaceBytes, interfaceName, wanted, create, out var created)
            ? created
            : throw new WaylandProtocolException($"The compositor does not offer {interfaceName}.");

    /// <summary>Binds the seat and its pointer and keyboard.</summary>
    private void BindSeat()
    {
        if (Seat is not null || _seats.Count == 0)
        {
            return;
        }

        using var enumerator = _seats.GetEnumerator();
        _ = enumerator.MoveNext();
        var global = enumerator.Current;
        var seat = Connection.Add<WlSeat>(new(Connection));
        _clipboardCreated = false;
        _seatName = global.Key;
        _seatVersion = Math.Min(global.Value, SeatVersion);
        Registry.Bind(global.Key, "wl_seat"u8, _seatVersion, seat);
        seat.CapabilitiesChanged = capabilities =>
        {
            OnCapabilities(seat, capabilities);
            MetricsChanged?.Invoke(this, EventArgs.Empty);
        };
        Seat = seat;
        ConnectTablets(seat);
    }

    /// <summary>Reconciles pointer and keyboard objects with the seat's current capabilities.</summary>
    /// <param name="seat">The seat.</param>
    /// <param name="capabilities">The capability bits.</param>
    private void OnCapabilities(WlSeat seat, uint capabilities)
    {
        if ((capabilities & WlSeat.PointerCapability) != 0 && _pointer is null)
        {
            _pointer = seat.GetPointer();
            ConnectPointer(_pointer);
        }
        else if ((capabilities & WlSeat.PointerCapability) == 0 && _pointer is not null)
        {
            PointerWindow()?.OnPointerCapabilityLost();
            _pointerSurface = NoSurface;
            _pointer.Release(_seatVersion);
            _pointer = null;
        }

        ReconcileTouch(seat, capabilities);

        if ((capabilities & WlSeat.KeyboardCapability) != 0 && _keyboard is null)
        {
            _keyboard = seat.GetKeyboard();
            ConnectKeyboard(_keyboard);
        }
        else if ((capabilities & WlSeat.KeyboardCapability) == 0 && _keyboard is not null)
        {
            OnKeyboardLeft(_keyboardSurface);
            _keyboard.Release(_seatVersion);
            _keyboard = null;
            RepeatRate = DefaultRepeatRate;
            RepeatDelay = DefaultRepeatDelay;
        }
    }

    /// <summary>Wires pointer events to the focused window.</summary>
    /// <param name="pointer">The pointer.</param>
    private void ConnectPointer(WlPointer pointer)
    {
        pointer.Entered = OnPointerEntered;
        pointer.Left = OnPointerLeft;
        pointer.Moved = (x, y) => PointerWindow()?.OnPointerMoved(x, y);
        pointer.ButtonChanged = (button, pressed) => PointerWindow()?.OnPointerButton(button, pressed);
        pointer.Scrolled = (axis, value) => PointerWindow()?.OnScroll(axis, value);
        pointer.WheelScrolled = (axis, value) => PointerWindow()?.OnWheel(axis, value);
        pointer.FrameEnded = () => PointerWindow()?.FlushScroll();
    }

    /// <summary>Wires keyboard events to the focused window.</summary>
    /// <param name="keyboard">The keyboard.</param>
    private void ConnectKeyboard(WlKeyboard keyboard)
    {
        keyboard.Entered = OnKeyboardEntered;
        keyboard.Left = OnKeyboardLeft;
        keyboard.KeyChanged = OnKey;
        keyboard.KeymapReceived = (descriptor, size) => _ = _xkb.TryLoad(descriptor, size);
        keyboard.ModifiersChanged = OnModifiersChanged;
        keyboard.RepeatInfoChanged = (rate, delay) =>
        {
            RepeatRate = rate;
            RepeatDelay = delay;
            MetricsChanged?.Invoke(this, EventArgs.Empty);
        };
    }

    /// <summary>Gets the window holding pointer focus.</summary>
    /// <returns>The window, or null.</returns>
    private WaylandWindow? PointerWindow() => _windows.GetValueOrDefault(_pointerSurface);

    /// <summary>Gets the window holding keyboard focus.</summary>
    /// <returns>The window, or null.</returns>
    private WaylandWindow? KeyboardWindow() => _windows.GetValueOrDefault(_keyboardSurface);

    /// <summary>Routes pointer entry to the surface's window.</summary>
    /// <param name="surface">The surface id.</param>
    /// <param name="x">The x position in surface units.</param>
    /// <param name="y">The y position in surface units.</param>
    private void OnPointerEntered(uint surface, double x, double y)
    {
        _pointerSurface = surface;
        ApplyWindowCursor(PointerWindow());
        PointerWindow()?.OnPointerMoved(x, y);
    }

    /// <summary>Routes pointer exit to the focused window.</summary>
    /// <param name="surface">The surface id.</param>
    private void OnPointerLeft(uint surface)
    {
        if (_pointerSurface != surface)
        {
            return;
        }

        PointerWindow()?.OnPointerLeft();
        _pointerSurface = NoSurface;
    }

    /// <summary>Clears keyboard focus and stops the focused window's key repeat.</summary>
    /// <param name="surface">The surface id.</param>
    private void OnKeyboardLeft(uint surface)
    {
        if (_keyboardSurface != surface)
        {
            return;
        }

        KeyFilter?.OnKeyboardFocus(NoSurface);
        KeyboardWindow()?.OnKeyboardLeft();
        _keyboardSurface = NoSurface;
        _heldModifierKeys.Clear();
        Modifiers = 0;
        _modifierMask = 0;
        _xkb.UpdateMask(0, 0, 0, 0);
    }

    /// <summary>Updates held modifiers and routes a key to the focused window.</summary>
    /// <param name="evdevCode">The Linux input event key code.</param>
    /// <param name="pressed">Whether the key is down.</param>
    private void OnKey(uint evdevCode, bool pressed)
    {
        if (KeyMap.ModifierFlag(evdevCode) != 0)
        {
            _ = pressed ? _heldModifierKeys.Add(evdevCode) : _heldModifierKeys.Remove(evdevCode);
            Modifiers = HeldModifierFlags();
        }

        if (KeyboardWindow() is not { } window)
        {
            return;
        }

        var scalar = pressed ? _xkb.Utf32(evdevCode) : 0;
        var accent = pressed ? _xkb.DeadAccent(evdevCode) : '\0';
        if (KeyFilter is { } filter && filter.TryFilter(window, new(evdevCode, pressed, Modifiers, scalar, accent, _xkb.KeySym(evdevCode), _modifierMask)))
        {
            return;
        }

        window.OnKey(evdevCode, pressed, Modifiers, scalar, accent);
    }

    /// <summary>Records the surface that got keyboard focus.</summary>
    /// <param name="surface">The surface id.</param>
    private void OnKeyboardEntered(uint surface)
    {
        _keyboardSurface = surface;
        KeyFilter?.OnKeyboardFocus(surface);
    }

    /// <summary>Applies the modifier and layout state of the compositor.</summary>
    /// <param name="depressed">The depressed modifier mask.</param>
    /// <param name="latched">The latched modifier mask.</param>
    /// <param name="locked">The locked modifier mask.</param>
    /// <param name="group">The locked layout group.</param>
    private void OnModifiersChanged(uint depressed, uint latched, uint locked, uint group)
    {
        _modifierMask = depressed | latched | locked;
        _xkb.UpdateMask(depressed, latched, locked, group);
    }

    /// <summary>Combines the flags of every held modifier key.</summary>
    /// <returns>The modifier flags.</returns>
    private uint HeldModifierFlags()
    {
        var flags = 0U;
        foreach (var held in _heldModifierKeys)
        {
            flags |= KeyMap.ModifierFlag(held);
        }

        return flags;
    }
}
