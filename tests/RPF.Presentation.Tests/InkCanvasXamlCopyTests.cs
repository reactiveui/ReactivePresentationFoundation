// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the writer saves the children of an ink canvas and of the panels inside it, and that a XAML copy is the saved wrapper element.</summary>
[NotInParallel]
public sealed class InkCanvasXamlCopyTests
{
    /// <summary>The size of the available layout space.</summary>
    private const double Extent = 300;

    /// <summary>The left edge of the first element.</summary>
    private const double FirstLeft = 20;

    /// <summary>The top edge of the first element.</summary>
    private const double FirstTop = 30;

    /// <summary>The left edge of the second element.</summary>
    private const double SecondLeft = 120;

    /// <summary>The top edge of the second element.</summary>
    private const double SecondTop = 140;

    /// <summary>The width and height of an element.</summary>
    private const double ElementExtent = 40;

    /// <summary>The number of children of the stack panel.</summary>
    private const int PanelChildren = 2;

    /// <summary>The writer saves the children of an ink canvas with their attached positions, and the result loads back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriterSavesTheChildrenOfAnInkCanvas()
    {
        var canvas = new InkCanvas { Width = Extent, Height = Extent };
        var rectangle = new Rectangle { Width = ElementExtent, Height = ElementExtent, Fill = Brushes.Red };
        InkCanvas.SetLeft(rectangle, FirstLeft);
        InkCanvas.SetTop(rectangle, FirstTop);
        _ = canvas.Children.Add(rectangle);

        var xaml = XamlWriter.Save(canvas);
        var loaded = (InkCanvas)XamlReader.Parse(xaml);

        await Assert.That(xaml).Contains("<Rectangle");
        await Assert.That(loaded.Children.Count).IsEqualTo(1);
        await Assert.That(InkCanvas.GetLeft(loaded.Children[0])).IsEqualTo(FirstLeft);
        await Assert.That(InkCanvas.GetTop(loaded.Children[0])).IsEqualTo(FirstTop);
        await Assert.That(loaded.Width).IsEqualTo(Extent);
    }

    /// <summary>The writer saves the children of a panel that is a child of an ink canvas.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriterSavesTheChildrenOfAPanelInsideAnInkCanvas()
    {
        var canvas = new InkCanvas();
        _ = canvas.Children.Add(CreatePanel());

        var loaded = (InkCanvas)XamlReader.Parse(XamlWriter.Save(canvas));

        var panel = (StackPanel)loaded.Children[0];
        await Assert.That(panel.Children.Count).IsEqualTo(PanelChildren);
        await Assert.That(panel.Children[0]).IsTypeOf<Button>();
        await Assert.That(panel.Children[1]).IsTypeOf<Rectangle>();
    }

    /// <summary>A copy writes one wrapper ink canvas with the selected elements, moved to the origin, and a panel keeps its children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyWritesTheWrapperInkCanvasWithTheChildrenOfPanels()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = CreateCanvas(out var rectangle, out var panel);
        canvas.Select([rectangle, panel]);

        canvas.CopySelection();

        var xaml = (string)Clipboard.GetDataObject()!.GetData(DataFormats.Xaml)!;
        var wrapper = (InkCanvas)XamlReader.Parse(xaml);
        await Assert.That(wrapper.Children.Count).IsEqualTo(PanelChildren);
        await Assert.That(InkCanvas.GetLeft(wrapper.Children[0])).IsEqualTo(0);
        await Assert.That(InkCanvas.GetTop(wrapper.Children[0])).IsEqualTo(0);
        var copiedPanel = (StackPanel)wrapper.Children[1];
        await Assert.That(copiedPanel.Children.Count).IsEqualTo(PanelChildren);
        await Assert.That(wrapper.Width).IsEqualTo(SecondLeft + ElementExtent - FirstLeft);
    }

    /// <summary>A pasted copy brings back the panel together with its children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PastedCopyKeepsTheChildrenOfPanels()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = CreateCanvas(out var rectangle, out var panel);
        canvas.Select([rectangle, panel]);
        canvas.CopySelection();
        canvas.PreferredPasteFormats = [InkCanvasClipboardFormat.Xaml];

        canvas.Paste();

        var pasted = canvas.GetSelectedElements();
        await Assert.That(pasted.Count).IsEqualTo(PanelChildren);
        var pastedPanel = pasted[0] as StackPanel ?? (StackPanel)pasted[1];
        await Assert.That(pastedPanel.Children.Count).IsEqualTo(PanelChildren);
    }

    /// <summary>Creates a stack panel of a button and a rectangle.</summary>
    /// <returns>The panel.</returns>
    private static StackPanel CreatePanel()
    {
        var panel = new StackPanel { Width = ElementExtent, Height = ElementExtent };
        _ = panel.Children.Add(new Button { Width = ElementExtent / PanelChildren, Height = ElementExtent / PanelChildren });
        _ = panel.Children.Add(new Rectangle { Width = ElementExtent / PanelChildren, Height = ElementExtent / PanelChildren });
        return panel;
    }

    /// <summary>Creates a canvas with a rectangle and a stack panel at two positions and lays it out.</summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="panel">The stack panel.</param>
    /// <returns>The canvas.</returns>
    private static InkCanvas CreateCanvas(out Rectangle rectangle, out StackPanel panel)
    {
        var canvas = new InkCanvas { Width = Extent, Height = Extent };
        rectangle = new Rectangle { Width = ElementExtent, Height = ElementExtent, Fill = Brushes.Red };
        panel = CreatePanel();
        InkCanvas.SetLeft(rectangle, FirstLeft);
        InkCanvas.SetTop(rectangle, FirstTop);
        InkCanvas.SetLeft(panel, SecondLeft);
        InkCanvas.SetTop(panel, SecondTop);
        _ = canvas.Children.Add(rectangle);
        _ = canvas.Children.Add(panel);
        canvas.Measure(new(Extent, Extent));
        canvas.Arrange(new(0, 0, Extent, Extent));
        return canvas;
    }
}
