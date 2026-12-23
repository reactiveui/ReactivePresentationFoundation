// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Interop;
using RPF.Presentation;

namespace RPF.Platform.Windows;

/// <summary>Places the child windows an HwndHost hosts over a Win32 window and routes their messages through a window subclass.</summary>
/// <param name="api">The Win32 calls.</param>
internal sealed class WindowsChildWindows(IWindowsChildApi api)
{
    /// <summary>The identifier of the subclass that delivers the messages of a child window.</summary>
    internal const nuint SubclassIdentifier = 0x52504643;

    /// <summary>The style bit WS_CHILD.</summary>
    private const nint ChildStyle = 0x40000000;

    /// <summary>The parent HWND_MESSAGE, which keeps a window alive but out of sight.</summary>
    private const nint MessageParent = -3;

    /// <summary>The message WM_NCDESTROY, the last message a window gets.</summary>
    private const uint NcDestroyMessage = 0x0082;

    /// <summary>The children that are attached, by handle.</summary>
    private readonly Dictionary<nint, (GCHandle Handle, bool HasHostClip)> _children = [];

    /// <summary>The children that were detached and wait for a new parent.</summary>
    private readonly HashSet<nint> _parked = [];

    /// <summary>Gets the last exception a hook of a child window threw, which the procedure swallowed because it must not unwind into the system.</summary>
    internal Exception? LastFailure { get; private set; }

    /// <summary>The subclass procedure that delivers the messages of a child window to its hook.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <param name="identifier">The identifier of the subclass.</param>
    /// <param name="reference">The handle of the entry of the child.</param>
    /// <returns>The result of the message.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    internal static nint SubclassProcedure(nint window, uint message, nuint wordParameter, nint longParameter, nuint identifier, nuint reference)
    {
        if (reference == 0 || GCHandle.FromIntPtr((nint)reference).Target is not ChildEntry entry)
        {
            return 0;
        }

        try
        {
            return entry.Owner.Process(entry, window, message, wordParameter, longParameter);
        }
        catch (Exception error) when (entry.Owner.Record(error))
        {
            return entry.Owner.DefaultProcedure(window, message, wordParameter, longParameter);
        }
    }

    /// <summary>Checks a window built for a parent and makes it a child of it, or of its new parent after a detach.</summary>
    /// <param name="parent">The parent window.</param>
    /// <param name="child">The built child window.</param>
    /// <param name="hook">The hook that sees the messages of the child, or null.</param>
    /// <returns>The outcome of the check.</returns>
    internal NativeChildAttachResult Attach(nint parent, nint child, HwndSourceHook? hook)
    {
        if (!api.IsWindow(child))
        {
            return NativeChildAttachResult.NotAWindow;
        }

        if ((api.ReadStyle(child) & ChildStyle) == 0)
        {
            return NativeChildAttachResult.NotAChildWindow;
        }

        if (_parked.Remove(child))
        {
            api.SetParent(child, parent);
        }
        else if (api.GetParent(child) != parent)
        {
            return NativeChildAttachResult.WrongParent;
        }

        Forget(child);
        _children[child] = (Subclass(child, hook), false);
        api.Show(child, false);
        return NativeChildAttachResult.Attached;
    }

    /// <summary>Hides a child, removes its subclass and parks it under a message-only window.</summary>
    /// <param name="child">The child window.</param>
    internal void Detach(nint child)
    {
        if (!_children.Remove(child, out var entry))
        {
            return;
        }

        ReleaseSubclass(child, entry.Handle);
        if (!api.IsWindow(child))
        {
            return;
        }

        api.Show(child, false);
        if (entry.HasHostClip)
        {
            api.ClearRegion(child);
        }

        api.SetParent(child, MessageParent);
        _ = _parked.Add(child);
    }

    /// <summary>Tells whether a child is still alive.</summary>
    /// <param name="child">The child window.</param>
    /// <returns>Whether the window exists.</returns>
    internal bool IsChild(nint child) => api.IsWindow(child);

    /// <summary>Reads the size of a child.</summary>
    /// <param name="child">The child window.</param>
    /// <param name="width">Receives the width in pixels.</param>
    /// <param name="height">Receives the height in pixels.</param>
    /// <returns>Whether the size was read.</returns>
    internal bool TryGetSize(nint child, out int width, out int height) => api.TryGetSize(child, out width, out height);

    /// <summary>Moves and sizes a child.</summary>
    /// <param name="child">The child window.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal void SetBounds(nint child, int x, int y, int width, int height) => api.SetBounds(child, x, y, width, height);

    /// <summary>Limits the visible part of a child.</summary>
    /// <param name="child">The child window.</param>
    /// <param name="x">The left edge of the visible part, relative to the child.</param>
    /// <param name="y">The top edge of the visible part, relative to the child.</param>
    /// <param name="width">The width of the visible part.</param>
    /// <param name="height">The height of the visible part.</param>
    internal void SetClip(nint child, int x, int y, int width, int height)
    {
        if (api.SetRegion(child, x, y, width, height) && _children.TryGetValue(child, out var entry))
        {
            _children[child] = (entry.Handle, true);
        }
    }

    /// <summary>Shows all of a child.</summary>
    /// <param name="child">The child window.</param>
    internal void ClearClip(nint child)
    {
        api.ClearRegion(child);
        if (_children.TryGetValue(child, out var entry))
        {
            _children[child] = (entry.Handle, false);
        }
    }

    /// <summary>Shows or hides a child.</summary>
    /// <param name="child">The child window.</param>
    /// <param name="visible">Whether the child is shown.</param>
    internal void SetVisible(nint child, bool visible) => api.Show(child, visible);

    /// <summary>Enables or disables input for a child.</summary>
    /// <param name="child">The child window.</param>
    /// <param name="enabled">Whether the child takes input.</param>
    internal void SetEnabled(nint child, bool enabled) => api.Enable(child, enabled);

    /// <summary>Gives keyboard focus to a child.</summary>
    /// <param name="child">The child window.</param>
    /// <returns>Whether focus is inside the child afterwards.</returns>
    internal bool Focus(nint child)
    {
        api.SetFocus(child);
        return api.HasFocus(child);
    }

    /// <summary>Tells whether a child or a window inside it has keyboard focus.</summary>
    /// <param name="child">The child window.</param>
    /// <returns>Whether focus is inside the child.</returns>
    internal bool HasFocus(nint child) => api.HasFocus(child);

    /// <summary>Handles a message of a subclassed child: the hook first, then the window procedure it replaced.</summary>
    /// <param name="entry">The entry of the child.</param>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The result of the message.</returns>
    internal nint Process(ChildEntry entry, nint window, uint message, nuint wordParameter, nint longParameter)
    {
        var handled = false;
        var result = entry.Hook?.Invoke(window, (int)message, (nint)wordParameter, longParameter, ref handled) ?? 0;
        if (!handled)
        {
            result = api.DefaultProcedure(window, message, wordParameter, longParameter);
        }

        if (message == NcDestroyMessage)
        {
            Forget(window);
        }

        return result;
    }

    /// <summary>Passes a message to the window procedure a subclass replaced.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The result of the message.</returns>
    internal nint DefaultProcedure(nint window, uint message, nuint wordParameter, nint longParameter) =>
        api.DefaultProcedure(window, message, wordParameter, longParameter);

    /// <summary>Notes that a hook threw.</summary>
    /// <param name="error">The exception.</param>
    /// <returns>Always <see langword="true"/>, so a filter can use it.</returns>
    internal bool Record(Exception error)
    {
        LastFailure = error;
        return true;
    }

    /// <summary>Subclasses a child that belongs to this thread, so its messages reach the hook.</summary>
    /// <param name="child">The child window.</param>
    /// <param name="hook">The hook, or null.</param>
    /// <returns>The handle rooting the callback state, or a default handle without a subclass.</returns>
    private GCHandle Subclass(nint child, HwndSourceHook? hook)
    {
        if (hook is null || !api.IsOwnThread(child))
        {
            return default;
        }

        var handle = GCHandle.Alloc(new ChildEntry(this, hook));
        if (api.Subclass(child, (nuint)GCHandle.ToIntPtr(handle)))
        {
            return handle;
        }

        handle.Free();
        return default;
    }

    /// <summary>Removes the subclass of a child and forgets it.</summary>
    /// <param name="child">The child window.</param>
    private void Forget(nint child)
    {
        if (_children.Remove(child, out var entry))
        {
            ReleaseSubclass(child, entry.Handle);
        }
    }

    /// <summary>Removes an installed subclass before releasing the state used by its callback.</summary>
    /// <param name="child">The child window.</param>
    /// <param name="handle">The handle removed from the attachment table.</param>
    private void ReleaseSubclass(nint child, GCHandle handle)
    {
        if (handle.IsAllocated)
        {
            api.RemoveSubclass(child);
            handle.Free();
        }
    }

    /// <summary>The state of one attached child.</summary>
    /// <param name="owner">The manager that attached the child.</param>
    /// <param name="hook">The hook that sees the messages of the child, or null.</param>
    internal sealed class ChildEntry(WindowsChildWindows owner, HwndSourceHook? hook)
    {
        /// <summary>Gets the manager that attached the child.</summary>
        internal WindowsChildWindows Owner => owner;

        /// <summary>Gets the hook that sees the messages of the child, or null.</summary>
        internal HwndSourceHook? Hook => hook;
    }
}
