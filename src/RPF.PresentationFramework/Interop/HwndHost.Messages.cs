// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Interop/HwndHost.cs.
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace System.Windows.Interop;

/// <summary>Passes the messages of the hosted window to <see cref="HwndHost.WndProc"/> and to the <see cref="HwndHost.MessageHook"/> handlers.</summary>
public abstract partial class HwndHost
{
    /// <summary>The message sent when an automation client asks the window for its provider (WM_GETOBJECT).</summary>
    private const int WindowMessageGetObject = 0x003D;

    /// <summary>The message sent when the non-client area of the window is destroyed (WM_NCDESTROY).</summary>
    private const int WindowMessageNcDestroy = 0x0082;

    /// <summary>The message sent before the size or position of the window changes (WM_WINDOWPOSCHANGING).</summary>
    private const int WindowMessageWindowPosChanging = 0x0046;

    /// <summary>The flag that keeps the size of the window (SWP_NOSIZE).</summary>
    private const uint SwpNoSize = 0x0001;

    /// <summary>The flag that keeps the position of the window (SWP_NOMOVE).</summary>
    private const uint SwpNoMove = 0x0002;

    /// <summary>The flag that stops the system from copying the old pixels of the window (SWP_NOCOPYBITS).</summary>
    private const uint SwpNoCopyBits = 0x0100;

    /// <summary>The hook handed to the presentation host, which routes the messages to the element.</summary>
    private HwndSourceHook? _subclassHook;

    /// <summary>Gets the hook that routes the messages of the hosted window to this element.</summary>
    private HwndSourceHook SubclassWndProc => _subclassHook ??= RouteMessage;

    /// <summary>Applies the default handling of the base class to a message of the hosted window.</summary>
    /// <param name="msg">The message.</param>
    /// <param name="wordParameter">The first parameter of the message.</param>
    /// <param name="longParameter">The second parameter of the message.</param>
    /// <param name="handled">Set to <see langword="true"/> when the message was handled.</param>
    /// <returns>The result of the message.</returns>
    internal IntPtr HandleMessage(int msg, nint wordParameter, nint longParameter, ref bool handled)
    {
        if (msg == WindowMessageGetObject)
        {
            handled = true;
            return AnswerGetObject(wordParameter, longParameter);
        }

        if (msg == WindowMessageNcDestroy)
        {
            _hwnd = 0;
        }
        else if (msg == WindowMessageWindowPosChanging)
        {
            ForceAssignedPosition(longParameter);
        }

        return IntPtr.Zero;
    }

    /// <summary>Creates the automation peer of the host.</summary>
    /// <returns>The peer.</returns>
    protected override AutomationPeer? OnCreateAutomationPeer() => new HwndHostAutomationPeer(this);

    /// <summary>Calls <see cref="WndProc"/> and then the hooks in the order they were added until one handles the message.</summary>
    /// <param name="hwnd">The handle of the window.</param>
    /// <param name="msg">The message.</param>
    /// <param name="wordParameter">The first parameter of the message.</param>
    /// <param name="longParameter">The second parameter of the message.</param>
    /// <param name="handled">Set to <see langword="true"/> when the message was handled.</param>
    /// <returns>The result of the message.</returns>
    private IntPtr RouteMessage(IntPtr hwnd, int msg, IntPtr wordParameter, IntPtr longParameter, ref bool handled)
    {
        var result = WndProc(hwnd, msg, wordParameter, longParameter, ref handled);
        if (handled || _hooks is not { } hooks)
        {
            return result;
        }

        for (int i = 0, count = hooks.Count; i < count && i < hooks.Count; i++)
        {
            result = hooks[i](hwnd, msg, wordParameter, longParameter, ref handled);
            if (handled)
            {
                break;
            }
        }

        return result;
    }

    /// <summary>Answers the request of an automation client for the hosted window with the provider that puts it under the peer of this host, as <c>HwndHost.OnWmGetObject</c> does.</summary>
    /// <param name="wordParameter">The first parameter of the message.</param>
    /// <param name="longParameter">The second parameter of the message.</param>
    /// <returns>The result of the message, or zero when the host has no window or no peer.</returns>
    private nint AnswerGetObject(nint wordParameter, nint longParameter) =>
        UIElementAutomationPeer.CreatePeerForElement(this)?.GetInteropChild() is { } provider
            ? AutomationInteropProvider.ReturnRawElementProvider(Handle, wordParameter, longParameter, provider)
            : 0;

    /// <summary>Makes a move or resize of the hosted window the one layout assigned: only layout may change the rectangle of the window.</summary>
    /// <param name="longParameter">The pointer to the <see cref="HwndHostWindowPos"/> of the message.</param>
    private unsafe void ForceAssignedPosition(nint longParameter)
    {
        if (longParameter == 0 || PresentationSource.FromVisual(this)?.RootVisual is not Visual root || !TryGetAssignedBounds(root, out var bounds, out _))
        {
            return;
        }

        var position = (HwndHostWindowPos*)longParameter;
        var flags = (position->Flags & ~(SwpNoSize | SwpNoMove)) | SwpNoCopyBits;
        *position = new(position->Window, position->InsertAfter, (int)bounds.X, (int)bounds.Y, (int)bounds.Width, (int)bounds.Height, flags);
    }
}
