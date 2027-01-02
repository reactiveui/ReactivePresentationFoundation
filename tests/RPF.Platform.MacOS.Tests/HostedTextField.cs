// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Interop;
using AppKit;
using CoreGraphics;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Hosts a Cocoa text field in WPF content.</summary>
/// <param name="width">The width the text field is created with.</param>
/// <param name="height">The height the text field is created with.</param>
internal sealed class HostedTextField(double width, double height) : HwndHost
{
    /// <summary>Gets the hosted text field, or null before the window exists.</summary>
    internal NSTextField? Field { get; private set; }

    /// <summary>Gets the handle WPF passed as the parent.</summary>
    internal nint ParentHandle { get; private set; }

    /// <summary>Gets a value indicating whether the hosted view was destroyed.</summary>
    internal bool IsDestroyed { get; private set; }

    /// <inheritdoc />
    protected override HandleRef BuildWindowCore(HandleRef hwndParent)
    {
        ParentHandle = hwndParent.Handle;
        Field = new(new CGRect(0, 0, width, height));
        return new(this, Field.Handle);
    }

    /// <inheritdoc />
    protected override void DestroyWindowCore(HandleRef hwnd)
    {
        IsDestroyed = true;
        Field?.Dispose();
    }
}
