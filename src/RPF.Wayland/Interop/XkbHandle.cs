// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Win32.SafeHandles;

namespace RPF.Wayland.Interop;

/// <summary>Owns one libxkbcommon reference and releases it with the matching unref call.</summary>
internal sealed class XkbHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>The kind of object the handle references.</summary>
    private readonly XkbKind _kind;

    /// <summary>Initializes a new instance of the <see cref="XkbHandle"/> class.</summary>
    /// <param name="pointer">The native pointer.</param>
    /// <param name="kind">The kind of object.</param>
    internal XkbHandle(nint pointer, XkbKind kind)
        : base(true)
    {
        _kind = kind;
        SetHandle(pointer);
    }

    /// <inheritdoc />
    protected override bool ReleaseHandle() => _kind switch
    {
        XkbKind.Context => ReleaseContext(handle),
        XkbKind.Keymap => ReleaseKeymap(handle),
        _ => ReleaseState(handle),
    };

    /// <summary>Releases a context reference.</summary>
    /// <param name="pointer">The context.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private static bool ReleaseContext(nint pointer)
    {
        UnsafeNativeMethods.ContextUnref(pointer);
        return true;
    }

    /// <summary>Releases a keymap reference.</summary>
    /// <param name="pointer">The keymap.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private static bool ReleaseKeymap(nint pointer)
    {
        UnsafeNativeMethods.KeymapUnref(pointer);
        return true;
    }

    /// <summary>Releases a state reference.</summary>
    /// <param name="pointer">The state.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private static bool ReleaseState(nint pointer)
    {
        UnsafeNativeMethods.StateUnref(pointer);
        return true;
    }
}
