// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using AppKit;
using CoreGraphics;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>A Cocoa window that reports ordered input and shows frames drawn by the host.</summary>
internal sealed partial class MacWindow : IDisposable
{
    /// <summary>The maximum native events processed before yielding to managed work.</summary>
    private const int NativeEventBurst = 64;

    /// <summary>The host identity of the left mouse button.</summary>
    private const uint LeftButton = 1;

    /// <summary>The host identity of the right mouse button.</summary>
    private const uint RightButton = 2;

    /// <summary>The host modifier bit for Alt (Option).</summary>
    private const uint HostAlt = 1;

    /// <summary>The host modifier bit for Control.</summary>
    private const uint HostControl = 2;

    /// <summary>The host modifier bit for Shift.</summary>
    private const uint HostShift = 4;

    /// <summary>The host modifier bit for the Windows or Command key.</summary>
    private const uint HostSuper = 8;

    /// <summary>The bytes in one 32-bit pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The bits in one colour component.</summary>
    private const int BitsPerComponent = 8;

    /// <summary>The wheel delta for one notch, matching WHEEL_DELTA on Windows.</summary>
    private const double WheelNotch = 120.0;

    /// <summary>The first printable Unicode scalar, after the C0 control characters.</summary>
    private const int FirstPrintable = 32;

    /// <summary>The Unicode delete control character.</summary>
    private const int Delete = 127;

    /// <summary>The start of the private-use range AppKit uses for function-key characters.</summary>
    private const int FunctionKeyStart = 0xF700;

    /// <summary>The end of the private-use range AppKit uses for function-key characters.</summary>
    private const int FunctionKeyEnd = 0xF8FF;

    /// <summary>The windows on this thread by native handle, used to route events.</summary>
    private static readonly Dictionary<IntPtr, MacWindow> Windows = [];

    /// <summary>The Cocoa window.</summary>
    private readonly NSWindow _window;

    /// <summary>Tracks user-close suppression during owned native dialogs.</summary>
    private readonly FolderDialogCloseGuard _dialogClose = new();

    /// <summary>Roots the native close delegate for the lifetime of the window.</summary>
    private readonly CloseDelegate _closeDelegate;

    /// <summary>The modifier keys currently down, by Mac key code.</summary>
    private readonly HashSet<ushort> _heldModifierKeys = [];

    /// <summary>The pixel buffer a frame is copied into before Core Graphics snapshots it.</summary>
    private byte[] _pixels = [];

    /// <summary>The display scale last applied to the layer.</summary>
    private double _layerScale;

    /// <summary>Initializes a new instance of the <see cref="MacWindow"/> class.</summary>
    /// <param name="window">The Cocoa window.</param>
    private MacWindow(NSWindow window)
    {
        _window = window;
        _closeDelegate = new(_dialogClose, PlaceChildSources);
        _window.Delegate = _closeDelegate;
        Windows[window.Handle] = this;
    }

    /// <summary>Gets the ordered input waiting for the host.</summary>
    internal InputQueue Input { get; } = new();

    /// <summary>Gets the pointer x position in client pixels.</summary>
    internal float PointerX { get; private set; }

    /// <summary>Gets the pointer y position in client pixels.</summary>
    internal float PointerY { get; private set; }

    /// <summary>Gets whether the primary mouse button is held.</summary>
    internal bool LeftButtonDown { get; private set; }

    /// <summary>Gets a value indicating whether the window is still showing or minimised.</summary>
    internal bool IsOpen => _window.IsVisible || _window.IsMiniaturized;

    /// <summary>Gets the Cocoa window for platform-owned modal presentation.</summary>
    internal NSWindow CocoaWindow => _window;

    /// <summary>Gets a value indicating whether the window is the key window.</summary>
    internal bool IsActive => _window.IsKeyWindow;

    /// <summary>Gets the display scale of the window's screen.</summary>
    internal double Scale => _window.BackingScaleFactor;

    /// <inheritdoc />
    public void Dispose()
    {
        _ = Windows.Remove(_window.Handle);
        LeaveParent();
        try
        {
            _window.Close();
        }
        finally
        {
            _window.Delegate = null;
            _closeDelegate.Dispose();
            _dragSource?.Dispose();
            DetachAccessibility();
            _view?.Dispose();
            _backdropView?.Dispose();
            _customTimer?.Invalidate();
            _customTimer?.Dispose();
            _customTimer = null;
        }
    }

    /// <summary>Creates a titled window and shows it unless it is created hidden.</summary>
    /// <param name="title">The window title.</param>
    /// <param name="width">The client width in points.</param>
    /// <param name="height">The client height in points.</param>
    /// <param name="show">Whether the window is shown at once.</param>
    /// <param name="chrome">The chrome of the window, or null for a window with a title bar, a sizing border and all buttons.</param>
    /// <returns>The created window.</returns>
    internal static MacWindow Create(string title, int width, int height, bool show = true, NativeWindowChrome? chrome = null)
    {
        EnsureApplication();
        var requested = chrome ?? new(WindowStyle.SingleBorderWindow, ResizeMode.CanResize, true, false);
        var window = CreateCocoaWindow(new(0, 0, width, height), requested);
        window.Title = title;
        window.AcceptsMouseMovedEvents = true;
        window.ReleaseWhenClosed(false);
        window.Center();
        MacWindow created = new(window) { _transparent = requested.AllowsTransparency };
        _ = created.SetImmersiveDarkMode(false);
        created.ApplyChromeDetails(requested);
        created.PrepareContent();
        if (show)
        {
            window.MakeKeyAndOrderFront(null);
        }

        return created;
    }

    /// <summary>Creates a borderless popup owned by another window that never takes activation.</summary>
    /// <param name="owner">The owner window.</param>
    /// <param name="bounds">The popup client rectangle in logical top-left screen coordinates.</param>
    /// <returns>The shown popup.</returns>
    internal static MacWindow CreatePopup(MacWindow owner, CGRect bounds)
    {
        ArgumentNullException.ThrowIfNull(owner);
        EnsureApplication();
        NSPanel panel = new(ToCocoa(bounds), NSWindowStyle.NonactivatingPanel, NSBackingStore.Buffered, false)
        {
            Level = NSWindowLevel.PopUpMenu,
            AcceptsMouseMovedEvents = true,
            HasShadow = true,
        };
        panel.ReleaseWhenClosed(false);
        MacWindow created = new(panel);
        created.PrepareContent();
        owner._window.AddChildWindow(panel, NSWindowOrderingMode.Above);
        panel.OrderFrontRegardless();
        return created;
    }

    /// <summary>Gets the height of the primary screen, the origin of Cocoa's flipped screen coordinates.</summary>
    /// <returns>The height in points.</returns>
    internal static double PrimaryScreenHeight() => NSScreen.Screens[0].Frame.Height;

    /// <summary>Gets the display scale of the main screen.</summary>
    /// <returns>The scale factor.</returns>
    internal static double SystemScale() => NSScreen.MainScreen?.BackingScaleFactor ?? 1;

    /// <summary>Handles a bounded batch of waiting events for this thread's windows.</summary>
    internal static void PumpEvents()
    {
        using NSAutoreleasePool pool = new();
        BoundedNativeEventPump.Drain(ProcessOneEvent, NativeEventBurst);
    }

    /// <summary>Starts the Cocoa application the first time a window or dialog is shown.</summary>
    internal static void EnsureApplication()
    {
        if (NSApplication.SharedApplication.ActivationPolicy == NSApplicationActivationPolicy.Regular)
        {
            return;
        }

        NSApplication.Init();
        var application = NSApplication.SharedApplication;
        application.ActivationPolicy = NSApplicationActivationPolicy.Regular;
        application.FinishLaunching();

        // NSRunningApplication.Activate works on every supported macOS; NSApplication's activateIgnoringOtherApps is deprecated from 14.
        _ = NSRunningApplication.CurrentApplication.Activate(NSApplicationActivationOptions.ActivateAllWindows);
    }

    /// <summary>Rejects native user-close requests until the returned lease ends.</summary>
    /// <returns>A nesting-aware modal lease.</returns>
    internal IDisposable EnterDialogModal() => _dialogClose.Enter();

    /// <summary>Reads the client size in points.</summary>
    /// <param name="width">Receives the width.</param>
    /// <param name="height">Receives the height.</param>
    internal void GetClientSize(out double width, out double height)
    {
        var frame = _window.ContentView!.Frame;
        width = frame.Width;
        height = frame.Height;
    }

    /// <summary>Reads the screen position of the client area's top-left corner in logical points.</summary>
    /// <returns>The position.</returns>
    internal CGPoint ClientOrigin()
    {
        var frame = _window.Frame;
        var contentHeight = _window.ContentView!.Frame.Height;
        return new(frame.X, PrimaryScreenHeight() - (frame.Y + contentHeight));
    }

    /// <summary>Reads the work area of the window's screen in logical top-left screen coordinates.</summary>
    /// <returns>The work area.</returns>
    internal CGRect WorkArea()
    {
        var visible = (_window.Screen ?? NSScreen.MainScreen!).VisibleFrame;
        return new(visible.X, PrimaryScreenHeight() - (visible.Y + visible.Height), visible.Width, visible.Height);
    }

    /// <summary>Moves and sizes the window to a screen rectangle.</summary>
    /// <param name="bounds">The client rectangle in logical top-left screen coordinates.</param>
    internal void MoveTo(CGRect bounds) => _window.SetFrame(ToCocoa(bounds), true);

    /// <summary>Keeps the window above others or at the normal level.</summary>
    /// <param name="topmost">Whether the window stays on top.</param>
    internal void SetTopmost(bool topmost) => _window.Level = topmost ? NSWindowLevel.Floating : NSWindowLevel.Normal;

    /// <summary>Shows a frame.</summary>
    /// <param name="pixels">The first of width times height 32-bit 0x00RRGGBB pixels.</param>
    /// <param name="width">The frame width in pixels.</param>
    /// <param name="height">The frame height in pixels.</param>
    /// <returns><see langword="true"/> when the frame was shown.</returns>
    internal bool Present(IntPtr pixels, int width, int height)
    {
        var layer = _window.ContentView?.Layer;
        if (pixels == IntPtr.Zero || layer is null || width <= 0 || height <= 0)
        {
            return false;
        }

        var size = checked(width * height * BytesPerPixel);
        if (_pixels.Length != size)
        {
            _pixels = new byte[size];
        }

        Marshal.Copy(pixels, _pixels, 0, size);
        using var space = CGColorSpace.CreateDeviceRGB();
        var alpha = _transparent || _backdropView is not null ? CGBitmapFlags.PremultipliedFirst : CGBitmapFlags.NoneSkipFirst;
        using CGBitmapContext context = new(_pixels, width, height, BitsPerComponent, width * BytesPerPixel, space, alpha | CGBitmapFlags.ByteOrder32Little);
        using var image = context.ToImage();
        if (Math.Abs(_layerScale - Scale) > double.Epsilon)
        {
            layer.ContentsScale = (nfloat)Scale;
            _layerScale = Scale;
        }

        layer.Contents = image;
        return true;
    }

    /// <summary>Checks whether an event is a key press, release or modifier change.</summary>
    /// <param name="type">The event type.</param>
    /// <returns>Whether the event is a keyboard event.</returns>
    private static bool IsKeyboardEvent(NSEventType type) => type is NSEventType.KeyDown or NSEventType.KeyUp or NSEventType.FlagsChanged;

    /// <summary>Processes one waiting AppKit event, if available.</summary>
    /// <returns>Whether an event was processed.</returns>
    private static bool ProcessOneEvent()
    {
        var application = NSApplication.SharedApplication;
        if (application.NextEvent(NSEventMask.AnyEvent, NSDate.DistantPast, NSRunLoopMode.Default, true) is not { } nativeEvent)
        {
            return false;
        }

        var handled = nativeEvent.Window is { } target && Windows.TryGetValue(target.Handle, out var window) && window.Handle(nativeEvent);
        if (handled && IsKeyboardEvent(nativeEvent.Type))
        {
            return true;
        }

        application.SendEvent(nativeEvent);
        return true;
    }

    /// <summary>Converts a top-left logical screen rectangle to Cocoa's bottom-left coordinates.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <returns>The Cocoa rectangle.</returns>
    private static CGRect ToCocoa(CGRect bounds) =>
        new(bounds.X, PrimaryScreenHeight() - (bounds.Y + bounds.Height), bounds.Width, bounds.Height);

    /// <summary>Converts Cocoa modifier flags to the host's modifier bits.</summary>
    /// <param name="flags">The Cocoa flags.</param>
    /// <returns>The host modifier flags.</returns>
    private static uint ToModifiers(NSEventModifierMask flags)
    {
        var result = 0U;
        result |= (flags & NSEventModifierMask.AlternateKeyMask) != 0 ? HostAlt : 0U;
        result |= (flags & NSEventModifierMask.ControlKeyMask) != 0 ? HostControl : 0U;
        result |= (flags & NSEventModifierMask.ShiftKeyMask) != 0 ? HostShift : 0U;
        result |= (flags & NSEventModifierMask.CommandKeyMask) != 0 ? HostSuper : 0U;
        return result;
    }

    /// <summary>Maps a Cocoa other-button number to a host button identity.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <returns>The host button.</returns>
    private static uint OtherButton(NSEvent nativeEvent) => MacMouseButtons.FromOtherButtonNumber((long)nativeEvent.ButtonNumber);

    /// <summary>Makes the content layer-backed and tracks the pointer entering and leaving it.</summary>
    private void PrepareContent()
    {
        var view = InstallContentView();
        view.WantsLayer = true;
        const NSTrackingAreaOptions Options = NSTrackingAreaOptions.MouseEnteredAndExited | NSTrackingAreaOptions.MouseMoved
            | NSTrackingAreaOptions.ActiveAlways | NSTrackingAreaOptions.InVisibleRect;
        NSTrackingArea area = new(view.Bounds, Options, view, null);
        view.AddTrackingArea(area);
    }

    /// <summary>Queues the input an event carries, unless an edge drag or a drag session of the window follows the pointer.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <returns>Whether the event was input this window consumes.</returns>
    private bool HandleInput(NSEvent nativeEvent) => TrackEdgeResize(nativeEvent) || IsDraggedPointerEvent(nativeEvent) || InputOf(nativeEvent);

    /// <summary>Converts an event to the input it carries.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <returns>Whether the event was input this window consumes.</returns>
    private bool InputOf(NSEvent nativeEvent) => nativeEvent.Type switch
    {
        NSEventType.LeftMouseDown => ButtonChanged(nativeEvent, LeftButton, pressed: true),
        NSEventType.LeftMouseUp => ButtonChanged(nativeEvent, LeftButton, pressed: false),
        NSEventType.RightMouseDown => ButtonChanged(nativeEvent, RightButton, pressed: true),
        NSEventType.RightMouseUp => ButtonChanged(nativeEvent, RightButton, pressed: false),
        NSEventType.OtherMouseDown => ButtonChanged(nativeEvent, OtherButton(nativeEvent), pressed: true),
        NSEventType.OtherMouseUp => ButtonChanged(nativeEvent, OtherButton(nativeEvent), pressed: false),
        NSEventType.MouseMoved or NSEventType.LeftMouseDragged or NSEventType.RightMouseDragged or NSEventType.OtherMouseDragged
            or NSEventType.MouseEntered => PointerMoved(nativeEvent),
        NSEventType.MouseExited => PointerLeft(),
        NSEventType.ScrollWheel => Scrolled(nativeEvent),
        NSEventType.KeyDown => KeyChanged(nativeEvent, pressed: true),
        NSEventType.KeyUp => KeyChanged(nativeEvent, pressed: false),
        NSEventType.FlagsChanged => ModifierChanged(nativeEvent),
        _ => false,
    };

    /// <summary>Records the pointer position from an event, in client pixels with a top-left origin.</summary>
    /// <param name="nativeEvent">The event.</param>
    private void Locate(NSEvent nativeEvent)
    {
        var location = nativeEvent.LocationInWindow;
        var contentHeight = _window.ContentView!.Frame.Height;
        PointerX = (float)(location.X * Scale);
        PointerY = (float)((contentHeight - location.Y) * Scale);
    }

    /// <summary>Queues pointer motion.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool PointerMoved(NSEvent nativeEvent)
    {
        Locate(nativeEvent);
        ApplyCursor();
        Input.Push(PointerPacket(InputPacket.PointerMoved, 0));
        return true;
    }

    /// <summary>Queues a pointer exit.</summary>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool PointerLeft()
    {
        ReleasePointer();
        Input.Push(PointerPacket(InputPacket.PointerExited, 0));
        return true;
    }

    /// <summary>Queues a button transition.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <param name="button">The host button identity.</param>
    /// <param name="pressed">Whether the button went down.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool ButtonChanged(NSEvent nativeEvent, uint button, bool pressed)
    {
        Locate(nativeEvent);
        _lastPress = pressed ? nativeEvent : _lastPress;
        LeftButtonDown = button == LeftButton ? pressed : LeftButtonDown;
        Input.Push(PointerPacket(pressed ? InputPacket.PointerPressed : InputPacket.PointerReleased, button));
        return true;
    }

    /// <summary>Queues a scroll as a wheel movement: lines scale to notches, precise trackpad deltas to pixels.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool Scrolled(NSEvent nativeEvent)
    {
        Locate(nativeEvent);
        var factor = nativeEvent.HasPreciseScrollingDeltas ? Scale : WheelNotch;
        Input.Push(new InputPacket
        {
            Category = InputPacket.WheelCategory,
            X = PointerX,
            Y = PointerY,
            Horizontal = (int)Math.Round((double)nativeEvent.ScrollingDeltaX * factor),
            Vertical = (int)Math.Round((double)nativeEvent.ScrollingDeltaY * factor),
            Modifiers = ToModifiers(nativeEvent.ModifierFlags),
        });
        return true;
    }

    /// <summary>Queues a key transition and its typed text.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <param name="pressed">Whether the key went down.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool KeyChanged(NSEvent nativeEvent, bool pressed)
    {
        var modifiers = ToModifiers(nativeEvent.ModifierFlags);
        var outcome = InputMethodOutcome(nativeEvent, pressed, modifiers);
        if (outcome == MacKeyOutcome.Composing)
        {
            return true;
        }

        PushKey(nativeEvent, pressed, modifiers);

        // Text that the input method inserted, and the keys that it turned into commands, reach the host as notifications, not as characters.
        if (!pressed || outcome != MacKeyOutcome.NotHandled || (modifiers & (HostControl | HostSuper)) != 0)
        {
            return true;
        }

        PushText(nativeEvent.Characters, modifiers);
        return true;
    }

    /// <summary>Gives a key press to the input method when the focused control takes composition and no command modifier is held.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <param name="pressed">Whether the key went down.</param>
    /// <param name="modifiers">The host modifiers of the event.</param>
    /// <returns>What the input method did with the event, or <see cref="MacKeyOutcome.NotHandled"/> when it was not asked.</returns>
    private MacKeyOutcome InputMethodOutcome(NSEvent nativeEvent, bool pressed, uint modifiers) =>
        pressed && TextInput.IsEnabled && (modifiers & (HostControl | HostSuper)) == 0
            ? ProcessWithInputMethod(nativeEvent)
            : MacKeyOutcome.NotHandled;

    /// <summary>Queues the key packet of a key transition when the key has a host mapping.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <param name="pressed">Whether the key went down.</param>
    /// <param name="modifiers">The host modifiers of the event.</param>
    private void PushKey(NSEvent nativeEvent, bool pressed, uint modifiers)
    {
        var key = MacKeyMap.Map(nativeEvent.KeyCode);
        if (key == HostKey.None)
        {
            return;
        }

        Input.Push(new InputPacket
        {
            Category = InputPacket.KeyboardCategory,
            Kind = pressed ? InputPacket.KeyPressed : InputPacket.KeyReleased,
            Key = (uint)key,
            Modifiers = modifiers,
            Repeat = pressed && nativeEvent.IsARepeat ? 1U : 0U,
        });
    }

    /// <summary>Queues a modifier key press or release; Cocoa reports both as flag changes, so each key toggles.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool ModifierChanged(NSEvent nativeEvent)
    {
        var code = nativeEvent.KeyCode;
        var key = MacKeyMap.Map(code);
        if (key == HostKey.None)
        {
            return true;
        }

        var pressed = _heldModifierKeys.Add(code);
        if (!pressed)
        {
            _ = _heldModifierKeys.Remove(code);
        }

        Input.Push(new InputPacket
        {
            Category = InputPacket.KeyboardCategory,
            Kind = pressed ? InputPacket.KeyPressed : InputPacket.KeyReleased,
            Key = (uint)key,
            Modifiers = ToModifiers(nativeEvent.ModifierFlags),
        });
        return true;
    }

    /// <summary>Queues each printable scalar of a key's characters as typed text.</summary>
    /// <param name="characters">The event's characters.</param>
    /// <param name="modifiers">The held modifiers.</param>
    private void PushText(string? characters, uint modifiers)
    {
        if (string.IsNullOrEmpty(characters))
        {
            return;
        }

        foreach (var rune in characters.EnumerateRunes())
        {
            var value = rune.Value;
            if (value < FirstPrintable || value == Delete || value is >= FunctionKeyStart and <= FunctionKeyEnd)
            {
                continue;
            }

            Input.Push(new InputPacket
            {
                Category = InputPacket.KeyboardCategory,
                Kind = InputPacket.TextCommitted,
                Scalar = (uint)value,
                Modifiers = modifiers,
            });
        }
    }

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

    /// <summary>Adapts the close guard and the placement of child sources to the callbacks of the AppKit window delegate.</summary>
    /// <param name="guard">The per-window modal state.</param>
    /// <param name="resized">Runs after the window changed its size.</param>
    private sealed class CloseDelegate(FolderDialogCloseGuard guard, Action resized) : NSWindowDelegate
    {
        /// <inheritdoc />
        public override bool WindowShouldClose(NSObject sender) => guard.AllowsUserClose;

        /// <inheritdoc />
        public override void DidResize(NSNotification notification) => resized();
    }
}
