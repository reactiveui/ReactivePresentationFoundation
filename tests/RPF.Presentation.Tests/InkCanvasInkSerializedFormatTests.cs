// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Checks that the ink canvas copies strokes in the Ink Serialized Format and the selection as XAML, and pastes both, between canvases.</summary>
[NotInParallel]
public sealed class InkCanvasInkSerializedFormatTests
{
    /// <summary>The left position of the stroke that the checks copy, in device independent units.</summary>
    private const double StrokeLeft = 40;

    /// <summary>The top position of the stroke that the checks copy, in device independent units.</summary>
    private const double StrokeTop = 30;

    /// <summary>The width of the stroke that the checks copy, in device independent units.</summary>
    private const double StrokeWidth = 60;

    /// <summary>The height of the stroke that the checks copy, in device independent units.</summary>
    private const double StrokeHeight = 20;

    /// <summary>The left position of the element that the checks copy.</summary>
    private const double ElementLeft = 120;

    /// <summary>The top position of the element that the checks copy.</summary>
    private const double ElementTop = 70;

    /// <summary>The width of the element that the checks copy.</summary>
    private const double ElementWidth = 50;

    /// <summary>The height of the element that the checks copy.</summary>
    private const double ElementHeight = 25;

    /// <summary>The point that the pasted content is moved to.</summary>
    private const double Target = 15;

    /// <summary>The number of strokes of the checks that copy several.</summary>
    private const int Strokes = 3;

    /// <summary>The name of the private format that older versions used.</summary>
    private const string PrivateFormat = "RPF.InkCanvas.Strokes";

    /// <summary>The identifier of the property data that a copied stroke keeps.</summary>
    private static readonly Guid DataId = new("22222222-2222-2222-2222-222222222222");

    /// <summary>Bytes that are not valid ink.</summary>
    private static readonly byte[] Garbage = "junk"u8.ToArray();

    /// <summary>A copy publishes the strokes in the Ink Serialized Format as a stream, and no private format.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyPublishesTheInkSerializedFormat()
    {
        var backend = InMemoryClipboardBackend.Install();
        var canvas = CreateCanvasWithStroke(out _);
        canvas.CopySelection();
        var data = backend.GetDataObject();
        await Assert.That(data.GetDataPresent(StrokeCollection.InkSerializedFormat)).IsTrue();
        await Assert.That(data.GetDataPresent(PrivateFormat)).IsFalse();
        var stream = (MemoryStream)data.GetData(StrokeCollection.InkSerializedFormat)!;
        await using var copy = new MemoryStream(stream.ToArray());
        var strokes = new StrokeCollection(copy);
        await Assert.That(strokes.Count).IsEqualTo(1);
        var bounds = strokes.GetBounds();
        await Assert.That(bounds.Left).IsGreaterThanOrEqualTo(-StrokeHeight);
        await Assert.That(bounds.Left).IsLessThan(StrokeLeft);
    }

    /// <summary>Strokes with attributes and property data pass through the Ink Serialized Format from one canvas to another.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrokesPassBetweenCanvases()
    {
        _ = InMemoryClipboardBackend.Install();
        var source = CreateCanvasWithStroke(out var stroke);
        stroke.DrawingAttributes.Color = Colors.Orange;
        stroke.DrawingAttributes.IsHighlighter = true;
        stroke.AddPropertyData(DataId, "kept");
        source.CopySelection();
        var target = new InkCanvas();
        await Assert.That(target.CanPaste()).IsTrue();
        target.Paste(new(Target, Target));
        await Assert.That(target.Strokes.Count).IsEqualTo(1);
        var pasted = target.Strokes[0];
        await Assert.That(pasted.DrawingAttributes.Color).IsEqualTo(Colors.Orange);
        await Assert.That(pasted.DrawingAttributes.IsHighlighter).IsTrue();
        await Assert.That(pasted.GetPropertyData(DataId)).IsEqualTo("kept");
        await Assert.That(pasted.StylusPoints.Count).IsEqualTo(stroke.StylusPoints.Count);
        var bounds = pasted.GetBounds();
        var original = stroke.GetBounds();
        await Assert.That(bounds.Left).IsEqualTo(Target).Within(1);
        await Assert.That(bounds.Width).IsEqualTo(original.Width).Within(1);
    }

    /// <summary>Strokes can be pasted again and again from the same clipboard content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClipboardContentCanBePastedRepeatedly()
    {
        _ = InMemoryClipboardBackend.Install();
        var source = CreateCanvasWithStroke(out _);
        source.CopySelection();
        var target = new InkCanvas();
        for (var index = 0; index < Strokes; index++)
        {
            target.Paste();
        }

        await Assert.That(target.Strokes.Count).IsEqualTo(Strokes);
    }

    /// <summary>The strokes of a copy keep their order, and are copied in the order that they have on the canvas.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyKeepsTheOrderOfTheStrokes()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = new InkCanvas();
        List<Stroke> strokes = [];
        for (var index = 0; index < Strokes; index++)
        {
            var stroke = CreateStroke(StrokeLeft + (index * StrokeWidth), StrokeTop);
            stroke.AddPropertyData(DataId, index);
            strokes.Add(stroke);
            canvas.Strokes.Add(stroke);
        }

        canvas.Select([strokes[2], strokes[0], strokes[1]]);
        canvas.CopySelection();
        var target = new InkCanvas();
        target.Paste();
        for (var index = 0; index < Strokes; index++)
        {
            await Assert.That(target.Strokes[index].GetPropertyData(DataId)).IsEqualTo(index);
        }
    }

    /// <summary>The pasted data can also be a byte array, and data that is not valid ink is ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PasteReadsBytesAndIgnoresInvalidData()
    {
        var backend = InMemoryClipboardBackend.Install();
        var source = CreateCanvasWithStroke(out var stroke);
        await using var stream = new MemoryStream();
        new StrokeCollection { stroke }.Save(stream);
        DataObject bytes = new();
        bytes.SetData(StrokeCollection.InkSerializedFormat, stream.ToArray());
        backend.SetDataObject(bytes, false);
        var target = new InkCanvas();
        target.Paste();
        await Assert.That(target.Strokes.Count).IsEqualTo(1);
        DataObject invalid = new();
        invalid.SetData(StrokeCollection.InkSerializedFormat, new MemoryStream(Garbage));
        backend.SetDataObject(invalid, false);
        var other = new InkCanvas();
        other.Paste();
        await Assert.That(other.Strokes.Count).IsEqualTo(0);
        await Assert.That(source.Strokes.Count).IsEqualTo(1);
    }

    /// <summary>A copy of strokes and elements also publishes the elements as XAML, which pastes them with their sizes and no strokes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyPublishesElementsAsXaml()
    {
        var backend = InMemoryClipboardBackend.Install();
        var canvas = CreateCanvasWithStroke(out var stroke);
        var element = new Rectangle { Width = ElementWidth, Height = ElementHeight, Fill = Brushes.Red };
        InkCanvas.SetLeft(element, ElementLeft);
        InkCanvas.SetTop(element, ElementTop);
        _ = canvas.Children.Add(element);
        canvas.Select([stroke], [element]);
        canvas.CopySelection();
        await Assert.That(backend.GetDataObject().GetDataPresent(DataFormats.Xaml)).IsTrue();
        var target = new InkCanvas { PreferredPasteFormats = [InkCanvasClipboardFormat.Xaml] };
        await Assert.That(target.CanPaste()).IsTrue();
        target.Paste();
        await Assert.That(target.Strokes.Count).IsEqualTo(0);
        await Assert.That(target.Children.Count).IsEqualTo(1);
        var pasted = (Rectangle)target.Children[0];
        await Assert.That(pasted.Width).IsEqualTo(ElementWidth);
        await Assert.That(pasted.Height).IsEqualTo(ElementHeight);
        await Assert.That(((SolidColorBrush?)pasted.Fill)?.Color).IsEqualTo(Colors.Red);
    }

    /// <summary>A cut that copied the elements as XAML removes them from the canvas, together with the strokes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CutRemovesTheElementsThatWereCopied()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = CreateCanvasWithStroke(out var stroke);
        var element = new Border { Width = ElementWidth, Height = ElementHeight };
        _ = canvas.Children.Add(element);
        canvas.Select([stroke], [element]);
        canvas.CutSelection();
        await Assert.That(canvas.Strokes.Count).IsEqualTo(0);
        await Assert.That(canvas.Children.Count).IsEqualTo(0);
        await Assert.That(canvas.CanPaste()).IsTrue();
    }

    /// <summary>Creates a stroke of two points.</summary>
    /// <param name="left">The left position.</param>
    /// <param name="top">The top position.</param>
    /// <returns>The stroke.</returns>
    private static Stroke CreateStroke(double left, double top) =>
        new(new StylusPointCollection([new Point(left, top), new Point(left + StrokeWidth, top + StrokeHeight)]));

    /// <summary>Creates a canvas whose only stroke is selected.</summary>
    /// <param name="stroke">Receives the stroke.</param>
    /// <returns>The canvas.</returns>
    private static InkCanvas CreateCanvasWithStroke(out Stroke stroke)
    {
        var canvas = new InkCanvas();
        stroke = CreateStroke(StrokeLeft, StrokeTop);
        canvas.Strokes.Add(stroke);
        canvas.Select([stroke]);
        return canvas;
    }
}
