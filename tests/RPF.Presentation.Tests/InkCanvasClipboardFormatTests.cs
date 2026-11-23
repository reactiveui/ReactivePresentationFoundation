// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that an ink canvas copies, cuts and pastes ink, XAML and text in the order of its preferred formats, with the positions WPF writes.</summary>
[NotInParallel]
public sealed class InkCanvasClipboardFormatTests
{
    /// <summary>The number of strokes or children after a second one was pasted.</summary>
    private const int Two = 2;

    /// <summary>The left edge of the selected element.</summary>
    private const double ElementLeft = 60;

    /// <summary>The top edge of the selected element.</summary>
    private const double ElementTop = 90;

    /// <summary>The width and height of the selected element.</summary>
    private const double ElementExtent = 40;

    /// <summary>The left end of the selected stroke.</summary>
    private const double StrokeLeft = 20;

    /// <summary>The right end of the selected stroke.</summary>
    private const double StrokeRight = 50;

    /// <summary>The height of the selected stroke.</summary>
    private const double StrokeTop = 30;

    /// <summary>The place the content is pasted at.</summary>
    private const double PasteX = 100;

    /// <summary>The place the content is pasted at.</summary>
    private const double PasteY = 120;

    /// <summary>The size of the available layout space.</summary>
    private const double Extent = 400;

    /// <summary>The text the clipboard holds in the text tests.</summary>
    private const string Words = "pasted words";

    /// <summary>The XAML that a copy writes holds the selected elements, moved so that the selection starts at the origin, and a paste puts them where it is asked to.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementsAreWrittenRelativeToTheSelectionAndPastedAtThePoint()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = CreateCanvas(out var child);
        canvas.Select([child]);
        canvas.CopySelection();
        var xaml = (string)Clipboard.GetDataObject()!.GetData(DataFormats.Xaml)!;
        canvas.PreferredPasteFormats = [InkCanvasClipboardFormat.Xaml];

        canvas.Paste(new(PasteX, PasteY));

        var pasted = canvas.GetSelectedElements();
        await Assert.That(xaml).Contains("InkCanvas.Left=\"0\"");
        await Assert.That(xaml).Contains("InkCanvas.Top=\"0\"");
        await Assert.That(pasted.Count).IsEqualTo(1);
        await Assert.That(InkCanvas.GetLeft(pasted[0])).IsEqualTo(PasteX);
        await Assert.That(InkCanvas.GetTop(pasted[0])).IsEqualTo(PasteY);
        await Assert.That(canvas.Children.Count).IsEqualTo(Two);
    }

    /// <summary>The preferred formats decide what a paste reads when the clipboard holds both ink and XAML.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreferredFormatsDecideWhatIsPasted()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = CreateCanvas(out var child);
        var stroke = new Stroke(new StylusPointCollection([new Point(StrokeLeft, StrokeTop), new Point(StrokeRight, StrokeTop)]));
        canvas.Strokes.Add(stroke);
        canvas.Select([stroke], [child]);
        canvas.CopySelection();

        canvas.PreferredPasteFormats = [InkCanvasClipboardFormat.InkSerializedFormat, InkCanvasClipboardFormat.Xaml];
        canvas.Paste();
        var inkFirst = (strokes: canvas.Strokes.Count, children: canvas.Children.Count);

        canvas.PreferredPasteFormats = [InkCanvasClipboardFormat.Xaml, InkCanvasClipboardFormat.InkSerializedFormat];
        canvas.Paste();
        var xamlFirst = (strokes: canvas.Strokes.Count, children: canvas.Children.Count);

        await Assert.That(inkFirst).IsEqualTo((Two, 1));
        await Assert.That(xamlFirst).IsEqualTo((Two, Two));
    }

    /// <summary>Text is pasted as a wrapping text box when the text format is preferred, and cannot be pasted otherwise.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextIsPastedAsATextBoxWhenPreferred()
    {
        _ = InMemoryClipboardBackend.Install();
        Clipboard.SetText(Words);
        var canvas = new InkCanvas();
        var byDefault = canvas.CanPaste();
        canvas.PreferredPasteFormats = [InkCanvasClipboardFormat.Text];
        var preferred = canvas.CanPaste();

        canvas.Paste(new(PasteX, PasteY));

        var text = canvas.Children.Count == 1 ? canvas.Children[0] as TextBox : null;
        await Assert.That(byDefault).IsFalse();
        await Assert.That(preferred).IsTrue();
        await Assert.That(text?.Text).IsEqualTo(Words);
        await Assert.That(text?.TextWrapping).IsEqualTo(TextWrapping.Wrap);
    }

    /// <summary>A cut takes the selected strokes and elements away and leaves them on the clipboard.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CutRemovesStrokesAndElementsAndKeepsThemOnTheClipboard()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = CreateCanvas(out var child);
        var stroke = new Stroke(new StylusPointCollection([new Point(StrokeLeft, StrokeTop), new Point(StrokeRight, StrokeTop)]));
        canvas.Strokes.Add(stroke);
        canvas.Select([stroke], [child]);

        canvas.CutSelection();

        var data = Clipboard.GetDataObject()!;
        await Assert.That(canvas.Strokes.Count).IsEqualTo(0);
        await Assert.That(canvas.Children.Count).IsEqualTo(0);
        await Assert.That(data.GetDataPresent(StrokeCollection.InkSerializedFormat)).IsTrue();
        await Assert.That(data.GetDataPresent(DataFormats.Xaml)).IsTrue();
    }

    /// <summary>Creates a canvas with one element at a position and lays it out.</summary>
    /// <param name="child">The element.</param>
    /// <returns>The canvas.</returns>
    private static InkCanvas CreateCanvas(out Border child)
    {
        var canvas = new InkCanvas { Width = Extent, Height = Extent };
        child = new Border { Width = ElementExtent, Height = ElementExtent, Background = Brushes.Red };
        _ = canvas.Children.Add(child);
        InkCanvas.SetLeft(child, ElementLeft);
        InkCanvas.SetTop(child, ElementTop);
        canvas.Measure(new(Extent, Extent));
        canvas.Arrange(new(0, 0, Extent, Extent));
        return canvas;
    }
}
