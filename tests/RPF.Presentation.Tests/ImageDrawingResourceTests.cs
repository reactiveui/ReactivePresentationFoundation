// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>Verifies image resource graphs, copies and immutable bitmap frames.</summary>
public sealed class ImageDrawingResourceTests
{
    /// <summary>The drawing extent.</summary>
    private const double Extent = 12;

    /// <summary>The changed drawing extent.</summary>
    private const double SmallerExtent = 6;

    /// <summary>The bitmap pixel width.</summary>
    private const int PixelWidth = 3;

    /// <summary>The nondefault resolution.</summary>
    private const double DoubleDpi = 192;

    /// <summary>The resolution multiplier.</summary>
    private const double DpiScale = 2;

    /// <summary>Verifies live drawing dimensions and independent clones.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingImageTracksGeometryAndClonesGraph()
    {
        RectangleGeometry geometry = new(new Rect(0, 0, Extent, Extent));
        DrawingImage source = new(new GeometryDrawing(Brushes.Red, null, geometry));
        ImageDrawing drawing = new(source, new Rect(0, 0, Extent, SmallerExtent));
        var clone = source.Clone();
        await Assert.That(source.Width).IsEqualTo(Extent);
        await Assert.That(source.Metadata).IsNull();
        await Assert.That(drawing.Bounds).IsEqualTo(drawing.Rect);
        geometry.Rect = new(0, 0, SmallerExtent, SmallerExtent);
        await Assert.That(source.Width).IsEqualTo(SmallerExtent);
        await Assert.That(clone.Width).IsEqualTo(Extent);
        drawing.ImageSource = null;
        await Assert.That(drawing.Bounds.IsEmpty).IsTrue();
        source.Freeze();
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(clone.IsFrozen).IsFalse();
        DrawingImage empty = new();
        await Assert.That(empty.Width).IsEqualTo(0);
        await Assert.That(empty.Height).IsEqualTo(0);
    }

    /// <summary>Verifies encoded bitmap snapshots retain dimensions and independently copied bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapSnapshotCopiesDataAndResolution()
    {
        byte[] bytes = "abc"u8.ToArray();
        BitmapSource source = RPF.Presentation.BitmapSourceHost.CreateEncoded(bytes, PixelWidth, 1, DoubleDpi, DoubleDpi);
        var clone = source.Clone();
        Array.Clear(bytes);
        var copy = clone.GetEncodedBytes();
        Array.Clear(copy);
        await Assert.That(clone.GetEncodedBytes().SequenceEqual("abc"u8.ToArray())).IsTrue();
        await Assert.That(clone.Width).IsEqualTo(PixelWidth / DpiScale);
        await Assert.That(clone.DpiX).IsEqualTo(DoubleDpi);
        source.Freeze();
        await Assert.That(source.IsFrozen).IsTrue();
        await Assert.That(clone.IsFrozen).IsFalse();
    }

    /// <summary>Verifies immutable RGBA frames can cross producer and consumer threads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RgbaFramesRemainCrossThreadReadable()
    {
        const byte full = byte.MaxValue;
        var source = await Task.Run(static () => new RgbaBitmapSource(1, 1, [full, 0, 0, full]));
        await Assert.That(source.IsFrozen).IsTrue();
        await Assert.That(source.Width).IsEqualTo(1);
        byte[] pixels = new byte[source.ByteLength];
        source.CopyPixels(pixels);
        await Assert.That(pixels[0]).IsEqualTo(full);
        var clone = (RgbaBitmapSource)source.Clone();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(clone.Width).IsEqualTo(source.Width);
    }
}
