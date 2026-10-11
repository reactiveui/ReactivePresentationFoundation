// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the cursor files that an ink canvas makes for the pen and the erasers: the header, the hotspot and the pixels.</summary>
[NotInParallel]
public sealed class InkCanvasCursorFileTests
{
    /// <summary>The alpha of a pixel that is drawn.</summary>
    private const byte Opaque = 255;

    /// <summary>The alpha of a pixel that is drawn at half opacity.</summary>
    private const byte HalfAlpha = 128;

    /// <summary>The extent of the image of a small cursor.</summary>
    private const int Extent = 8;

    /// <summary>The offset of the header of the bitmap in a cursor file.</summary>
    private const int BitmapOffset = 22;

    /// <summary>The offset of the pixels in a cursor file.</summary>
    private const int PixelOffset = BitmapOffset + 40;

    /// <summary>The number of bytes of a pixel.</summary>
    private const int PixelSize = 4;

    /// <summary>The offset of the alpha in the bytes of a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The offset of the red in the bytes of a pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the type in a cursor file.</summary>
    private const int TypeOffset = 2;

    /// <summary>The offset of the number of images in a cursor file.</summary>
    private const int CountOffset = 4;

    /// <summary>The offset of the width of the image in a cursor file.</summary>
    private const int WidthOffset = 6;

    /// <summary>The offset of the height of the image in a cursor file.</summary>
    private const int HeightOffset = 7;

    /// <summary>The offset of the horizontal hotspot in a cursor file.</summary>
    private const int HotspotXOffset = 10;

    /// <summary>The offset of the vertical hotspot in a cursor file.</summary>
    private const int HotspotYOffset = 12;

    /// <summary>The offset of the size of the data in a cursor file.</summary>
    private const int SizeOffset = 14;

    /// <summary>The type of a cursor file.</summary>
    private const int CursorType = 2;

    /// <summary>The size of the mask of an image of eight pixels: a row of four bytes for each row.</summary>
    private const int MaskSize = 4 * Extent;

    /// <summary>The width of the tip of the pen test.</summary>
    private const double TipWidth = 6;

    /// <summary>The extent of the stroke eraser image across.</summary>
    private const int EraserWidth = 32;

    /// <summary>The extent of the stroke eraser image down.</summary>
    private const int EraserHeight = 24;

    /// <summary>The column of a pixel inside the top face of the stroke eraser.</summary>
    private const int FaceColumn = 12;

    /// <summary>The row of a pixel inside the top face of the stroke eraser.</summary>
    private const int FaceRow = 10;

    /// <summary>The column of a pixel in the middle of the tip.</summary>
    private const int Centre = 4;

    /// <summary>The coordinate of the hotspot of the stroke eraser.</summary>
    private const int EraserHotspot = 5;

    /// <summary>The pen cursor is a valid cursor file of one image of eight pixels with the hotspot in the middle, with the tip filled and the corners clear.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThePenCursorIsAFilledTip()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.DefaultDrawingAttributes.Width = TipWidth;
            host.Canvas.DefaultDrawingAttributes.Height = TipWidth;
            host.Canvas.DefaultDrawingAttributes.Color = Colors.Red;
            host.Canvas.DefaultDrawingAttributes.StylusTip = StylusTip.Rectangle;
            var data = ReadCursorData(Query(host.Canvas));
            return (
                Type: (int)data[TypeOffset],
                Count: (int)data[CountOffset],
                Width: (int)data[WidthOffset],
                Height: (int)data[HeightOffset],
                Hotspot: (BitConverter.ToUInt16(data, HotspotXOffset), BitConverter.ToUInt16(data, HotspotYOffset)),
                Size: BitConverter.ToInt32(data, SizeOffset),
                data.Length,
                Centre: Pixel(data, Centre, Centre, Extent, Extent),
                Corner: Pixel(data, 0, 0, Extent, Extent),
                Red: data[PixelOffset + ((Extent - 1 - Centre) * Extent * PixelSize) + (Centre * PixelSize) + RedOffset]);
        });
        await Assert.That(result.Type).IsEqualTo(CursorType);
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Width).IsEqualTo(Extent);
        await Assert.That(result.Height).IsEqualTo(Extent);
        await Assert.That(result.Hotspot.Item1).IsEqualTo((ushort)Centre);
        await Assert.That(result.Hotspot.Item2).IsEqualTo((ushort)Centre);
        await Assert.That(result.Length).IsEqualTo(PixelOffset + (Extent * Extent * PixelSize) + MaskSize);
        await Assert.That(result.Size).IsEqualTo(result.Length - BitmapOffset);
        await Assert.That(result.Centre).IsEqualTo(Opaque);
        await Assert.That(result.Corner).IsEqualTo((byte)0);
        await Assert.That(result.Red).IsEqualTo(Opaque);
    }

    /// <summary>The point eraser cursor shows only the edge of the eraser, so the middle is clear.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThePointEraserCursorIsHollow()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.EraseByPoint;
            host.Canvas.EraserShape = new RectangleStylusShape(TipWidth, TipWidth);
            var data = ReadCursorData(Query(host.Canvas));
            return (Edge: Pixel(data, 1, Centre, Extent, Extent), Middle: Pixel(data, Centre, Centre, Extent, Extent), Outside: Pixel(data, 0, 0, Extent, Extent));
        });
        await Assert.That(result.Edge).IsEqualTo(Opaque);
        await Assert.That(result.Middle).IsEqualTo((byte)0);
        await Assert.That(result.Outside).IsEqualTo((byte)0);
    }

    /// <summary>The stroke eraser cursor draws the eraser below and right of its hotspot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheStrokeEraserCursorDrawsTheEraser()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.EraseByStroke;
            var data = ReadCursorData(Query(host.Canvas));
            return (
                Hotspot: (BitConverter.ToUInt16(data, HotspotXOffset), BitConverter.ToUInt16(data, HotspotYOffset)),
                Face: Pixel(data, FaceColumn, FaceRow, EraserWidth, EraserHeight),
                Corner: Pixel(data, EraserWidth - 1, EraserHeight - 1, EraserWidth, EraserHeight));
        });
        await Assert.That(result.Hotspot.Item1).IsEqualTo((ushort)EraserHotspot);
        await Assert.That(result.Hotspot.Item2).IsEqualTo((ushort)EraserHotspot);
        await Assert.That(result.Face).IsEqualTo(Opaque);
        await Assert.That(result.Corner).IsEqualTo((byte)0);
    }

    /// <summary>The cursor of a highlighter is drawn at half opacity whatever the alpha of its colour, as the highlighter is drawn on the page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheHighlighterCursorIsHalfTransparent()
    {
        var centre = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.DefaultDrawingAttributes.Width = TipWidth;
            host.Canvas.DefaultDrawingAttributes.Height = TipWidth;
            host.Canvas.DefaultDrawingAttributes.StylusTip = StylusTip.Rectangle;
            host.Canvas.DefaultDrawingAttributes.IsHighlighter = true;
            var data = ReadCursorData(Query(host.Canvas));
            return Pixel(data, Centre, Centre, Extent, Extent);
        });
        await Assert.That(centre).IsEqualTo(HalfAlpha);
    }

    /// <summary>Asks a canvas for its cursor.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <returns>The cursor.</returns>
    private static Cursor Query(InkCanvas canvas)
    {
        var args = new QueryCursorEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.QueryCursorEvent, Source = canvas };
        canvas.RaiseEvent(args);
        return args.Cursor;
    }

    /// <summary>Reads the data of a cursor file from a cursor, which only the framework can see.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The data.</returns>
    private static byte[] ReadCursorData(Cursor cursor) =>
        (byte[])typeof(Cursor).GetMethod("GetData", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(cursor, null)!;

    /// <summary>Reads the alpha of a pixel of the image of a cursor file, whose rows run from the bottom up.</summary>
    /// <param name="data">The data of the cursor file.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row from the top.</param>
    /// <param name="width">The width of the image.</param>
    /// <param name="height">The height of the image.</param>
    /// <returns>The alpha.</returns>
    private static byte Pixel(byte[] data, int x, int y, int width, int height) =>
        data[PixelOffset + ((((height - 1 - y) * width) + x) * PixelSize) + AlphaOffset];
}
