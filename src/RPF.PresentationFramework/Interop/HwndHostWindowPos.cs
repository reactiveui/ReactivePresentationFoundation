// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Interop;

/// <summary>Mirrors the Win32 <c>WINDOWPOS</c> structure that WM_WINDOWPOSCHANGING points to.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly struct HwndHostWindowPos : IEquatable<HwndHostWindowPos>
{
    /// <summary>The window.</summary>
    private readonly nint _window;

    /// <summary>The window this one is placed behind.</summary>
    private readonly nint _insertAfter;

    /// <summary>The left edge.</summary>
    private readonly int _x;

    /// <summary>The top edge.</summary>
    private readonly int _y;

    /// <summary>The width.</summary>
    private readonly int _width;

    /// <summary>The height.</summary>
    private readonly int _height;

    /// <summary>The positioning flags.</summary>
    private readonly uint _flags;

    /// <summary>Initializes a new instance of the <see cref="HwndHostWindowPos"/> struct.</summary>
    /// <param name="window">The window.</param>
    /// <param name="insertAfter">The window this one is placed behind.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="flags">The positioning flags.</param>
    internal HwndHostWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags)
    {
        _window = window;
        _insertAfter = insertAfter;
        _x = x;
        _y = y;
        _width = width;
        _height = height;
        _flags = flags;
    }

    /// <summary>Gets the window.</summary>
    internal nint Window => _window;

    /// <summary>Gets the window this one is placed behind.</summary>
    internal nint InsertAfter => _insertAfter;

    /// <summary>Gets the left edge.</summary>
    internal int X => _x;

    /// <summary>Gets the top edge.</summary>
    internal int Y => _y;

    /// <summary>Gets the width.</summary>
    internal int Width => _width;

    /// <summary>Gets the height.</summary>
    internal int Height => _height;

    /// <summary>Gets the positioning flags.</summary>
    internal uint Flags => _flags;

    /// <summary>Compares two structures field by field.</summary>
    /// <param name="left">The first structure.</param>
    /// <param name="right">The second structure.</param>
    /// <returns><see langword="true"/> if all fields are equal.</returns>
    public static bool operator ==(HwndHostWindowPos left, HwndHostWindowPos right) => left.Equals(right);

    /// <summary>Compares two structures field by field.</summary>
    /// <param name="left">The first structure.</param>
    /// <param name="right">The second structure.</param>
    /// <returns><see langword="true"/> if any field differs.</returns>
    public static bool operator !=(HwndHostWindowPos left, HwndHostWindowPos right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(HwndHostWindowPos other) =>
        _window == other._window && _insertAfter == other._insertAfter && _x == other._x && _y == other._y && _width == other._width && _height == other._height && _flags == other._flags;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is HwndHostWindowPos other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(_window, _insertAfter, _x, _y, _width, _height, _flags);
}
