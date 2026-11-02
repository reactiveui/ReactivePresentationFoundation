// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace System.Windows.Interop;

/// <summary>Holds a bitmap that is read from native memory. This platform cannot read native memory, so the public API never creates an interop bitmap.</summary>
public sealed class InteropBitmap : BitmapSource
{
    /// <summary>Initializes a new instance of the <see cref="InteropBitmap"/> class.</summary>
    internal InteropBitmap()
    {
    }

    /// <summary>Marks the whole bitmap as changed, so it is read again.</summary>
    public void Invalidate() => Invalidate(null);

    /// <summary>Marks part of the bitmap as changed, so it is read again. There is no native memory to read again on this platform, so nothing changes.</summary>
    /// <param name="dirtyRect">The changed part of the bitmap, or null for the whole bitmap.</param>
    public void Invalidate(Int32Rect? dirtyRect) => _ = dirtyRect;

    /// <summary>Creates a new interop bitmap for the freezable infrastructure.</summary>
    /// <returns>A new interop bitmap.</returns>
    protected override Freezable CreateInstanceCore() => new InteropBitmap();
}
