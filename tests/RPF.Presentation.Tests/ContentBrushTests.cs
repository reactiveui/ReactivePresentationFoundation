// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks image and retained drawing brush content contracts.</summary>
public sealed class ContentBrushTests
{
    /// <summary>Checks null defaults and the canonical protected content bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullAndEmptyContentHaveEmptyBounds()
    {
        var image = new ImageBrush();
        var drawing = new DrawingBrush();
        await Assert.That(image.ImageSource).IsNull();
        await Assert.That(drawing.Drawing).IsNull();
        await Assert.That(ReadContentBounds(image)).IsEqualTo(Rect.Empty);
        await Assert.That(ReadContentBounds(drawing)).IsEqualTo(Rect.Empty);
        await Assert.That(ReadContentBounds(new ImageBrush(null))).IsEqualTo(Rect.Empty);
        await Assert.That(ReadContentBounds(new DrawingBrush(null))).IsEqualTo(Rect.Empty);
        await Assert.That(ReadContentBounds(new ImageBrush(new DrawingImage()))).IsEqualTo(Rect.Empty);
        await Assert.That(ReadContentBounds(new DrawingBrush(new DrawingGroup()))).IsEqualTo(Rect.Empty);
    }

    /// <summary>Checks that retained bounds preserve origins and follow child edits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainedContentPreservesLiveDrawingBounds()
    {
        const double initialX = -7;
        const double initialY = 11;
        const double initialWidth = 23;
        const double initialHeight = 31;
        const double updatedX = 13;
        const double updatedY = -17;
        const double updatedWidth = 37;
        const double updatedHeight = 41;
        var geometry = new RectangleGeometry(new Rect(initialX, initialY, initialWidth, initialHeight));
        var content = new GeometryDrawing(new SolidColorBrush(Colors.Red), null, geometry);
        var drawing = new DrawingBrush(content);
        var image = new ImageBrush(new DrawingImage(content));
        await Assert.That(ReadContentBounds(drawing)).IsEqualTo(geometry.Bounds);
        await Assert.That(ReadContentBounds(image)).IsEqualTo(geometry.Bounds);
        geometry.Rect = new(updatedX, updatedY, updatedWidth, updatedHeight);
        await Assert.That(ReadContentBounds(drawing)).IsEqualTo(geometry.Bounds);
        await Assert.That(ReadContentBounds(image)).IsEqualTo(geometry.Bounds);
        drawing.Drawing = null;
        image.ImageSource = null;
        await Assert.That(ReadContentBounds(drawing)).IsEqualTo(Rect.Empty);
        await Assert.That(ReadContentBounds(image)).IsEqualTo(Rect.Empty);
    }

    /// <summary>Checks WPF's drawing-only managed bounds hook for bitmap image content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapBoundsHookIsEmptyWhileSourceDimensionsUseDips()
    {
        const int pixelWidth = 48;
        const int pixelHeight = 24;
        const double dpi = 192;
        const double expectedWidth = 24;
        const double expectedHeight = 12;
        var bitmap = RPF.Presentation.BitmapSourceHost.CreateEncoded([], pixelWidth, pixelHeight, dpi, dpi);
        var brush = new ImageBrush(bitmap);
        await Assert.That(bitmap.Width).IsEqualTo(expectedWidth);
        await Assert.That(bitmap.Height).IsEqualTo(expectedHeight);
        await Assert.That(ReferenceEquals(brush.ImageSource, bitmap)).IsTrue();
        await Assert.That(ReadContentBounds(brush)).IsEqualTo(Rect.Empty);
    }

    /// <summary>Checks deep mutable typed copies of frozen brush content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenBrushesCloneIndependentContent()
    {
        const double contentX = 3;
        const double contentY = 5;
        const double contentWidth = 7;
        const double contentHeight = 11;
        var content = new GeometryDrawing(new SolidColorBrush(Colors.Blue), null, new RectangleGeometry(new Rect(contentX, contentY, contentWidth, contentHeight)));
        var drawing = new DrawingBrush(content);
        var image = new ImageBrush(new DrawingImage(content));
        drawing.Freeze();
        image.Freeze();
        await Assert.That(content.IsFrozen).IsTrue();
        await Assert.That(image.ImageSource!.IsFrozen).IsTrue();
        var drawingClone = drawing.Clone();
        var drawingCurrent = drawing.CloneCurrentValue();
        var imageClone = image.Clone();
        var imageCurrent = image.CloneCurrentValue();
        await Assert.That(drawingClone.IsFrozen).IsFalse();
        await Assert.That(drawingCurrent.IsFrozen).IsFalse();
        await Assert.That(imageClone.IsFrozen).IsFalse();
        await Assert.That(imageCurrent.IsFrozen).IsFalse();
        await Assert.That(ReferenceEquals(drawingClone.Drawing, content)).IsFalse();
        await Assert.That(ReferenceEquals(drawingCurrent.Drawing, content)).IsFalse();
        await Assert.That(ReferenceEquals(imageClone.ImageSource, image.ImageSource)).IsFalse();
        await Assert.That(ReferenceEquals(imageCurrent.ImageSource, image.ImageSource)).IsFalse();
        ((RectangleGeometry)((GeometryDrawing)drawingClone.Drawing!).Geometry!).Rect = new(0, 0, 1, 1);
        ((DrawingImage)imageClone.ImageSource!).Drawing = null;
        await Assert.That(ReadContentBounds(drawing)).IsEqualTo(content.Bounds);
        await Assert.That(ReadContentBounds(image)).IsEqualTo(content.Bounds);
        await Assert.That(ReadContentBounds(imageClone)).IsEqualTo(Rect.Empty);
        await Assert.That(ReadContentBounds(drawingCurrent)).IsEqualTo(content.Bounds);
        await Assert.That(ReadContentBounds(imageCurrent)).IsEqualTo(content.Bounds);
    }

    /// <summary>Invokes the protected hook on sealed canonical brush types.</summary>
    /// <param name="brush">The brush to inspect.</param>
    /// <returns>The reported content bounds.</returns>
    private static Rect ReadContentBounds(TileBrush brush)
    {
        var method = brush.GetType().GetMethod("GetContentBounds", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
        object?[] arguments = [null];
        _ = method.Invoke(brush, arguments);
        return (Rect)arguments[0]!;
    }
}
