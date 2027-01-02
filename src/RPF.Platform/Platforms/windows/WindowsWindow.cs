// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>A Win32 window that reports ordered input and shows frames drawn by the host.</summary>
internal sealed unsafe partial class WindowsWindow : IDisposable
{
    /// <summary>The name of the window class every window uses.</summary>
    private const string ClassName = "RpfPresentationWindow";

    /// <summary>The time in milliseconds in which the answer of the application to a query to end the session is reused for the other windows.</summary>
    private const long SessionQueryWindowMilliseconds = 2000;

    /// <summary>The bit position of the previous-key-state flag in a key message's longParameter.</summary>
    private const int PreviousStateShift = 30;

    /// <summary>The host identity of the left mouse button.</summary>
    private const uint LeftButton = 1;

    /// <summary>The host identity of the right mouse button.</summary>
    private const uint RightButton = 2;

    /// <summary>The host identity of the middle mouse button.</summary>
    private const uint MiddleButton = 3;

    /// <summary>The number of bits in a word.</summary>
    private const int WordBits = 16;

    /// <summary>The bytes in one 32-bit pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The bits in one 32-bit pixel.</summary>
    private const ushort BitsPerPixel = 32;

    /// <summary>The first UTF-16 high surrogate.</summary>
    private const uint HighSurrogateStart = 0xD800;

    /// <summary>The last UTF-16 high surrogate.</summary>
    private const uint HighSurrogateEnd = 0xDBFF;

    /// <summary>The first UTF-16 low surrogate.</summary>
    private const uint LowSurrogateStart = 0xDC00;

    /// <summary>The last UTF-16 low surrogate.</summary>
    private const uint LowSurrogateEnd = 0xDFFF;

    /// <summary>The first scalar value outside the Basic Multilingual Plane.</summary>
    private const uint SupplementaryStart = 0x10000;

    /// <summary>The number of low bits a surrogate carries.</summary>
    private const int SurrogateBits = 10;

    /// <summary>Serializes DPI initialization and registration, allowing failed registrations to be retried.</summary>
    private static readonly Lock NativeInitializationLock = new();

    /// <summary>Whether the window class has been registered.</summary>
    private static bool _classRegistered;

    /// <summary>Whether the process DPI awareness has been requested.</summary>
    private static bool _dpiRequested;

    /// <summary>The time of the last query to end the session.</summary>
    private static long _lastSessionQueryTick = -1;

    /// <summary>The answer to the last query to end the session.</summary>
    private static nint _lastSessionQueryAnswer;

    /// <summary>The storage of <see cref="Windows"/>, created for each thread on first use.</summary>
    [ThreadStatic]
    private static Dictionary<nint, WindowsWindow>? _windows;

    /// <summary>Whether this window is a popup that must not take activation.</summary>
    private readonly bool _isPopup;

    /// <summary>The last frame shown, kept to repaint after the system invalidates the window.</summary>
    private byte[] _frame = [];

    /// <summary>The width of the stored frame in pixels.</summary>
    private int _frameWidth;

    /// <summary>The height of the stored frame in pixels.</summary>
    private int _frameHeight;

    /// <summary>The mouse buttons currently held.</summary>
    private int _buttonsDown;

    /// <summary>Whether a mouse-leave notification is pending.</summary>
    private bool _tracking;

    /// <summary>The high surrogate received and waiting for its low half, or zero.</summary>
    private uint _pendingHighSurrogate;

    /// <summary>The first failure thrown by the window procedure, rethrown on the next pump.</summary>
    private Exception? _failure;

    /// <summary>The logical minimum outer-window width.</summary>
    private double _minWidth;

    /// <summary>The logical minimum outer-window height.</summary>
    private double _minHeight;

    /// <summary>The logical maximum outer-window width.</summary>
    private double _maxWidth = double.PositiveInfinity;

    /// <summary>The logical maximum outer-window height.</summary>
    private double _maxHeight = double.PositiveInfinity;

    /// <summary>Initializes a new instance of the <see cref="WindowsWindow"/> class.</summary>
    /// <param name="isPopup">Whether the window is a non-activating popup.</param>
    private WindowsWindow(bool isPopup) => _isPopup = isPopup;

    /// <summary>Gets the native window handle.</summary>
    internal nint Handle { get; private set; }

    /// <summary>Gets the ordered input waiting for the host.</summary>
    internal InputQueue Input { get; } = new();

    /// <summary>Gets whether the window is open: not yet asked to close.</summary>
    internal bool IsOpen { get; private set; } = true;

    /// <summary>Gets whether the window is the active window.</summary>
    internal bool IsActive { get; private set; }

    /// <summary>Gets whether the primary mouse button is held.</summary>
    internal bool LeftButtonDown { get; private set; }

    /// <summary>Gets the pointer x position in client pixels.</summary>
    internal float PointerX { get; private set; }

    /// <summary>Gets the pointer y position in client pixels.</summary>
    internal float PointerY { get; private set; }

    /// <summary>Gets the display scale of the monitor the window is on.</summary>
    internal double Scale
    {
        get
        {
            var dpi = UnsafeNativeMethods.GetDpiForWindow(Handle);
            return dpi == 0 ? SystemScale() : dpi / Win32.DefaultDpi;
        }
    }

    /// <summary>Gets the windows of the calling thread by handle, used to route window procedure calls.</summary>
    /// <remarks>A window belongs to the thread that created it, so each thread has its own table and no lock is needed.</remarks>
    private static Dictionary<nint, WindowsWindow> Windows => _windows ??= [];

    /// <inheritdoc />
    public void Dispose()
    {
        if (Handle == 0)
        {
            return;
        }

        var handle = Handle;
        Handle = 0;
        IsOpen = false;
        StopTextServices();
        _ = UnsafeNativeMethods.DestroyWindow(handle);
        _ = Windows.Remove(handle);
        ReleaseOwnedIcon();
    }

    /// <summary>Combines one dimension's native and requested tracking sizes.</summary>
    /// <param name="minimum">The native minimum.</param>
    /// <param name="maximum">The native maximum.</param>
    /// <param name="requestedMinimum">The logical minimum.</param>
    /// <param name="requestedMaximum">The logical maximum.</param>
    /// <param name="scale">Physical pixels per device-independent unit.</param>
    internal static void ApplyTrackSize(ref int minimum, ref int maximum, double requestedMinimum, double requestedMaximum, double scale)
    {
        if (requestedMinimum > 0)
        {
            minimum = Math.Max(minimum, (int)Math.Clamp(Math.Ceiling(requestedMinimum * scale), 0, int.MaxValue));
        }

        if (double.IsFinite(requestedMaximum))
        {
            maximum = (int)Math.Clamp(Math.Floor(requestedMaximum * scale), 0, int.MaxValue);
        }

        maximum = Math.Max(minimum, maximum);
    }

    /// <summary>Creates a top-level window.</summary>
    /// <param name="title">The window title.</param>
    /// <param name="width">The client width in device-independent units.</param>
    /// <param name="height">The client height in device-independent units.</param>
    /// <param name="show">Whether to show the window immediately.</param>
    /// <param name="owner">The owner HWND, or zero.</param>
    /// <param name="chrome">The chrome of the window, or null for a window with a caption, a sizing border and a taskbar button.</param>
    /// <returns>The created window.</returns>
    internal static WindowsWindow Create(string title, int width, int height, bool show = true, nint owner = 0, NativeWindowChrome? chrome = null)
    {
        EnsureClass();
        WindowsWindow window = new(isPopup: false);
        var scale = SystemScale();
        var rect = new NativeRect { Right = (int)Math.Ceiling(width * scale), Bottom = (int)Math.Ceiling(height * scale) };
        var dpi = (uint)Math.Round(scale * Win32.DefaultDpi);
        var style = Win32.OverlappedWindow;
        var extendedStyle = 0U;
        if (chrome is { } requested)
        {
            window._chrome = requested;
            (style, extendedStyle) = WindowsChromeStyles.Compute(requested);
        }

        if (chrome is { Frame: { } framed })
        {
            // The client area of a window with a chrome is the whole window except the edges that keep the frame of the system.
            var frameSize = WindowsChromeFrame.FrameSize(framed.NonClientFrameEdges, SizingBorder(scale));
            rect.Right += frameSize.X;
            rect.Bottom += frameSize.Y;
        }
        else
        {
            _ = UnsafeNativeMethods.AdjustWindowRectExForDpi(&rect, style, 0, extendedStyle, dpi);
        }

        window.Handle = UnsafeNativeMethods.CreateWindowEx(
            extendedStyle,
            ClassName,
            title,
            style,
            Win32.UseDefault,
            Win32.UseDefault,
            rect.Width,
            rect.Height,
            owner,
            0,
            UnsafeNativeMethods.GetModuleHandle(null),
            0);
        try
        {
            window.Register();
            window._explicitOwner = owner;
            window.SetFrame(window._chrome.Frame);
            if (chrome is { ShowInTaskbar: false })
            {
                _ = window.ApplyOwner();
            }

            if (show)
            {
                window.Show();
            }

            return window;
        }
        catch
        {
            window.Dispose();
            throw;
        }
    }

    /// <summary>Creates a popup owned by another window and shows it without activating it.</summary>
    /// <param name="owner">The owner window.</param>
    /// <param name="screenBounds">The popup client rectangle in physical screen pixels.</param>
    /// <param name="activate">Whether the popup takes activation when shown.</param>
    /// <returns>The shown popup.</returns>
    internal static WindowsWindow CreatePopup(WindowsWindow owner, NativeRect screenBounds, bool activate)
    {
        ArgumentNullException.ThrowIfNull(owner);
        EnsureClass();
        WindowsWindow window = new(isPopup: !activate);
        window.Handle = UnsafeNativeMethods.CreateWindowEx(
            activate ? Win32.ExToolWindow : Win32.ExToolWindow | Win32.ExNoActivate,
            ClassName,
            string.Empty,
            Win32.Popup,
            screenBounds.Left,
            screenBounds.Top,
            screenBounds.Width,
            screenBounds.Height,
            owner.Handle,
            0,
            UnsafeNativeMethods.GetModuleHandle(null),
            0);
        window.Register();
        _ = UnsafeNativeMethods.ShowWindow(window.Handle, activate ? Win32.ShowNormal : Win32.ShowNoActivate);
        return window;
    }

    /// <summary>Creates an invisible window that can own the clipboard.</summary>
    /// <returns>The hidden window handle.</returns>
    internal static nint CreateHiddenOwner()
    {
        EnsureClass();
        return UnsafeNativeMethods.CreateWindowEx(0, ClassName, string.Empty, Win32.Popup, 0, 0, 0, 0, 0, 0, UnsafeNativeMethods.GetModuleHandle(null), 0);
    }

    /// <summary>Reads the DPI scale of the system.</summary>
    /// <returns>The scale, one at 96 DPI.</returns>
    internal static double SystemScale()
    {
        RequestDpiAwareness();
        var dpi = UnsafeNativeMethods.GetDpiForSystem();
        return dpi == 0 ? 1 : dpi / Win32.DefaultDpi;
    }

    /// <summary>Handles every waiting message for this thread's windows and rethrows any failure from a handler.</summary>
    internal static void PumpMessages()
    {
        Msg message;
        while (UnsafeNativeMethods.PeekMessage(&message, 0, 0, 0, Win32.RemoveMessage) != 0)
        {
            _ = UnsafeNativeMethods.TranslateMessage(&message);
            _ = UnsafeNativeMethods.DispatchMessage(&message);
        }

        foreach (var window in Windows.Values)
        {
            window.RethrowFailure();
        }
    }

    /// <summary>Shows this window.</summary>
    internal void Show() => _ = UnsafeNativeMethods.ShowWindow(Handle, Win32.ShowNormal);

    /// <summary>Updates the logical outer-window tracking constraints.</summary>
    /// <param name="minWidth">Minimum width in device-independent units.</param>
    /// <param name="minHeight">Minimum height in device-independent units.</param>
    /// <param name="maxWidth">Maximum width in device-independent units.</param>
    /// <param name="maxHeight">Maximum height in device-independent units.</param>
    internal void SetSizeConstraints(double minWidth, double minHeight, double maxWidth, double maxHeight)
    {
        _minWidth = minWidth;
        _minHeight = minHeight;
        _maxWidth = maxWidth;
        _maxHeight = maxHeight;
        ConstrainCurrentSize();
    }

    /// <summary>Sets the requested logical outer size without moving or activating the window.</summary>
    /// <param name="width">The width in device-independent units, or NaN to preserve it.</param>
    /// <param name="height">The height in device-independent units, or NaN to preserve it.</param>
    internal void SetRequestedSize(double width, double height)
    {
        if (Handle == 0 || (double.IsNaN(width) && double.IsNaN(height)))
        {
            return;
        }

        var nonNormal = IsNonNormal();
        NativeWindowPlacement placement = new() { Length = (uint)sizeof(NativeWindowPlacement) };
        NativeRect rect = default;
        if (nonNormal)
        {
            if (UnsafeNativeMethods.GetWindowPlacement(Handle, &placement) == 0)
            {
                return;
            }

            rect = placement.NormalPosition;
        }
        else if (UnsafeNativeMethods.GetWindowRect(Handle, &rect) == 0)
        {
            return;
        }

        var (physicalWidth, physicalHeight) = ConstrainRequestedSize(width, height, rect);
        if (physicalWidth == rect.Width && physicalHeight == rect.Height)
        {
            return;
        }

        if (nonNormal)
        {
            SetRestoreSize(placement, rect, physicalWidth, physicalHeight);
            return;
        }

        _ = UnsafeNativeMethods.SetWindowPos(Handle, 0, 0, 0, physicalWidth, physicalHeight, Win32.SwpNoMove | Win32.SwpNoZOrder | Win32.SwpNoActivate);
    }

    /// <summary>Reads the client size.</summary>
    /// <param name="width">Receives the width in pixels.</param>
    /// <param name="height">Receives the height in pixels.</param>
    internal void GetClientSize(out int width, out int height)
    {
        NativeRect rect;
        _ = UnsafeNativeMethods.GetClientRect(Handle, &rect);
        width = rect.Width;
        height = rect.Height;
    }

    /// <summary>Reads the screen position of the client area's top-left corner.</summary>
    /// <returns>The position in physical pixels.</returns>
    internal NativePoint ClientOrigin()
    {
        NativePoint origin = default;
        _ = UnsafeNativeMethods.ClientToScreen(Handle, &origin);
        return origin;
    }

    /// <summary>Reads the work area of the monitor the window is on.</summary>
    /// <returns>The work area in physical pixels.</returns>
    internal NativeRect WorkArea()
    {
        var monitor = UnsafeNativeMethods.MonitorFromWindow(Handle, Win32.MonitorNearest);
        MonitorInfo info = new() { Size = (uint)sizeof(MonitorInfo) };
        _ = UnsafeNativeMethods.GetMonitorInfo(monitor, &info);
        return info.Work;
    }

    /// <summary>Moves and sizes the window to a screen rectangle without activating it.</summary>
    /// <param name="screenBounds">The client rectangle in physical screen pixels.</param>
    internal void MoveTo(NativeRect screenBounds) =>
        _ = UnsafeNativeMethods.SetWindowPos(Handle, 0, screenBounds.Left, screenBounds.Top, screenBounds.Width, screenBounds.Height, Win32.SwpNoZOrder | Win32.SwpNoActivate);

    /// <summary>Keeps the window above or level with others.</summary>
    /// <param name="topmost">Whether the window stays on top.</param>
    internal void SetTopmost(bool topmost) =>
        _ = UnsafeNativeMethods.SetWindowPos(Handle, topmost ? Win32.HwndTopmost : Win32.HwndNoTopmost, 0, 0, 0, 0, Win32.SwpNoMove | Win32.SwpNoSize | Win32.SwpNoActivate);

    /// <summary>Sets the title and class icons from an executable's first icon.</summary>
    /// <param name="executablePath">The executable path.</param>
    /// <returns>Whether an icon was applied.</returns>
    internal bool SetIconFrom(string executablePath)
    {
        nint large = 0;
        nint small = 0;
        if (UnsafeNativeMethods.ExtractIconEx(executablePath, 0, &large, &small, 1) == 0)
        {
            return false;
        }

        _ = UnsafeNativeMethods.SendMessage(Handle, Win32.WmSetIcon, Win32.IconBig, large);
        _ = UnsafeNativeMethods.SendMessage(Handle, Win32.WmSetIcon, Win32.IconSmall, small);
        return true;
    }

    /// <summary>Shows a frame and keeps a copy to repaint from.</summary>
    /// <param name="pixels">The first of width times height 32-bit pixels.</param>
    /// <param name="width">The frame width in pixels.</param>
    /// <param name="height">The frame height in pixels.</param>
    /// <returns><see langword="true"/> when the frame was drawn.</returns>
    internal bool Present(nint pixels, int width, int height)
    {
        if (pixels == 0 || width <= 0 || height <= 0)
        {
            return false;
        }

        var size = checked(width * height * BytesPerPixel);
        if (_frame.Length != size)
        {
            _frame = new byte[size];
        }

        new ReadOnlySpan<byte>((void*)pixels, size).CopyTo(_frame);
        _frameWidth = width;
        _frameHeight = height;
        return Paint();
    }

    /// <summary>Reads the window procedure's function pointer.</summary>
    /// <returns>The pointer to <see cref="WindowProcedure"/>.</returns>
    private static nint ProcedurePointer() => (nint)(delegate* unmanaged[Stdcall]<nint, uint, nuint, nint, nint>)&WindowProcedure;

    /// <summary>The Win32 window procedure shared by all windows.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The message result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint WindowProcedure(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        if ((!Windows.TryGetValue(window, out var target) && !TryAdoptCreating(window, out target)) || target is null)
        {
            return UnsafeNativeMethods.DefWindowProc(window, message, wordParameter, longParameter);
        }

        try
        {
            return target.Process(window, message, wordParameter, longParameter);
        }
        catch (Exception error) when (target.Record(error))
        {
            return UnsafeNativeMethods.DefWindowProc(window, message, wordParameter, longParameter);
        }
    }

    /// <summary>Registers the window class and requests per-monitor DPI awareness, once.</summary>
    private static void EnsureClass()
    {
        lock (NativeInitializationLock)
        {
            RequestDpiAwareness();
            if (_classRegistered)
            {
                return;
            }

            fixed (char* name = ClassName)
            {
                WndClassEx description = new()
                {
                    Size = (uint)sizeof(WndClassEx),
                    Style = Win32.ClassStyle,
                    WindowProcedure = ProcedurePointer(),
                    Instance = UnsafeNativeMethods.GetModuleHandle(null),
                    Cursor = UnsafeNativeMethods.LoadCursor(0, Win32.CursorArrow),
                    ClassName = (nint)name,
                };
                if (UnsafeNativeMethods.RegisterClassEx(&description) == 0)
                {
                    throw new InvalidOperationException($"Registering the window class failed with error {Marshal.GetLastPInvokeError()}.");
                }
            }

            _classRegistered = true;
        }
    }

    /// <summary>Asks Windows for per-monitor DPI awareness before any window exists; failure means the manifest already chose.</summary>
    private static void RequestDpiAwareness()
    {
        lock (NativeInitializationLock)
        {
            if (_dpiRequested)
            {
                return;
            }

            _ = UnsafeNativeMethods.SetProcessDpiAwarenessContext(Win32.PerMonitorAwareV2);
            _dpiRequested = true;
        }
    }

    /// <summary>Extracts the signed x coordinate from a mouse message.</summary>
    /// <param name="longParameter">The message parameter.</param>
    /// <returns>The coordinate.</returns>
    private static int SignedLow(nint longParameter) => (short)((uint)longParameter & 0xFFFF);

    /// <summary>Extracts the signed y coordinate from a mouse message.</summary>
    /// <param name="longParameter">The message parameter.</param>
    /// <returns>The coordinate.</returns>
    private static int SignedHigh(nint longParameter) => (short)(((uint)longParameter >> WordBits) & 0xFFFF);

    /// <summary>Asks the application whether the session may end.</summary>
    /// <param name="longParameter">The flags of the request; the high bit tells a logoff from a shutdown.</param>
    /// <returns>One when the session may end, zero when a handler of the application canceled it.</returns>
    private static nint QueryEndSession(nint longParameter)
    {
        if (PresentationRuntime.WindowsApplicationHandlesSessionEnding)
        {
            return 1;
        }

        // Every top-level window of the process is asked, but the application is asked once.
        var now = Environment.TickCount64;
        if (_lastSessionQueryTick >= 0 && now - _lastSessionQueryTick <= SessionQueryWindowMilliseconds)
        {
            return _lastSessionQueryAnswer;
        }

        var reason = ((nuint)longParameter & Win32.EndSessionLogoff) != 0 ? ReasonSessionEnding.Logoff : ReasonSessionEnding.Shutdown;
        _lastSessionQueryAnswer = PresentationRuntime.NotifySessionEnding(reason) ? 1 : 0;
        _lastSessionQueryTick = now;
        return _lastSessionQueryAnswer;
    }

    /// <summary>Combines a surrogate pair into one scalar.</summary>
    /// <param name="high">The high surrogate.</param>
    /// <param name="low">The low surrogate.</param>
    /// <returns>The scalar value.</returns>
    private static uint Combine(uint high, uint low) =>
        SupplementaryStart + ((high - HighSurrogateStart) << SurrogateBits) + (low - LowSurrogateStart);

    /// <summary>Runs the default handling for a message.</summary>
    /// <param name="window">The window receiving the message.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The default result.</returns>
    private static nint Default(nint window, uint message, nuint wordParameter, nint longParameter) => UnsafeNativeMethods.DefWindowProc(window, message, wordParameter, longParameter);

    /// <summary>Checks whether a message reports a change of the desktop: colors, settings, theme, accent, display or keyboard layout.</summary>
    /// <param name="message">The message.</param>
    /// <returns>Whether the message reports such a change.</returns>
    private static bool IsEnvironmentMessage(uint message) =>
        message is Win32.WmSysColorChange or Win32.WmSettingChange or Win32.WmThemeChanged or Win32.WmDwmColorizationColorChanged
            or Win32.WmDisplayChange or Win32.WmInputLangChange;

    /// <summary>Refreshes the system parameters and colors for a broadcast of the desktop, or tells the input language managers about a new layout.</summary>
    /// <param name="window">The native window.</param>
    /// <param name="message">The broadcast identifier.</param>
    /// <param name="wordParameter">The first native argument.</param>
    /// <param name="longParameter">The second native argument.</param>
    /// <returns>The native default result.</returns>
    private static nint EnvironmentChanged(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        if (message == Win32.WmInputLangChange)
        {
            WindowsNativeWindowBackend.RaiseInputLanguageChanged();
        }
        else
        {
            RPF.Presentation.PresentationRuntime.NotifySystemSettingsChanged();
        }

        return Default(window, message, wordParameter, longParameter);
    }

    /// <summary>Checks whether the current size is managed by a minimized or maximized state.</summary>
    /// <returns>Whether to update the restore rectangle.</returns>
    private bool IsNonNormal() => UnsafeNativeMethods.IsIconic(Handle) != 0 || UnsafeNativeMethods.IsZoomed(Handle) != 0;

    /// <summary>Converts and constrains requested dimensions in physical pixels.</summary>
    /// <param name="width">The requested logical width or NaN.</param>
    /// <param name="height">The requested logical height or NaN.</param>
    /// <param name="rect">The current outer bounds.</param>
    /// <returns>The constrained physical dimensions.</returns>
    private (int Width, int Height) ConstrainRequestedSize(double width, double height, NativeRect rect)
    {
        var scale = Scale;
        var minWidth = 0;
        var minHeight = 0;
        var maxWidth = int.MaxValue;
        var maxHeight = int.MaxValue;
        ApplyTrackSize(ref minWidth, ref maxWidth, _minWidth, _maxWidth, scale);
        ApplyTrackSize(ref minHeight, ref maxHeight, _minHeight, _maxHeight, scale);
        var physicalWidth = double.IsNaN(width) ? rect.Width : (int)Math.Clamp(Math.Round(width * scale), 0, int.MaxValue);
        var physicalHeight = double.IsNaN(height) ? rect.Height : (int)Math.Clamp(Math.Round(height * scale), 0, int.MaxValue);
        return (Math.Clamp(physicalWidth, minWidth, maxWidth), Math.Clamp(physicalHeight, minHeight, maxHeight));
    }

    /// <summary>Updates the normal restore rectangle without displaying a hidden window.</summary>
    /// <param name="placement">The current placement.</param>
    /// <param name="rect">The normal rectangle.</param>
    /// <param name="width">The requested physical width.</param>
    /// <param name="height">The requested physical height.</param>
    private void SetRestoreSize(NativeWindowPlacement placement, NativeRect rect, int width, int height)
    {
        rect.Right = (int)Math.Clamp((long)rect.Left + width, int.MinValue, int.MaxValue);
        rect.Bottom = (int)Math.Clamp((long)rect.Top + height, int.MinValue, int.MaxValue);
        placement.NormalPosition = rect;
        if (UnsafeNativeMethods.IsWindowVisible(Handle) == 0)
        {
            placement.ShowCommand = 0;
        }

        _ = UnsafeNativeMethods.SetWindowPlacement(Handle, &placement);
    }

    /// <summary>Maps a failure from the window procedure to the next pump.</summary>
    /// <param name="error">The failure.</param>
    /// <returns>Always <see langword="true"/>, so the exception is caught and does not cross the native boundary.</returns>
    private bool Record(Exception error)
    {
        _failure ??= error;
        return true;
    }

    /// <summary>Constrains the current outer size without moving or activating a normal window.</summary>
    private void ConstrainCurrentSize()
    {
        if (Handle == 0 || UnsafeNativeMethods.IsIconic(Handle) != 0 || UnsafeNativeMethods.IsZoomed(Handle) != 0)
        {
            return;
        }

        NativeRect rect = default;
        if (UnsafeNativeMethods.GetWindowRect(Handle, &rect) == 0)
        {
            return;
        }

        var scale = Scale;
        var minWidth = 0;
        var minHeight = 0;
        var maxWidth = int.MaxValue;
        var maxHeight = int.MaxValue;
        ApplyTrackSize(ref minWidth, ref maxWidth, _minWidth, _maxWidth, scale);
        ApplyTrackSize(ref minHeight, ref maxHeight, _minHeight, _maxHeight, scale);
        var width = Math.Clamp(rect.Width, minWidth, maxWidth);
        var height = Math.Clamp(rect.Height, minHeight, maxHeight);
        if (width == rect.Width && height == rect.Height)
        {
            return;
        }

        _ = UnsafeNativeMethods.SetWindowPos(Handle, 0, 0, 0, width, height, Win32.SwpNoMove | Win32.SwpNoZOrder | Win32.SwpNoActivate);
    }

    /// <summary>Rethrows a failure recorded in the window procedure.</summary>
    private void RethrowFailure()
    {
        var failure = _failure;
        _failure = null;
        if (failure is null)
        {
            return;
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Adds the new window to the routing table.</summary>
    private void Register()
    {
        if (Handle == 0)
        {
            throw new InvalidOperationException($"Creating the window failed with error {Marshal.GetLastPInvokeError()}.");
        }

        Windows[Handle] = this;

        // An input method is only wanted once a text control takes focus, so a window starts without one.
        if (_isPopup)
        {
            return;
        }

        _ = SetTextInputEnabled(false, TextInputPurpose.Normal);
    }

    /// <summary>Handles one message.</summary>
    /// <param name="window">The window receiving the message.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The message result.</returns>
    private nint ProcessMessage(nint window, uint message, nuint wordParameter, nint longParameter) => message switch
    {
        _ when IsEnvironmentMessage(message) => EnvironmentChanged(window, message, wordParameter, longParameter),
        _ when _customFrame is not null && WindowsChromeFrame.IsFrameMessage(message) => FrameMessage(window, message, wordParameter, longParameter),
        Win32.WmClose => Close(),
        Win32.WmQueryEndSession => QueryEndSession(longParameter),
        Win32.WmGetMinMaxInfo => GetMinMaxInfo(window, message, wordParameter, longParameter),
        Win32.WmActivate => Activate(wordParameter),
        Win32.WmEraseBackground => 1,
        Win32.WmPaint => RepaintRequested(),
        Win32.WmSetCursor => CursorRequested(window, message, wordParameter, longParameter),
        Win32.WmMouseActivate => _isPopup ? Win32.MouseNoActivate : Default(window, message, wordParameter, longParameter),
        Win32.WmMouseMove => PointerMoved(longParameter),
        Win32.WmMouseLeave => PointerLeft(),
        Win32.WmLeftButtonDown => ButtonChanged(LeftButton, pressed: true, longParameter),
        Win32.WmLeftButtonUp => ButtonChanged(LeftButton, pressed: false, longParameter),
        Win32.WmRightButtonDown => ButtonChanged(RightButton, pressed: true, longParameter),
        Win32.WmRightButtonUp => ButtonChanged(RightButton, pressed: false, longParameter),
        Win32.WmMiddleButtonDown => ButtonChanged(MiddleButton, pressed: true, longParameter),
        Win32.WmMiddleButtonUp => ButtonChanged(MiddleButton, pressed: false, longParameter),
        Win32.WmExtraButtonDown => ExtraButtonChanged(wordParameter, pressed: true, longParameter),
        Win32.WmExtraButtonUp => ExtraButtonChanged(wordParameter, pressed: false, longParameter),
        Win32.WmCaptureChanged => CaptureLost(longParameter),
        Win32.WmMouseWheel => Wheel(wordParameter, longParameter, vertical: true),
        Win32.WmMouseHorizontalWheel => Wheel(wordParameter, longParameter, vertical: false),
        Win32.WmKeyDown or Win32.WmSysKeyDown => Key(window, wordParameter, longParameter, pressed: true, message),
        Win32.WmKeyUp or Win32.WmSysKeyUp => Key(window, wordParameter, longParameter, pressed: false, message),
        Win32.WmChar => Text(wordParameter, InputPacket.TextCommitted),
        Win32.WmDeadChar => Text(wordParameter, InputPacket.DeadTextCommitted),
        Imm32.WmImeStartComposition or Imm32.WmImeComposition or Imm32.WmImeEndComposition => ImeComposition(window, message, wordParameter, longParameter),
        Imm32.WmImeNotify => ImeNotify(window, message, wordParameter, longParameter),
        Imm32.WmImeSetContext => ImeSetContext(window, message, wordParameter, longParameter),
        Imm32.WmImeRequest => ImeRequest(window, message, wordParameter, longParameter),
        Win32.WmDpiChanged => DpiChanged(longParameter),
        UiaConstants.WmGetObject => AutomationRequested(window, message, wordParameter, longParameter),
        Win32.WmNonClientDestroy => Destroyed(window, message, wordParameter, longParameter),
        _ => Default(window, message, wordParameter, longParameter),
    };

    /// <summary>Applies logical constraints to the tracking sizes supplied by Windows.</summary>
    /// <param name="window">The native window.</param>
    /// <param name="message">The message identifier.</param>
    /// <param name="wordParameter">The first message parameter.</param>
    /// <param name="longParameter">A pointer to the native tracking information.</param>
    /// <returns>The default message result.</returns>
    private nint GetMinMaxInfo(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        var result = Default(window, message, wordParameter, longParameter);
        if (longParameter == 0)
        {
            return result;
        }

        var info = (NativeMinMaxInfo*)longParameter;
        var scale = Scale;
        var minimum = info->MinTrackSize;
        var maximum = info->MaxTrackSize;
        var minWidth = minimum.X;
        var minHeight = minimum.Y;
        var maxWidth = maximum.X;
        var maxHeight = maximum.Y;
        ApplyTrackSize(ref minWidth, ref maxWidth, _minWidth, _maxWidth, scale);
        ApplyTrackSize(ref minHeight, ref maxHeight, _minHeight, _maxHeight, scale);
        info->MinTrackSize = new NativePoint { X = minWidth, Y = minHeight };
        info->MaxTrackSize = new NativePoint { X = maxWidth, Y = maxHeight };
        return result;
    }

    /// <summary>Marks the window closed; the host destroys it.</summary>
    /// <returns>Zero.</returns>
    private nint Close()
    {
        IsOpen = false;
        return 0;
    }

    /// <summary>Records activation.</summary>
    /// <param name="wordParameter">The activation state in the low word.</param>
    /// <returns>Zero.</returns>
    private nint Activate(nuint wordParameter)
    {
        IsActive = (wordParameter & 0xFFFF) != Win32.ActivateInactive;
        return 0;
    }

    /// <summary>Repaints the stored frame when the system invalidates the window.</summary>
    /// <returns>Zero.</returns>
    private nint RepaintRequested()
    {
        _ = Paint();
        _ = UnsafeNativeMethods.ValidateRect(Handle, null);
        return 0;
    }

    /// <summary>Draws the stored frame into the client area.</summary>
    /// <returns>Whether anything was drawn.</returns>
    private bool Paint()
    {
        if (_chrome.AllowsTransparency)
        {
            return PaintLayered();
        }

        if (_frame.Length == 0 || Handle == 0)
        {
            return false;
        }

        var deviceContext = UnsafeNativeMethods.GetDC(Handle);
        if (deviceContext == 0)
        {
            return false;
        }

        try
        {
            BitmapInfoHeader header = new()
            {
                Size = (uint)sizeof(BitmapInfoHeader),
                Width = _frameWidth,
                Height = -_frameHeight,
                Planes = 1,
                BitCount = BitsPerPixel,
                Compression = Win32.BiRgb,
            };
            fixed (byte* bits = _frame)
            {
                return UnsafeNativeMethods.StretchDIBits(deviceContext, 0, 0, _frameWidth, _frameHeight, 0, 0, _frameWidth, _frameHeight, bits, &header, Win32.DibRgbColors, Win32.SrcCopy) != 0;
            }
        }
        finally
        {
            _ = UnsafeNativeMethods.ReleaseDC(Handle, deviceContext);
        }
    }

    /// <summary>Queues pointer motion and asks for a leave notification.</summary>
    /// <param name="longParameter">The client coordinates.</param>
    /// <returns>Zero.</returns>
    private nint PointerMoved(nint longParameter)
    {
        if (!_tracking)
        {
            TrackMouseEventInfo track = new() { Size = (uint)sizeof(TrackMouseEventInfo), Flags = Win32.TrackLeave, Window = Handle };
            _tracking = UnsafeNativeMethods.TrackMouseEvent(&track) != 0;
        }

        PointerX = SignedLow(longParameter);
        PointerY = SignedHigh(longParameter);
        Input.Push(PointerPacket(InputPacket.PointerMoved, 0));
        return 0;
    }

    /// <summary>Queues a pointer exit.</summary>
    /// <returns>Zero.</returns>
    private nint PointerLeft()
    {
        _tracking = false;
        Input.Push(PointerPacket(InputPacket.PointerExited, 0));
        return 0;
    }

    /// <summary>Queues a button transition and captures the mouse while any button is held.</summary>
    /// <param name="button">The host button identity.</param>
    /// <param name="pressed">Whether the button is now down.</param>
    /// <param name="longParameter">The client coordinates.</param>
    /// <returns>Zero.</returns>
    private nint ButtonChanged(uint button, bool pressed, nint longParameter)
    {
        PointerX = SignedLow(longParameter);
        PointerY = SignedHigh(longParameter);
        if (pressed && _buttonsDown == 0)
        {
            MouseGestureGeneration++;
        }

        _buttonsDown = Math.Max(0, _buttonsDown + (pressed ? 1 : -1));
        LeftButtonDown = button == LeftButton ? pressed : LeftButtonDown;
        if (pressed)
        {
            _ = UnsafeNativeMethods.SetCapture(Handle);
        }
        else if (_buttonsDown == 0 && !_explicitMouseCapture && UnsafeNativeMethods.GetCapture() == Handle)
        {
            _ = UnsafeNativeMethods.ReleaseCapture();
        }

        Input.Push(PointerPacket(pressed ? InputPacket.PointerPressed : InputPacket.PointerReleased, button));
        return 0;
    }

    /// <summary>Queues the transition of an extra mouse button, which Windows asks to be answered with TRUE once handled.</summary>
    /// <param name="wordParameter">The word parameter naming the button.</param>
    /// <param name="pressed">Whether the button is now down.</param>
    /// <param name="longParameter">The client coordinates.</param>
    /// <returns>One when the message was handled, or zero for an unknown button.</returns>
    private nint ExtraButtonChanged(nuint wordParameter, bool pressed, nint longParameter)
    {
        var button = WindowsMouseButtons.ExtraButton(wordParameter);
        if (button == 0)
        {
            return 0;
        }

        _ = ButtonChanged(button, pressed, longParameter);
        return 1;
    }

    /// <summary>Cancels the gesture when another window takes the mouse capture.</summary>
    /// <param name="longParameter">The window gaining capture.</param>
    /// <returns>Zero.</returns>
    private nint CaptureLost(nint longParameter)
    {
        if ((_buttonsDown == 0 && !_explicitMouseCapture) || longParameter == Handle)
        {
            return 0;
        }

        _explicitMouseCapture = false;
        _buttonsDown = 0;
        LeftButtonDown = false;
        Input.Push(PointerPacket(InputPacket.PointerCanceled, 0));
        return 0;
    }

    /// <summary>Queues a wheel movement at the pointer position.</summary>
    /// <param name="wordParameter">The wheel delta in the high word.</param>
    /// <param name="longParameter">The screen coordinates.</param>
    /// <param name="vertical">Whether this is the vertical wheel.</param>
    /// <returns>Zero.</returns>
    private nint Wheel(nuint wordParameter, nint longParameter, bool vertical)
    {
        var delta = (short)((wordParameter >> WordBits) & 0xFFFF);
        var point = new NativePoint { X = SignedLow(longParameter), Y = SignedHigh(longParameter) };
        _ = UnsafeNativeMethods.ScreenToClient(Handle, &point);
        Input.Push(new InputPacket
        {
            Category = InputPacket.WheelCategory,
            X = point.X,
            Y = point.Y,
            Vertical = vertical ? delta : 0,
            Horizontal = vertical ? 0 : delta,
            Modifiers = WindowsKeyMap.CurrentModifiers(),
        });
        return 0;
    }

    /// <summary>Queues a key transition.</summary>
    /// <param name="window">The window receiving the message.</param>
    /// <param name="wordParameter">The virtual-key code.</param>
    /// <param name="longParameter">The key flags.</param>
    /// <param name="pressed">Whether the key went down.</param>
    /// <param name="message">The original message, for system keys that must reach the default handler.</param>
    /// <returns>Zero for ordinary keys; the default result for system keys.</returns>
    private nint Key(nint window, nuint wordParameter, nint longParameter, bool pressed, uint message)
    {
        var key = WindowsKeyMap.Map(wordParameter, longParameter);
        if (key != HostKey.None)
        {
            var repeat = pressed && (((uint)longParameter >> PreviousStateShift) & 1) != 0 ? 1U : 0U;
            Input.Push(new InputPacket
            {
                Category = InputPacket.KeyboardCategory,
                Kind = pressed ? InputPacket.KeyPressed : InputPacket.KeyReleased,
                Key = (uint)key,
                Modifiers = WindowsKeyMap.CurrentModifiers(),
                Repeat = repeat,
            });
        }

        return message is Win32.WmSysKeyDown or Win32.WmSysKeyUp ? Default(window, message, wordParameter, longParameter) : 0;
    }

    /// <summary>Queues typed text, joining UTF-16 surrogate pairs.</summary>
    /// <param name="wordParameter">The UTF-16 code unit.</param>
    /// <param name="kind">The packet kind: committed text, or the accent of a dead key.</param>
    /// <returns>Zero.</returns>
    private nint Text(nuint wordParameter, uint kind)
    {
        var unit = (uint)wordParameter;
        if (unit is >= HighSurrogateStart and <= HighSurrogateEnd)
        {
            _pendingHighSurrogate = unit;
            return 0;
        }

        var scalar = unit;
        if (unit is >= LowSurrogateStart and <= LowSurrogateEnd)
        {
            if (_pendingHighSurrogate == 0)
            {
                return 0;
            }

            scalar = Combine(_pendingHighSurrogate, unit);
        }

        _pendingHighSurrogate = 0;
        Input.Push(new InputPacket
        {
            Category = InputPacket.KeyboardCategory,
            Kind = kind,
            Scalar = scalar,
            Modifiers = WindowsKeyMap.CurrentModifiers(),
        });
        return 0;
    }

    /// <summary>Applies the rectangle Windows suggests when the monitor DPI changes.</summary>
    /// <param name="longParameter">A pointer to the suggested rectangle.</param>
    /// <returns>Zero.</returns>
    private nint DpiChanged(nint longParameter)
    {
        var suggested = *(NativeRect*)longParameter;
        _ = UnsafeNativeMethods.SetWindowPos(Handle, 0, suggested.Left, suggested.Top, suggested.Width, suggested.Height, Win32.SwpNoZOrder | Win32.SwpNoActivate);
        return 0;
    }

    /// <summary>Drops the window from the routing table when Windows finishes destroying it.</summary>
    /// <param name="window">The window receiving the message.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The default result.</returns>
    private nint Destroyed(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        WindowsAutomation.Bridge?.Disconnect(window);
        StopTextServices();
        _ = Windows.Remove(window);
        IsOpen = false;
        Handle = 0;
        return Default(window, message, wordParameter, longParameter);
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
        MouseCaptureGeneration = MouseCaptureGeneration,
        MouseGestureGeneration = MouseGestureGeneration,
    };
}
