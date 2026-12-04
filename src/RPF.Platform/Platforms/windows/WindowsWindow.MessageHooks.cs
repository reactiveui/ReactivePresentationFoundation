// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The message hook and the window source creation of a Win32 window.</summary>
internal sealed unsafe partial class WindowsWindow
{
    /// <summary>The prefix of the name of the window classes of window sources, which differ by their class style.</summary>
    private const string SourceClassPrefix = "RpfHwndSource";

    /// <summary>The hexadecimal format of a class style in a class name.</summary>
    private const string ClassStyleFormat = "X8";

    /// <summary>The class styles that have a registered window class for window sources.</summary>
    private static readonly HashSet<uint> SourceClasses = [];

    /// <summary>The window that is being created on this thread, which receives the messages sent before CreateWindowEx returns.</summary>
    [ThreadStatic]
    private static WindowsWindow? _windowBeingCreated;

    /// <summary>The hook that sees every message before the window handles it, or null.</summary>
    private INativeWindowMessageHook? _messageHook;

    /// <summary>Creates the window of a window source.</summary>
    /// <param name="creation">The class style, style, extended style, position, size, name and parent.</param>
    /// <param name="hook">The hook that sees the messages from the first one on, or null.</param>
    /// <returns>The window, which is visible when its style says so.</returns>
    internal static WindowsWindow CreateSource(NativeHwndSourceCreation creation, INativeWindowMessageHook? hook)
    {
        var className = EnsureSourceClass(creation.ClassStyle);
        var window = new WindowsWindow(isPopup: false) { _messageHook = hook };
        if (creation.UsesPerPixelOpacity)
        {
            window._chrome = window._chrome with { AllowsTransparency = true };
        }

        _windowBeingCreated = window;
        try
        {
            var created = UnsafeNativeMethods.CreateWindowEx(
                creation.ExtendedStyle,
                className,
                creation.Name ?? string.Empty,
                creation.Style,
                creation.X == NativeHwndSourceCreation.UseDefault ? Win32.UseDefault : creation.X,
                creation.Y == NativeHwndSourceCreation.UseDefault ? Win32.UseDefault : creation.Y,
                creation.Width,
                creation.Height,
                (nint)creation.Parent,
                0,
                UnsafeNativeMethods.GetModuleHandle(null),
                0);
            if (created == 0)
            {
                throw new InvalidOperationException($"Creating the window failed with error {Marshal.GetLastPInvokeError()}.");
            }

            window.Handle = created;
            Windows[created] = window;
            return window;
        }
        catch
        {
            window.Dispose();
            throw;
        }
        finally
        {
            _windowBeingCreated = null;
        }
    }

    /// <summary>Gives the messages that arrive before CreateWindowEx returns to the window that is being created.</summary>
    /// <param name="handle">The window the message is for.</param>
    /// <param name="window">The window being created, now known by its handle.</param>
    /// <returns>Whether a window is being created on this thread.</returns>
    internal static bool TryAdoptCreating(nint handle, out WindowsWindow? window)
    {
        window = _windowBeingCreated;
        if (window is null || window.Handle != 0)
        {
            window = null;
            return false;
        }

        window.Handle = handle;
        Windows[handle] = window;
        return true;
    }

    /// <summary>Connects the hook that sees the messages of this window.</summary>
    /// <param name="hook">The hook, or null to remove it.</param>
    internal void SetMessageHook(INativeWindowMessageHook? hook) => _messageHook = hook;

    /// <summary>Resizes the window to a size in physical pixels without moving or activating it.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="isClientSize">Whether the size is the one of the client area.</param>
    /// <returns>Whether the window was resized.</returns>
    internal bool Resize(int width, int height, bool isClientSize)
    {
        if (Handle == 0)
        {
            return false;
        }

        var rect = new NativeRect { Right = width, Bottom = height };
        if (isClientSize)
        {
            var style = (uint)ReadStyle(StyleIndex);
            var extendedStyle = (uint)ReadStyle(ExtendedStyleIndex);
            var dpi = UnsafeNativeMethods.GetDpiForWindow(Handle);
            _ = UnsafeNativeMethods.AdjustWindowRectExForDpi(&rect, style, 0, extendedStyle, dpi == 0 ? (uint)Win32.DefaultDpi : dpi);
        }

        return UnsafeNativeMethods.SetWindowPos(Handle, 0, 0, 0, rect.Width, rect.Height, Win32.SwpNoMove | Win32.SwpNoZOrder | Win32.SwpNoActivate) != 0;
    }

    /// <summary>Registers the window class of a class style for window sources, once.</summary>
    /// <param name="classStyle">The window class style.</param>
    /// <returns>The name of the class.</returns>
    private static string EnsureSourceClass(uint classStyle)
    {
        var name = SourceClassPrefix + classStyle.ToString(ClassStyleFormat, System.Globalization.CultureInfo.InvariantCulture);
        lock (NativeInitializationLock)
        {
            RequestDpiAwareness();
            if (SourceClasses.Contains(classStyle))
            {
                return name;
            }

            fixed (char* className = name)
            {
                WndClassEx description = new()
                {
                    Size = (uint)sizeof(WndClassEx),
                    Style = classStyle,
                    WindowProcedure = ProcedurePointer(),
                    Instance = UnsafeNativeMethods.GetModuleHandle(null),
                    Cursor = UnsafeNativeMethods.LoadCursor(0, Win32.CursorArrow),
                    ClassName = (nint)className,
                };
                if (UnsafeNativeMethods.RegisterClassEx(&description) == 0)
                {
                    throw new InvalidOperationException($"Registering the window class failed with error {Marshal.GetLastPInvokeError()}.");
                }
            }

            _ = SourceClasses.Add(classStyle);
            return name;
        }
    }

    /// <summary>Offers a message to the hook of the window.</summary>
    /// <param name="window">The window receiving the message.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <param name="result">The result when the hook handled the message.</param>
    /// <returns>Whether the hook handled the message.</returns>
    private bool TryHook(nint window, uint message, nuint wordParameter, nint longParameter, out nint result)
    {
        result = 0;
        if (_messageHook is not { } hook)
        {
            return false;
        }

        var handled = hook.TryHandle(window, message, wordParameter, longParameter, out result);
        if (handled && message == Win32.WmNonClientDestroy)
        {
            // The window is gone whatever the hook says, so the host forgets it.
            _ = Windows.Remove(window);
            IsOpen = false;
            Handle = 0;
        }

        return handled;
    }
}
