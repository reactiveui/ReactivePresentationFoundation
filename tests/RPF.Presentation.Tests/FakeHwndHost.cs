// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace RPF.Presentation.Tests;

/// <summary>A host that builds a window with a fixed handle and records what the framework asks of it.</summary>
internal sealed class FakeHwndHost : HwndHost
{
    /// <summary>The handle of the window this host builds.</summary>
    internal const int ChildHandle = 42;

    /// <summary>Gets the parents the window was built for.</summary>
    internal List<nint> BuiltFor { get; } = [];

    /// <summary>Gets the handles that were destroyed.</summary>
    internal List<nint> Destroyed { get; } = [];

    /// <summary>Gets or sets the handle the next build returns.</summary>
    internal nint NextHandle { get; set; } = ChildHandle;

    /// <summary>Calls the protected window procedure.</summary>
    /// <param name="msg">The message.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The result.</returns>
    internal IntPtr CallWndProc(int msg, IntPtr longParameter)
    {
        var handled = false;
        return WndProc(ChildHandle, msg, 0, longParameter, ref handled);
    }

    /// <summary>Calls the protected window procedure and reports whether it handled the message.</summary>
    /// <param name="msg">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <param name="handled">Receives whether the message was handled.</param>
    /// <returns>The result.</returns>
    internal IntPtr CallWndProc(int msg, IntPtr wordParameter, IntPtr longParameter, out bool handled)
    {
        var wasHandled = false;
        var result = WndProc(ChildHandle, msg, wordParameter, longParameter, ref wasHandled);
        handled = wasHandled;
        return result;
    }

    /// <inheritdoc/>
    protected override HandleRef BuildWindowCore(HandleRef hwndParent)
    {
        BuiltFor.Add(hwndParent.Handle);
        return new(this, NextHandle);
    }

    /// <inheritdoc/>
    protected override void DestroyWindowCore(HandleRef hwnd) => Destroyed.Add(hwnd.Handle);
}
