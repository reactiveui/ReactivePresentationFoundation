// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Stores an immutable bitmap snapshot where WPF code would use a decoded or cached bitmap.</summary>
internal sealed class SnapshotBitmapSource : BitmapSource
{
    /// <summary>Initializes a new instance of the <see cref="SnapshotBitmapSource"/> class without pixel data.</summary>
    internal SnapshotBitmapSource()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SnapshotBitmapSource"/> class from encoded data.</summary>
    /// <param name="encodedBytes">Encoded image data.</param>
    /// <param name="pixelWidth">Pixel width.</param>
    /// <param name="pixelHeight">Pixel height.</param>
    /// <param name="dpiX">Horizontal resolution; zero represents an unspecified or zero density.</param>
    /// <param name="dpiY">Vertical resolution; zero represents an unspecified or zero density.</param>
    internal SnapshotBitmapSource(ReadOnlySpan<byte> encodedBytes, int pixelWidth, int pixelHeight, double dpiX, double dpiY)
        : base(encodedBytes, pixelWidth, pixelHeight, dpiX, dpiY)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new SnapshotBitmapSource();
}
