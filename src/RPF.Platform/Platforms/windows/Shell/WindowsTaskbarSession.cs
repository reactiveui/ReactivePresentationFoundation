// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs (ApplyTaskbarItemInfo, UpdateTaskbar*, WM_COMMAND handling).
using System.Runtime.InteropServices;
using System.Windows.Shell;
using System.Windows.Threading;
using RPF.Platform.Windows.Interop;
using RPF.Presentation;

namespace RPF.Platform.Windows.Shell;

/// <summary>Applies the taskbar item of a window through <c>ITaskbarList3</c>: progress, overlay, thumbnail text and clip, and thumbnail buttons.</summary>
internal sealed unsafe class WindowsTaskbarSession : ITaskbarItemSession
{
    /// <summary>The <c>WM_COMMAND</c> message, which the taskbar sends when a thumbnail button is clicked.</summary>
    private const uint CommandMessage = 0x0111;

    /// <summary>The <c>MSGFLT_ALLOW</c> action.</summary>
    private const uint FilterAllow = 1;

    /// <summary>The <c>MSGFLT_DISALLOW</c> action.</summary>
    private const uint FilterDisallow = 2;

    /// <summary>The number of dots per inch at which a pixel is one device-independent unit.</summary>
    private const double DefaultDpi = 96;

    /// <summary>The number of bits that the notification code of <c>WM_COMMAND</c> is shifted by in the first parameter.</summary>
    private const int NotificationShift = 16;

    /// <summary>The mask of a word of a message parameter.</summary>
    private const nuint WordMask = 0xFFFF;

    /// <summary>The identifier of the subclass of the window.</summary>
    private const nuint SubclassIdentifier = 0x52504654;

    /// <summary>The slot of <c>SetProgressValue</c> in <c>ITaskbarList3</c>, after <c>IUnknown</c>, <c>ITaskbarList</c> and <c>ITaskbarList2</c>.</summary>
    private const int SetProgressValueSlot = 9;

    /// <summary>The slot of <c>SetProgressState</c>.</summary>
    private const int SetProgressStateSlot = 10;

    /// <summary>The slot of <c>ThumbBarAddButtons</c>.</summary>
    private const int ThumbBarAddButtonsSlot = 15;

    /// <summary>The slot of <c>ThumbBarUpdateButtons</c>.</summary>
    private const int ThumbBarUpdateButtonsSlot = 16;

    /// <summary>The slot of <c>SetOverlayIcon</c>.</summary>
    private const int SetOverlayIconSlot = 18;

    /// <summary>The slot of <c>SetThumbnailTooltip</c>.</summary>
    private const int SetThumbnailTooltipSlot = 19;

    /// <summary>The slot of <c>SetThumbnailClip</c>.</summary>
    private const int SetThumbnailClipSlot = 20;

    /// <summary>The message that the taskbar sends when the button of a window is created, which is also after the shell restarted.</summary>
    private static readonly uint ButtonCreatedMessage = UnsafeNativeMethods.RegisterWindowMessage("TaskbarButtonCreated");

    /// <summary>The native window.</summary>
    private readonly WindowHandle _window;

    /// <summary>The taskbar list.</summary>
    private readonly ComObject _list;

    /// <summary>The dispatcher of the window, on which clicks are raised.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>Keeps this session reachable from the subclass procedure.</summary>
    private GCHandle _handle;

    /// <summary>Whether the list is released.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="WindowsTaskbarSession"/> class.</summary>
    /// <param name="window">The native window.</param>
    /// <param name="list">The taskbar list, which the session owns.</param>
    /// <param name="dispatcher">The dispatcher of the window.</param>
    private WindowsTaskbarSession(WindowHandle window, ComObject list, Dispatcher dispatcher)
    {
        _window = window;
        _list = list;
        _dispatcher = dispatcher;
    }

    /// <inheritdoc/>
    public event EventHandler? ReapplyRequested;

    /// <inheritdoc/>
    public event EventHandler<int>? ThumbButtonClicked;

    /// <inheritdoc/>
    public void SetProgress(TaskbarItemProgressState state, double value)
    {
        _ = ((delegate* unmanaged[MemberFunction]<nint, nint, uint, int>)_list.Method(SetProgressStateSlot))(_list.Handle, _window.Handle, TaskbarMapping.ProgressFlag(state));

        // The value is set only for the states that show one, as WPF does.
        if (!TaskbarMapping.ShowsValue(state))
        {
            return;
        }

        _ = ((delegate* unmanaged[MemberFunction]<nint, nint, ulong, ulong, int>)_list.Method(SetProgressValueSlot))(
            _list.Handle,
            _window.Handle,
            TaskbarMapping.ProgressCompleted(value),
            TaskbarMapping.ProgressTotal);
    }

    /// <inheritdoc/>
    public void SetOverlay(ImageSource? overlay)
    {
        var icon = overlay is null ? 0 : ShellIcon.FromImage(overlay);
        try
        {
            _ = ((delegate* unmanaged[MemberFunction]<nint, nint, nint, nint, int>)_list.Method(SetOverlayIconSlot))(_list.Handle, _window.Handle, icon, 0);
        }
        finally
        {
            DestroyIcon(icon);
        }
    }

    /// <inheritdoc/>
    public void SetDescription(string description)
    {
        fixed (char* text = description)
        {
            _ = ((delegate* unmanaged[MemberFunction]<nint, nint, char*, int>)_list.Method(SetThumbnailTooltipSlot))(_list.Handle, _window.Handle, text);
        }
    }

    /// <inheritdoc/>
    public void SetThumbnailClip(Rect? clip)
    {
        // A minimized window has no thumbnail clip to change.
        if (UnsafeNativeMethods.IsIconic(_window.Handle) != 0)
        {
            return;
        }

        var dpi = UnsafeNativeMethods.GetDpiForWindow(_window.Handle);
        var scale = dpi == 0 ? 1D : dpi / DefaultDpi;
        var pixels = clip is { } part ? TaskbarMapping.ClipRectangle(part, scale) : default;
        _ = ((delegate* unmanaged[MemberFunction]<nint, nint, NativeRect*, int>)_list.Method(SetThumbnailClipSlot))(_list.Handle, _window.Handle, clip is null ? null : &pixels);
    }

    /// <inheritdoc/>
    public void SetThumbButtons(IReadOnlyList<ThumbButtonInfo> buttons)
    {
        var native = new ThumbButtonBuffer(TaskbarMapping.MaximumThumbButtons);
        List<nint> icons = [];
        try
        {
            TaskbarMapping.FillUpdate(
                buttons,
                image =>
                {
                    var icon = ShellIcon.FromImage(image);
                    icons.Add(icon);
                    return icon;
                },
                native);
            fixed (byte* first = native.Bytes)
            {
                _ = ((delegate* unmanaged[MemberFunction]<nint, nint, uint, byte*, int>)_list.Method(ThumbBarUpdateButtonsSlot))(_list.Handle, _window.Handle, (uint)native.Count, first);
            }
        }
        finally
        {
            foreach (var icon in icons)
            {
                DestroyIcon(icon);
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_handle.IsAllocated)
        {
            _ = UnsafeNativeMethods.RemoveWindowSubclass(_window.Handle, &SubclassProcedure, SubclassIdentifier);
            _handle.Free();
        }

        _list.Release();
    }

    /// <summary>Creates a session for a window that has a taskbar button.</summary>
    /// <param name="window">The native window.</param>
    /// <param name="dispatcher">The dispatcher of the window.</param>
    /// <returns>The session, or null when the shell offers no taskbar list.</returns>
    internal static WindowsTaskbarSession? TryCreate(nint window, Dispatcher dispatcher)
    {
        var list = ShellCom.CreateTaskbarList();
        if (list.IsNull)
        {
            return null;
        }

        var session = new WindowsTaskbarSession(new(window), list, dispatcher);
        session.Attach();
        return session;
    }

    /// <summary>Handles the messages of the window that concern the taskbar item.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <param name="identifier">The identifier of the subclass.</param>
    /// <param name="reference">The handle of the session.</param>
    /// <returns>The result of the message.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    internal static nint SubclassProcedure(nint window, uint message, nuint wordParameter, nint longParameter, nuint identifier, nuint reference)
    {
        if (reference != 0 && GCHandle.FromIntPtr((nint)reference).Target is WindowsTaskbarSession session)
        {
            session.Observe(message, wordParameter);
        }

        return UnsafeNativeMethods.DefSubclassProc(window, message, wordParameter, longParameter);
    }

    /// <summary>Destroys an icon the session created.</summary>
    /// <param name="icon">The icon, or 0.</param>
    private static void DestroyIcon(nint icon)
    {
        if (icon == 0)
        {
            return;
        }

        _ = UnsafeNativeMethods.DestroyIcon(icon);
    }

    /// <summary>Configures the message filter, registers the thumbnail buttons and listens to the window.</summary>
    private void Attach()
    {
        // Reapplying taskbar state is harmless, but WM_COMMAND can invoke application callbacks and must remain protected by UIPI.
        _ = UnsafeNativeMethods.ChangeWindowMessageFilterEx(_window.Handle, ButtonCreatedMessage, FilterAllow, 0);
        _ = UnsafeNativeMethods.ChangeWindowMessageFilterEx(_window.Handle, CommandMessage, FilterDisallow, 0);

        // The taskbar needs to know the most buttons that will be used before any is set; adding them again fails, which is not a problem.
        var registration = new ThumbButtonBuffer(TaskbarMapping.MaximumThumbButtons);
        TaskbarMapping.FillRegistration(registration);
        fixed (byte* first = registration.Bytes)
        {
            _ = ((delegate* unmanaged[MemberFunction]<nint, nint, uint, byte*, int>)_list.Method(ThumbBarAddButtonsSlot))(_list.Handle, _window.Handle, (uint)registration.Count, first);
        }

        _handle = GCHandle.Alloc(this);
        _ = UnsafeNativeMethods.SetWindowSubclass(_window.Handle, &SubclassProcedure, SubclassIdentifier, (nuint)GCHandle.ToIntPtr(_handle));
    }

    /// <summary>Raises the events for the messages that concern the taskbar item; they run on the thread of the window after the message is done.</summary>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter of the message.</param>
    private void Observe(uint message, nuint wordParameter)
    {
        if (message == ButtonCreatedMessage)
        {
            _ = _dispatcher.BeginInvoke(RaiseReapply);
            return;
        }

        if (message != CommandMessage || (int)((wordParameter >> NotificationShift) & WordMask) != TaskbarMapping.ButtonClicked)
        {
            return;
        }

        var index = (int)(wordParameter & WordMask);
        _ = _dispatcher.BeginInvoke(() => ThumbButtonClicked?.Invoke(this, index));
    }

    /// <summary>Asks the window to apply everything again, which a new taskbar button needs.</summary>
    private void RaiseReapply()
    {
        if (_disposed)
        {
            return;
        }

        ReapplyRequested?.Invoke(this, EventArgs.Empty);
    }
}
