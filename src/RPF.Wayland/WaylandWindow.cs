// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>A top-level window drawn from shared-memory frames, with ordered input.</summary>
internal sealed unsafe partial class WaylandWindow : IDisposable
{
    /// <summary>The xdg_wm_base version that adds popup repositioning and reactive positioners.</summary>
    private const uint RepositionVersion = 3;

    /// <summary>The number of buffers rotated between frames.</summary>
    private const int BufferCount = 3;

    /// <summary>The longest wait for the compositor to release a buffer, in milliseconds.</summary>
    private const int BufferWaitMilliseconds = 100;

    /// <summary>The longest wait for the first configure, in milliseconds.</summary>
    private const int ConfigureWaitMilliseconds = 10_000;

    /// <summary>The wheel delta for one pixel of continuous scrolling.</summary>
    private const int PixelDelta = 1;

    /// <summary>The axis event direction sign: Wayland scrolls positive downward, the host positive upward.</summary>
    private const int ScrollSign = -1;

    /// <summary>The first printable Unicode scalar, after the C0 control characters.</summary>
    private const uint FirstPrintable = 32;

    /// <summary>The Unicode delete control character.</summary>
    private const uint Delete = 127;

    /// <summary>The number of scroll axes.</summary>
    private const int AxisCount = 2;

    /// <summary>The milliseconds in a second.</summary>
    private const double MillisecondsPerSecond = 1000.0;

    /// <summary>The client that owns the connection.</summary>
    private readonly WaylandClient _client;

    /// <summary>The base surface.</summary>
    private readonly WlSurface _surface;

    /// <summary>The xdg role of the surface, or null for a subsurface.</summary>
    private readonly XdgSurface? _xdgSurface;

    /// <summary>The top-level role, or null for a popup.</summary>
    private readonly XdgToplevel? _toplevel;

    /// <summary>The popup role, or null for a top-level window.</summary>
    private readonly XdgPopup? _popup;

    /// <summary>The window that anchors this popup, or null for a top-level window.</summary>
    private readonly WaylandWindow? _owner;

    /// <summary>Exported references which must retire before the surface.</summary>
    private readonly HashSet<XdgExported> _exports = [];

    /// <summary>The last size limits committed to the compositor.</summary>
    private readonly WaylandSizeConstraints _sizeConstraints = new();

    /// <summary>The fractional scroll carried between events, per axis.</summary>
    private readonly double[] _scrollRemainder = new double[AxisCount];

    /// <summary>The continuous scroll gathered for the current pointer frame, per axis.</summary>
    private readonly double[] _pendingScroll = new double[AxisCount];

    /// <summary>The wheel scroll gathered for the current pointer frame in 120ths of a notch, per axis.</summary>
    private readonly int[] _pendingWheel = new int[AxisCount];

    /// <summary>The timestamp key repeat timing is measured from.</summary>
    private readonly long _clockStart = Stopwatch.GetTimestamp();

    /// <summary>The subsurface role of this window, when it is a child of another window.</summary>
    private WlSubsurface? _subsurface;

    /// <summary>The window this subsurface is a child of.</summary>
    private WaylandWindow? _parent;

    /// <summary>The frame memory for the current size.</summary>
    private ShmFramebuffer? _framebuffer;

    /// <summary>The most recent popup rectangle requested from the compositor.</summary>
    private PopupBounds? _requestedPopupBounds;

    /// <summary>The size proposed by the latest top-level configure, or zero.</summary>
    private int _proposedWidth;

    /// <summary>The height proposed by the latest top-level configure, or zero.</summary>
    private int _proposedHeight;

    /// <summary>Whether the compositor proposes a maximized or fullscreen size.</summary>
    private bool _proposedCompositorSized;

    /// <summary>Whether the compositor proposes the maximized state.</summary>
    private bool _proposedMaximized;

    /// <summary>Whether the current size is controlled by the compositor.</summary>
    private bool _compositorSized;

    /// <summary>The normal width before the compositor took control.</summary>
    private int _normalWidth;

    /// <summary>The normal height before the compositor took control.</summary>
    private int _normalHeight;

    /// <summary>Whether a role configure is awaiting its surface configure.</summary>
    private bool _hasProposedConfigure;

    /// <summary>The latest application width request generation.</summary>
    private ulong _widthRequestGeneration;

    /// <summary>The latest application height request generation.</summary>
    private ulong _heightRequestGeneration;

    /// <summary>The width request generation when the compositor proposed a size.</summary>
    private ulong _proposedWidthGeneration;

    /// <summary>The height request generation when the compositor proposed a size.</summary>
    private ulong _proposedHeightGeneration;

    /// <summary>The width requested while the compositor controls the window.</summary>
    private int? _restoreWidth;

    /// <summary>The height requested while the compositor controls the window.</summary>
    private int? _restoreHeight;

    /// <summary>The last width before an unpresented application request.</summary>
    private int? _widthBeforeRequest;

    /// <summary>The last height before an unpresented application request.</summary>
    private int? _heightBeforeRequest;

    /// <summary>Whether the latest configure reported activation.</summary>
    private bool _proposedActive;

    /// <summary>Whether the first configure has been acknowledged.</summary>
    private bool _configured;

    /// <summary>The token of the latest reposition request.</summary>
    private uint _repositionToken;

    /// <summary>The scale last sent to the compositor.</summary>
    private int _committedScale;

    /// <summary>The spacing accent of the dead key that waits for its character, or zero.</summary>
    private char _pendingAccent;

    /// <summary>The host key being auto-repeated, or zero.</summary>
    private uint _repeatKey;

    /// <summary>The Unicode scalar the repeating key produces, or zero.</summary>
    private uint _repeatScalar;

    /// <summary>The Linux code of the key being auto-repeated, or zero when none repeats.</summary>
    private uint _repeatCode;

    /// <summary>The clock time of the next auto-repeat, in milliseconds.</summary>
    private double _nextRepeat;

    /// <summary>The number of native dialog-owner modal intervals.</summary>
    private int _dialogModalCount;

    /// <summary>The chrome that was asked for when the window was created.</summary>
    private WaylandWindowChrome _chrome;

    /// <summary>The decoration object of the toplevel, or null when the compositor offers none or the window was created without chrome.</summary>
    private ZxdgToplevelDecorationV1? _decoration;

    /// <summary>Whether the window negotiates its decoration with the compositor.</summary>
    private bool _negotiatesDecoration;

    /// <summary>Whether the size limits of the toplevel currently pin it to one size.</summary>
    private bool _wasFixed;

    /// <summary>Initializes a new instance of the <see cref="WaylandWindow"/> class and creates its protocol objects.</summary>
    /// <param name="client">The client.</param>
    /// <param name="width">The initial logical width.</param>
    /// <param name="height">The initial logical height.</param>
    /// <param name="chrome">The chrome of the window, or null to leave the decoration to the compositor.</param>
    private WaylandWindow(WaylandClient client, int width, int height, WaylandWindowChrome? chrome)
    {
        _client = client;
        _chrome = chrome ?? default;
        _negotiatesDecoration = chrome is not null;
        Width = width;
        Height = height;
        Scale = client.OutputScale;
        _surface = client.Compositor.CreateSurface();
        _xdgSurface = client.WmBase.GetXdgSurface(_surface);
        _toplevel = _xdgSurface.GetToplevel();
    }

    /// <summary>Initializes a new instance of the <see cref="WaylandWindow"/> class as a popup of another window.</summary>
    /// <param name="client">The client.</param>
    /// <param name="owner">The window the popup is anchored to.</param>
    /// <param name="bounds">The popup rectangle in the owner's logical client coordinates.</param>
    private WaylandWindow(WaylandClient client, WaylandWindow owner, PopupBounds bounds)
    {
        var root = owner.PopupRoot ?? throw new InvalidOperationException("A popup needs an owner that is placed in a window.");
        var placed = owner.ToRootBounds(bounds);
        _client = client;
        _owner = root;
        _popupBase = owner;
        _requestedPopupBounds = placed;
        Width = bounds.Width;
        Height = bounds.Height;
        Scale = root.Scale;
        _surface = client.Compositor.CreateSurface();
        _xdgSurface = client.WmBase.GetXdgSurface(_surface);
        var positioner = CreatePositioner(client, root, placed);
        _popup = _xdgSurface.GetPopup(root._xdgSurface!, positioner);
        positioner.Destroy();
    }

    /// <summary>Initializes a new instance of the <see cref="WaylandWindow"/> class as a subsurface of another window.</summary>
    /// <param name="client">The client.</param>
    /// <param name="parent">The window the subsurface is a child of.</param>
    /// <param name="subcompositor">The subcompositor that makes the surface a subsurface.</param>
    /// <param name="bounds">The rectangle of the subsurface in the logical client coordinates of the parent.</param>
    private WaylandWindow(WaylandClient client, WaylandWindow parent, WlSubcompositor subcompositor, PopupBounds bounds)
    {
        _client = client;
        _isSubsurface = true;
        _parent = parent;
        Width = bounds.Width;
        Height = bounds.Height;
        Scale = parent.Scale;
        _surface = client.Compositor.CreateSurface();
        _subsurface = subcompositor.GetSubsurface(_surface, parent._surface);
        _subsurfaceX = bounds.X;
        _subsurfaceY = bounds.Y;
    }

    /// <summary>Gets the surface id used to route input.</summary>
    internal uint SurfaceId => _surface.Id;

    /// <summary>Gets the popup's anchor, or null for a top-level window.</summary>
    internal WaylandWindow? Owner => _owner;

    /// <summary>Gets the logical width.</summary>
    internal int Width { get; private set; }

    /// <summary>Gets the logical height.</summary>
    internal int Height { get; private set; }

    /// <summary>Gets the integer buffer scale.</summary>
    internal int Scale { get; private set; }

    /// <summary>Gets whether the window is open.</summary>
    internal bool IsOpen { get; private set; }

    /// <summary>Gets whether the window blends its framebuffer with the desktop.</summary>
    internal bool UsesAlpha => _chrome.Transparent || _blur is not null;

    /// <summary>Gets whether the window has keyboard activation: a toplevel when the compositor activated it, a subsurface when its toplevel is active and gave it the keyboard focus.</summary>
    internal bool IsActive
    {
        get => _active || HoldsParentKeyboardFocus;
        private set => _active = value;
    }

    /// <summary>Gets the pointer x position in buffer pixels.</summary>
    internal float PointerX { get; private set; }

    /// <summary>Gets the pointer y position in buffer pixels.</summary>
    internal float PointerY { get; private set; }

    /// <summary>Gets or sets the cursor shape shown while the pointer is over this window, from <see cref="CursorShapes"/>.</summary>
    internal uint CursorShape { get; set; } = CursorShapes.Default;

    /// <summary>Gets whether the primary button is held.</summary>
    internal bool LeftButtonDown { get; private set; }

    /// <summary>Gets the ordered input waiting for the host.</summary>
    internal InputQueue Input { get; } = new();

    /// <summary>Gets the delay before a synthetic key repeat, or minus one for no repeat.</summary>
    internal int KeyRepeatTimeout => _repeatCode == 0 || _client.RepeatRate <= 0
        ? Timeout.Infinite
        : (int)Math.Clamp(Math.Ceiling(_nextRepeat - ElapsedMilliseconds()), 0, int.MaxValue);

    /// <inheritdoc />
    public void Dispose()
    {
        ReleaseParentFocus();
        foreach (var exported in _exports)
        {
            exported.Retired = null;
            exported.Dispose();
        }

        _exports.Clear();

        _client.Detach(_surface.Id);
        _framebuffer?.Dispose();
        _popup?.Destroy();
        _decoration?.Destroy();
        _toplevel?.Destroy();
        DestroyFractionalScale();
        _icon?.Dispose();
        _subsurface?.Destroy();
        _xdgSurface?.Destroy();
        _surface.Destroy();
        _client.Connection.Flush();
        IsOpen = false;
        _hiddenFrame = null;
        ForgetKeptBuffers();
        if (_parent is { IsOpen: true } parent)
        {
            // Removing a subsurface takes effect with the next commit of its parent.
            parent.CommitBaseSurface();
        }
    }

    /// <summary>Creates a window and waits for the compositor to configure it.</summary>
    /// <param name="client">The client.</param>
    /// <param name="title">The UTF-8 title.</param>
    /// <param name="width">The initial logical width.</param>
    /// <param name="height">The initial logical height.</param>
    /// <param name="chrome">The chrome of the window, or null to leave the decoration to the compositor.</param>
    /// <returns>The configured window.</returns>
    internal static WaylandWindow Open(WaylandClient client, ReadOnlySpan<byte> title, int width, int height, WaylandWindowChrome? chrome = null)
    {
        ArgumentNullException.ThrowIfNull(client);
        WaylandWindow window = new(client, width, height, chrome);
        window.Initialize(title);
        return window;
    }

    /// <summary>Creates a popup anchored to a window and waits for the compositor to place it.</summary>
    /// <param name="client">The client.</param>
    /// <param name="owner">The window the popup is anchored to.</param>
    /// <param name="bounds">The popup rectangle in the owner's logical client coordinates.</param>
    /// <returns>The placed popup.</returns>
    internal static WaylandWindow OpenPopup(WaylandClient client, WaylandWindow owner, PopupBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(owner);
        WaylandWindow window = new(client, owner, bounds);
        window.InitializePopup();
        return window;
    }

    /// <summary>Suppresses compositor close requests until the returned lease ends.</summary>
    /// <returns>A nesting-aware modal lease.</returns>
    internal IDisposable EnterDialogModal()
    {
        _ = Interlocked.Increment(ref _dialogModalCount);
        return new DialogModalLease(ReleaseDialogModal);
    }

    /// <summary>Changes input admission and retires partial native gestures at the boundary.</summary>
    /// <param name="suppressed">Whether native input is suppressed.</param>
    internal void SetInputSuppressed(bool suppressed)
    {
        if (Input.IsSuppressed == suppressed)
        {
            return;
        }

        Input.SetSuppressed(suppressed);
        LeftButtonDown = false;
        _repeatCode = 0;
        Array.Clear(_pendingWheel);
        Array.Clear(_pendingScroll);
        Array.Clear(_scrollRemainder);
    }

    /// <summary>Applies top-level size limits in logical window-geometry units.</summary>
    /// <remarks>Wayland limits apply to xdg window geometry; compositor-owned decorations are outside those extents.</remarks>
    /// <param name="minWidth">Minimum width.</param>
    /// <param name="minHeight">Minimum height.</param>
    /// <param name="maxWidth">Maximum width, or positive infinity for no limit.</param>
    /// <param name="maxHeight">Maximum height, or positive infinity for no limit.</param>
    internal void SetSizeConstraints(double minWidth, double minHeight, double maxWidth, double maxHeight)
    {
        if (!IsOpen || _toplevel is null || !_sizeConstraints.Apply(_toplevel, _surface, minWidth, minHeight, maxWidth, maxHeight))
        {
            return;
        }

        if (!_compositorSized)
        {
            Width = _sizeConstraints.ConstrainWidth(Width);
            Height = _sizeConstraints.ConstrainHeight(Height);
        }

        ApplyFixedSize();
        _client.Connection.Flush();
    }

    /// <summary>Requests a top-level size in logical units, retaining unspecified dimensions.</summary>
    /// <param name="width">Requested width, or NaN to retain it.</param>
    /// <param name="height">Requested height, or NaN to retain it.</param>
    internal void SetRequestedSize(double width, double height)
    {
        if (_isSubsurface)
        {
            ResizeSubsurface(width, height);
            return;
        }

        if (!IsOpen || _toplevel is null)
        {
            return;
        }

        var compositorControlled = _compositorSized || (_hasProposedConfigure && _proposedCompositorSized);
        if (!double.IsNaN(width))
        {
            var requested = _sizeConstraints.ConstrainWidth(ToLogicalSize(width));
            _widthRequestGeneration++;
            if (compositorControlled)
            {
                _restoreWidth = requested;
            }
            else
            {
                _restoreWidth = null;
                RememberPreviousSize(ref _widthBeforeRequest, Width, requested);
                Width = requested;
            }
        }

        if (!double.IsNaN(height))
        {
            var requested = _sizeConstraints.ConstrainHeight(ToLogicalSize(height));
            _heightRequestGeneration++;
            if (compositorControlled)
            {
                _restoreHeight = requested;
            }
            else
            {
                _restoreHeight = null;
                RememberPreviousSize(ref _heightBeforeRequest, Height, requested);
                Height = requested;
            }
        }

        ApplyFixedSize();
    }

    /// <summary>Starts exporting this live top-level surface without waiting for the compositor.</summary>
    /// <param name="handleReceived">Receives the raw handle on the connection's pump thread.</param>
    /// <returns>A lease which must remain alive while the handle is used, or null when exporting is unavailable.</returns>
    internal IDisposable? TryExportHandle(Action<string> handleReceived)
    {
        ArgumentNullException.ThrowIfNull(handleReceived);
        if (!IsOpen || _toplevel is null || _client.GetExporter() is not { } exporter)
        {
            return null;
        }

        var exported = exporter.ExportToplevel(_surface);
        exported.HandleReceived = handleReceived;
        exported.Retired = value => _exports.Remove(value);
        _ = _exports.Add(exported);
        return exported;
    }

    /// <summary>Asks the compositor to move and resize the popup.</summary>
    /// <param name="bounds">The new rectangle in the owner's logical client coordinates.</param>
    /// <returns>Whether the requested placement is already current or was sent to the compositor.</returns>
    internal bool Reposition(PopupBounds bounds)
    {
        if (_popup is null || _owner is null)
        {
            return false;
        }

        var placed = (_popupBase ?? _owner).ToRootBounds(bounds);
        if (_requestedPopupBounds == placed)
        {
            return true;
        }

        if (_client.BoundVersion("xdg_wm_base") < RepositionVersion)
        {
            return false;
        }

        var positioner = CreatePositioner(_client, _owner, placed);
        _repositionToken++;
        _popup.Reposition(positioner, _repositionToken);
        positioner.Destroy();
        _client.Connection.Flush();
        _requestedPopupBounds = placed;
        Width = bounds.Width;
        Height = bounds.Height;
        return true;
    }

    /// <summary>Shows a frame.</summary>
    /// <param name="pixels">The first of width times height 32-bit pixels.</param>
    /// <param name="width">The frame width in buffer pixels.</param>
    /// <param name="height">The frame height in buffer pixels.</param>
    /// <returns><see langword="true"/> when the frame was committed.</returns>
    internal bool Present(nint pixels, int width, int height)
    {
        if (!IsOpen || pixels == 0)
        {
            return false;
        }

        if (!_subsurfaceShown)
        {
            KeepHiddenFrame(pixels, width, height);
            return true;
        }

        if (_framebuffer is null || _framebuffer.Width != width || _framebuffer.Height != height)
        {
            _framebuffer?.Dispose();
            _framebuffer = new(_client.Connection, _client.Shm, width, height, BufferCount, UsesAlpha ? WlShm.Argb8888 : WlShm.Xrgb8888);
            _presentedSlot = -1;
        }

        var slot = WaitForFreeBuffer();
        if (slot < 0)
        {
            return false;
        }

        ReadOnlySpan<byte> frame = new((void*)pixels, _framebuffer.FrameSize);
        frame.CopyTo(_framebuffer.Pixels(slot));
        _presentedSlot = slot;
        CommitBuffer(_framebuffer.Submit(slot), width, height, external: false);
        return true;
    }

    /// <summary>Attaches pixel content already owned by a Wayland buffer.</summary>
    /// <remarks>
    /// While a subsurface is hidden the buffer is not attached: it is kept, as is the buffer that was shown when the subsurface was hidden, and showing the subsurface
    /// attaches it again. The release of a kept buffer reaches its owner only once the buffer is replaced or the window closes.
    /// </remarks>
    /// <param name="buffer">The ready-to-display buffer.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    internal void CommitFrame(WlBuffer buffer, int width, int height) => CommitBuffer(buffer, width, height, external: true);

    /// <summary>Applies pending events and generates key repeats.</summary>
    internal void Update()
    {
        if (_client.Pump())
        {
            // Pumping one window can enqueue work for another window already visited this pass.
            _client.Connection.SignalIdleWait();
        }

        FlushScroll();
        PumpRepeat();
        PumpCursorAnimation();
    }

    /// <summary>Records the pointer position and queues motion.</summary>
    /// <param name="x">The x position in surface units.</param>
    /// <param name="y">The y position in surface units.</param>
    internal void OnPointerMoved(double x, double y)
    {
        PointerX = (float)(x * ScaleFactor);
        PointerY = (float)(y * ScaleFactor);
        Input.Push(PointerPacket(InputPacket.PointerMoved, 0));
    }

    /// <summary>Queues a pointer exit.</summary>
    internal void OnPointerLeft() => Input.Push(PointerPacket(InputPacket.PointerExited, 0));

    /// <summary>Cancels outstanding pointer input when the seat loses its pointer.</summary>
    internal void OnPointerCapabilityLost()
    {
        LeftButtonDown = false;
        Array.Clear(_pendingWheel);
        Array.Clear(_pendingScroll);
        Array.Clear(_scrollRemainder);
        Input.Push(PointerPacket(InputPacket.PointerCanceled, 0));
        OnPointerLeft();
    }

    /// <summary>Queues a button transition.</summary>
    /// <param name="evdevButton">The Linux button code.</param>
    /// <param name="pressed">Whether the button is now down.</param>
    internal void OnPointerButton(uint evdevButton, bool pressed)
    {
        var button = KeyMap.HostButton(evdevButton);
        if (button == 0)
        {
            return;
        }

        if (button == 1)
        {
            LeftButtonDown = pressed;
        }

        Input.Push(PointerPacket(pressed ? InputPacket.PointerPressed : InputPacket.PointerReleased, button));
    }

    /// <summary>Gathers continuous scroll for the current pointer frame.</summary>
    /// <param name="axis">The scroll axis.</param>
    /// <param name="value">The distance in surface units.</param>
    internal void OnScroll(uint axis, double value)
    {
        if (axis >= AxisCount)
        {
            return;
        }

        _pendingScroll[axis] += value;
    }

    /// <summary>Gathers wheel scroll for the current pointer frame.</summary>
    /// <param name="axis">The scroll axis.</param>
    /// <param name="value120">The distance in 120ths of a notch.</param>
    internal void OnWheel(uint axis, int value120)
    {
        if (axis >= AxisCount)
        {
            return;
        }

        _pendingWheel[axis] += value120;
    }

    /// <summary>Turns the scroll gathered in the finished pointer frame into one wheel packet.</summary>
    internal void FlushScroll()
    {
        var horizontal = TakeScroll((int)WlPointer.HorizontalAxis);
        var vertical = TakeScroll((int)WlPointer.VerticalAxis);
        if (horizontal == 0 && vertical == 0)
        {
            return;
        }

        Input.Push(new InputPacket
        {
            Category = InputPacket.WheelCategory,
            X = PointerX,
            Y = PointerY,
            Horizontal = horizontal,
            Vertical = vertical,
            Modifiers = _client.Modifiers,
        });
    }

    /// <summary>Queues a key transition and starts or stops auto-repeat.</summary>
    /// <param name="evdevCode">The Linux key code.</param>
    /// <param name="pressed">Whether the key is down.</param>
    /// <param name="modifiers">The held modifier flags.</param>
    /// <param name="scalar">The Unicode scalar the key produces, or zero.</param>
    /// <param name="deadAccent">The spacing accent when the key is a dead key, or zero.</param>
    internal void OnKey(uint evdevCode, bool pressed, uint modifiers, uint scalar, char deadAccent)
    {
        if (_keyboardDelegate is { IsOpen: true } target)
        {
            target.OnKey(evdevCode, pressed, modifiers, scalar, deadAccent);
            return;
        }

        var key = KeyMap.HostKeyCode(evdevCode);
        if (key != 0)
        {
            Input.Push(KeyPacket(pressed ? InputPacket.KeyPressed : InputPacket.KeyReleased, key, modifiers, 0));
        }

        if (!pressed)
        {
            _repeatCode = _repeatCode == evdevCode ? 0 : _repeatCode;
            return;
        }

        if (PushDeadKey(deadAccent, modifiers))
        {
            return;
        }

        PushTypedOrComposed(scalar, modifiers);
        if (KeyMap.ModifierFlag(evdevCode) != 0 || _client.RepeatRate <= 0)
        {
            return;
        }

        _repeatKey = key;
        _repeatScalar = scalar;
        _repeatCode = evdevCode;
        _nextRepeat = ElapsedMilliseconds() + _client.RepeatDelay;
    }

    /// <summary>Stops auto-repeat and records the loss of keyboard focus.</summary>
    internal void OnKeyboardLeft()
    {
        _keyboardDelegate?.OnKeyboardLeft();
        _repeatCode = 0;
        _pendingAccent = '\0';
    }

    /// <summary>Builds the placement the Rust window used: the popup's top-left corner at the requested point, kept on screen by sliding, flipping or resizing.</summary>
    /// <param name="client">The client.</param>
    /// <param name="owner">The window the popup is anchored to.</param>
    /// <param name="bounds">The popup rectangle in the owner's logical client coordinates.</param>
    /// <returns>The positioner; the caller destroys it after use.</returns>
    private static XdgPositioner CreatePositioner(WaylandClient client, WaylandWindow owner, PopupBounds bounds)
    {
        var positioner = client.WmBase.CreatePositioner();
        var anchorX = Math.Clamp(bounds.X, 0, Math.Max(owner.Width - 1, 0));
        var anchorY = Math.Clamp(bounds.Y, 0, Math.Max(owner.Height - 1, 0));
        positioner.SetSize(bounds.Width, bounds.Height);
        positioner.SetAnchorRect(anchorX, anchorY, 1, 1);
        positioner.SetAnchor(XdgPositioner.TopLeft);
        positioner.SetGravity(XdgPositioner.BottomRight);
        positioner.SetOffset(bounds.X - anchorX, bounds.Y - anchorY);
        positioner.SetConstraintAdjustment(
            XdgPositioner.FlipX | XdgPositioner.FlipY | XdgPositioner.SlideX | XdgPositioner.SlideY | XdgPositioner.ResizeX | XdgPositioner.ResizeY);
        if (client.BoundVersion("xdg_wm_base") < RepositionVersion)
        {
            return positioner;
        }

        positioner.SetReactive();
        positioner.SetParentSize(owner.Width, owner.Height);
        return positioner;
    }

    /// <summary>Builds an application id from the process name so shells can match a desktop entry.</summary>
    /// <returns>The application id.</returns>
    private static string ApplicationId() => Path.GetFileNameWithoutExtension(Environment.ProcessPath) ?? "rpf";

    /// <summary>Decides whether a key's text is typed: control characters and shortcut chords are not.</summary>
    /// <param name="scalar">The Unicode scalar the key produces.</param>
    /// <param name="modifiers">The held modifier flags.</param>
    /// <returns>Whether the scalar is committed as text.</returns>
    private static bool IsTypedText(uint scalar, uint modifiers) =>
        scalar >= FirstPrintable && scalar != Delete && (modifiers & (KeyMap.ControlFlag | KeyMap.AltFlag | KeyMap.SuperFlag)) == 0;

    /// <summary>Builds a keyboard packet.</summary>
    /// <param name="kind">The key kind.</param>
    /// <param name="key">The host key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    /// <param name="repeat">One for an auto-repeat.</param>
    /// <returns>The packet.</returns>
    private static InputPacket KeyPacket(uint kind, uint key, uint modifiers, uint repeat) => new()
    {
        Category = InputPacket.KeyboardCategory,
        Kind = kind,
        Key = key,
        Modifiers = modifiers,
        Repeat = repeat,
    };

    /// <summary>Rounds a requested dimension to a positive protocol-sized logical integer.</summary>
    /// <param name="value">The requested dimension.</param>
    /// <returns>The representable dimension.</returns>
    private static int ToLogicalSize(double value) => (int)Math.Clamp(Math.Round(value), 1, int.MaxValue);

    /// <summary>Retains the size preceding a request until its new buffer is presented.</summary>
    /// <param name="previous">The retained previous dimension.</param>
    /// <param name="current">The current dimension.</param>
    /// <param name="requested">The requested dimension.</param>
    private static void RememberPreviousSize(ref int? previous, int current, int requested) =>
        previous ??= requested != current ? current : null;

    /// <summary>Determines whether a proposed dimension echoes its previous value.</summary>
    /// <param name="proposed">The proposed dimension.</param>
    /// <param name="previous">The previous dimension, if a request is pending.</param>
    /// <param name="current">The current dimension.</param>
    /// <returns>Whether the proposal is unspecified or echoes the previous dimension.</returns>
    private static bool MatchesPreviousSize(int proposed, int? previous, int current) => proposed == 0 || proposed == (previous ?? current);

    /// <summary>Builds a pointer packet at the current position.</summary>
    /// <param name="kind">The pointer kind.</param>
    /// <param name="button">The button identity.</param>
    /// <returns>The packet.</returns>
    private InputPacket PointerPacket(uint kind, uint button) => new()
    {
        Category = InputPacket.PointerCategory,
        Kind = kind,
        X = PointerX,
        Y = PointerY,
        Button = button,
    };

    /// <summary>Queues the accent of a dead key, which the character typed next completes.</summary>
    /// <param name="accent">The spacing accent of the key, or zero when the key is not a dead key.</param>
    /// <param name="modifiers">The held modifier flags.</param>
    /// <returns>Whether the key was a dead key and has been queued.</returns>
    private bool PushDeadKey(char accent, uint modifiers)
    {
        if (accent == '\0' || !IsTypedText(accent, modifiers))
        {
            return false;
        }

        // A second dead key ends the first one, which then types its accent.
        var pending = _pendingAccent;
        if (pending != '\0')
        {
            PushText(pending, modifiers);
        }

        Input.Push(new InputPacket
        {
            Category = InputPacket.KeyboardCategory,
            Kind = InputPacket.DeadTextCommitted,
            Scalar = accent,
            Modifiers = modifiers,
        });
        _pendingAccent = accent;
        return true;
    }

    /// <summary>Queues typed text, combined with the accent of a pending dead key.</summary>
    /// <param name="scalar">The Unicode scalar the key produces.</param>
    /// <param name="modifiers">The held modifier flags.</param>
    private void PushTypedOrComposed(uint scalar, uint modifiers)
    {
        if (_pendingAccent == '\0' || !IsTypedText(scalar, modifiers))
        {
            PushText(scalar, modifiers);
            return;
        }

        var accent = _pendingAccent;
        _pendingAccent = '\0';
        if (DeadKeys.TryCompose(accent, scalar, out var composed))
        {
            PushText(composed, modifiers);
            return;
        }

        PushText(accent, modifiers);
        PushText(scalar, modifiers);
    }

    /// <summary>Queues committed text for a key when it is typed text.</summary>
    /// <param name="scalar">The Unicode scalar the key produces.</param>
    /// <param name="modifiers">The held modifier flags.</param>
    private void PushText(uint scalar, uint modifiers)
    {
        if (!IsTypedText(scalar, modifiers))
        {
            return;
        }

        Input.Push(new InputPacket
        {
            Category = InputPacket.KeyboardCategory,
            Kind = InputPacket.TextCommitted,
            Scalar = scalar,
            Modifiers = modifiers,
        });
    }

    /// <summary>Converts the gathered scroll of one axis to a signed host delta and keeps the fraction.</summary>
    /// <param name="axis">The axis index.</param>
    /// <returns>The whole delta.</returns>
    private int TakeScroll(int axis)
    {
        var delta = ScrollSign * (_pendingWheel[axis] != 0 ? _pendingWheel[axis] : PixelDelta * _pendingScroll[axis]);
        _pendingWheel[axis] = 0;
        _pendingScroll[axis] = 0;
        var accumulated = _scrollRemainder[axis] + delta;
        var whole = Math.Truncate(accumulated);
        _scrollRemainder[axis] = accumulated - whole;
        return (int)Math.Clamp(whole, int.MinValue, int.MaxValue);
    }

    /// <summary>Emits an auto-repeat press for the held key when its time has come.</summary>
    private void PumpRepeat()
    {
        if (_repeatCode == 0 || _client.RepeatRate <= 0)
        {
            return;
        }

        var now = ElapsedMilliseconds();
        var interval = MillisecondsPerSecond / _client.RepeatRate;
        while (_repeatCode != 0 && now >= _nextRepeat)
        {
            if (_repeatKey != 0)
            {
                Input.Push(KeyPacket(InputPacket.KeyPressed, _repeatKey, _client.Modifiers, 1));
            }

            PushText(_repeatScalar, _client.Modifiers);
            _nextRepeat += interval;
        }
    }

    /// <summary>Keeps the proposed size until the surface configure confirms it.</summary>
    /// <param name="width">The proposed width, or zero.</param>
    /// <param name="height">The proposed height, or zero.</param>
    /// <param name="active">Whether the window is activated.</param>
    /// <param name="compositorSized">Whether the compositor controls the maximized or fullscreen size.</param>
    private void OnToplevelConfigured(int width, int height, bool active, bool compositorSized)
    {
        _proposedWidth = width;
        _proposedHeight = height;
        _proposedActive = active;
        _proposedCompositorSized = compositorSized;
        _proposedWidthGeneration = _widthRequestGeneration;
        _proposedHeightGeneration = _heightRequestGeneration;
        _hasProposedConfigure = true;
    }

    /// <summary>Combines a compositor proposal with newer application requests for one axis.</summary>
    /// <param name="current">The current size.</param>
    /// <param name="proposed">The proposed size or zero.</param>
    /// <param name="normal">The dimension before compositor-controlled sizing.</param>
    /// <param name="stale">Whether a newer application request supersedes the proposal.</param>
    /// <param name="restore">The request retained during compositor control.</param>
    /// <param name="constrain">Applies the current limits.</param>
    /// <returns>The size to use after the configure.</returns>
    private int ResolveConfiguredSize(int current, int proposed, int normal, bool stale, ref int? restore, Func<int, int> constrain)
    {
        if (_toplevel is null || _proposedCompositorSized)
        {
            return proposed > 0 ? proposed : current;
        }

        if (restore is { } requested)
        {
            restore = null;
            return constrain(requested);
        }

        if (_compositorSized && proposed <= 0)
        {
            return constrain(normal);
        }

        return !stale && proposed > 0 ? constrain(proposed) : current;
    }

    /// <summary>Acknowledges a configure batch and applies the proposed size and activation.</summary>
    /// <param name="serial">The configure serial.</param>
    private void OnSurfaceConfigured(uint serial)
    {
        _xdgSurface!.AckConfigure(serial);
        if (!_hasProposedConfigure)
        {
            _configured = true;
            return;
        }

        // An activation-only configure can echo the last submitted size after an application
        // request but before its new buffer is presented. It is not a new resize proposal.
        var activationEcho = IsActivationEcho();
        CaptureNormalSizeForConfigure();
        Width = ResolveConfiguredSize(
            Width,
            activationEcho ? 0 : _proposedWidth,
            _normalWidth,
            _proposedWidthGeneration != _widthRequestGeneration,
            ref _restoreWidth,
            _sizeConstraints.ConstrainWidth);
        Height = ResolveConfiguredSize(
            Height,
            activationEcho ? 0 : _proposedHeight,
            _normalHeight,
            _proposedHeightGeneration != _heightRequestGeneration,
            ref _restoreHeight,
            _sizeConstraints.ConstrainHeight);

        if (IsActive && !_proposedActive)
        {
            _repeatCode = 0;
        }

        if (_popup is not null)
        {
            _xdgSurface!.SetWindowGeometry(0, 0, Width, Height);
        }

        ApplyProposedWindowState();
        _hasProposedConfigure = false;
        _configured = true;
    }

    /// <summary>Retains the normal size when the compositor starts controlling dimensions.</summary>
    private void CaptureNormalSizeForConfigure()
    {
        if (_toplevel is not null && !_compositorSized && _proposedCompositorSized)
        {
            _normalWidth = Width;
            _normalHeight = Height;
        }
    }

    /// <summary>Publishes the state committed by a toplevel configure.</summary>
    private void ApplyProposedWindowState()
    {
        IsActive = _proposedActive;
        IsMinimized = IsMinimized && !_proposedActive;
        _compositorSized = _proposedCompositorSized;
        if (_toplevel is not null)
        {
            IsMaximized = _proposedMaximized;
        }
    }

    /// <summary>Clears pending requests only when the corresponding buffer dimension is presented.</summary>
    /// <param name="width">The presented width in pixels.</param>
    /// <param name="height">The presented height in pixels.</param>
    private void RetirePresentedRequests(int width, int height)
    {
        _widthBeforeRequest = width == PixelWidth ? null : _widthBeforeRequest;
        _heightBeforeRequest = height == PixelHeight ? null : _heightBeforeRequest;
    }

    /// <summary>Identifies a focus transition that only echoes the size before a pending request.</summary>
    /// <returns>Whether the proposal echoes the previous dimensions.</returns>
    private bool IsActivationEcho() =>
        _hasProposedConfigure && !_compositorSized && !_proposedCompositorSized && _proposedActive != IsActive &&
        (_widthBeforeRequest.HasValue || _heightBeforeRequest.HasValue) &&
        MatchesPreviousSize(_proposedWidth, _widthBeforeRequest, Width) &&
        MatchesPreviousSize(_proposedHeight, _heightBeforeRequest, Height);

    /// <summary>Wires events, names the window and waits for its first configure.</summary>
    /// <param name="title">The UTF-8 title.</param>
    private void Initialize(ReadOnlySpan<byte> title)
    {
        _toplevel!.Configured = OnToplevelConfigured;
        _toplevel.CloseRequested = OnToplevelCloseRequested;
        _toplevel.MaximizedChanged = maximized => _proposedMaximized = maximized;
        _xdgSurface!.Configured = OnSurfaceConfigured;
        AttachFractionalScale();
        _surface.PreferredScaleChanged = scale => Scale = Math.Max(1, scale);
        _toplevel.SetTitle(title);
        _toplevel.SetAppId(ApplicationId());
        _client.Attach(_surface.Id, this);
        IsOpen = true;
        CreateDecoration();
        _surface.Commit();
        AwaitFirstConfigure();
    }

    /// <summary>Ignores a user close request while a native dialog owns the window.</summary>
    private void OnToplevelCloseRequested()
    {
        if (Volatile.Read(ref _dialogModalCount) != 0)
        {
            return;
        }

        IsOpen = false;
    }

    /// <summary>Ends one dialog modal interval.</summary>
    private void ReleaseDialogModal() => Interlocked.Decrement(ref _dialogModalCount);

    /// <summary>Wires events for a popup and waits for the compositor to place it.</summary>
    private void InitializePopup()
    {
        _popup!.Configured = OnPopupConfigured;
        _popup.Dismissed = OnPopupDismissed;
        _xdgSurface!.Configured = OnSurfaceConfigured;
        AttachFractionalScale();
        _preferredFractionalScale = _owner!._preferredFractionalScale;
        _surface.PreferredScaleChanged = scale => Scale = Math.Max(1, scale);
        _surface.SetBufferScale(BufferScale);
        _committedScale = BufferScale;
        _client.Attach(_surface.Id, this);
        IsOpen = true;
        _surface.Commit();
        AwaitFirstConfigure();
    }

    /// <summary>Keeps the placed size until the surface configure confirms it.</summary>
    /// <param name="x">The placed left edge.</param>
    /// <param name="y">The placed top edge.</param>
    /// <param name="width">The placed width.</param>
    /// <param name="height">The placed height.</param>
    private void OnPopupConfigured(int x, int y, int width, int height)
    {
        _proposedWidth = width;
        _proposedHeight = height;
        _hasProposedConfigure = true;
    }

    /// <summary>Closes the popup and cancels any gesture on it when the compositor dismisses it.</summary>
    private void OnPopupDismissed()
    {
        IsOpen = false;
        Input.Push(PointerPacket(InputPacket.PointerCanceled, 0));
    }

    /// <summary>Gets the milliseconds since the window was created.</summary>
    /// <returns>The elapsed time.</returns>
    private double ElapsedMilliseconds() => Stopwatch.GetElapsedTime(_clockStart).TotalMilliseconds;

    /// <summary>Pumps the connection until the compositor has configured the window.</summary>
    private void AwaitFirstConfigure()
    {
        var start = Stopwatch.GetTimestamp();
        while (!_configured)
        {
            var remaining = ConfigureWaitMilliseconds - (int)Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (remaining <= 0)
            {
                throw new WaylandProtocolException("The compositor did not configure the window in time.");
            }

            _ = _client.Connection.Pump(remaining);
        }
    }

    /// <summary>Waits briefly for the compositor to release a buffer.</summary>
    /// <returns>The free slot, or minus one when none was released in time.</returns>
    private int WaitForFreeBuffer()
    {
        var start = Stopwatch.GetTimestamp();
        while (true)
        {
            var slot = _framebuffer!.AcquireFree();
            if (slot >= 0)
            {
                return slot;
            }

            var remaining = BufferWaitMilliseconds - (int)Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (remaining <= 0)
            {
                return -1;
            }

            _ = _client.Connection.Pump(remaining);
        }
    }

    /// <summary>Releases exactly one modal close-request guard on the owner thread.</summary>
    /// <param name="release">The guard release operation.</param>
    private sealed class DialogModalLease(Action release) : IDisposable
    {
        /// <summary>The release operation, or null after release.</summary>
        private Action? _release = release;

        /// <inheritdoc />
        public void Dispose() => Interlocked.Exchange(ref _release, null)?.Invoke();
    }
}
