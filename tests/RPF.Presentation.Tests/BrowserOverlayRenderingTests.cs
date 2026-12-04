// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies visible overlay drawing above a cached browser image.</summary>
[NotInParallel]
public sealed partial class BrowserOverlayRenderingTests
{
    /// <summary>The arranged overlay surface width.</summary>
    private const int SurfaceWidth = 240;

    /// <summary>The arranged overlay surface height.</summary>
    private const int SurfaceHeight = 120;

    /// <summary>The address editor width.</summary>
    private const int AddressWidth = 160;

    /// <summary>The overlay controls' arranged height.</summary>
    private const int ControlHeight = 30;

    /// <summary>The Go button width.</summary>
    private const int GoButtonWidth = 50;

    /// <summary>The Go button's left margin.</summary>
    private const int GoButtonLeftMargin = 170;

    /// <summary>The minimum number of opaque overlay rectangles expected.</summary>
    private const int MinimumOpaqueRectangleCount = 2;

    /// <summary>The browser's index in the overlay visual children.</summary>
    private const int BrowserChildIndex = 0;

    /// <summary>The address editor's index in the overlay visual children.</summary>
    private const int AddressChildIndex = 1;

    /// <summary>The Go button's index in the overlay visual children.</summary>
    private const int GoButtonChildIndex = 2;

    /// <summary>The browser image precedes opaque address and Go drawing in visual order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SameCellOverlayDrawsAfterBrowserImage()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
        using var browser = new WebBrowser();
        var backend = new OverlayBackend();
        browser.AttachBackend(backend);
        var address = CreateAddress();
        var go = CreateGo();
        var root = new Grid();
        _ = root.Children.Add(browser);
        _ = root.Children.Add(address);
        _ = root.Children.Add(go);
        try
        {
            root.Measure(new(SurfaceWidth, SurfaceHeight));
            root.Arrange(new(0, 0, SurfaceWidth, SurfaceHeight));
            var commands = new List<DrawCommand>();
            RecordVisual(root, commands);
            var imageIndex = commands.FindIndex(static command => command is ImageDrawCommand);
            var addressIndex = commands.FindIndex(command => command is FormattedTextDrawCommand text && text.Text.Text == address.Text);
            var goIndex = commands.FindIndex(static command => command is FormattedTextDrawCommand { Text.Text: "Go" } or TextDrawCommand { Text: "Go" });
            await Assert.That(imageIndex >= 0).IsTrue();
            await Assert.That(addressIndex > imageIndex).IsTrue();
            await Assert.That(goIndex > addressIndex).IsTrue();
            await Assert.That(root.VisualChildren[BrowserChildIndex]).IsSameReferenceAs(browser);
            await Assert.That(root.VisualChildren[AddressChildIndex]).IsSameReferenceAs(address);
            await Assert.That(root.VisualChildren[GoButtonChildIndex]).IsSameReferenceAs(go);
            await Assert.That(browser.GetBrowserFrame()).IsSameReferenceAs(backend.Frame);
            await Assert.That(address.Bounds.Y < browser.Bounds.Bottom && address.Bounds.X < browser.Bounds.Right).IsTrue();
            await Assert.That(go.Bounds.Y < browser.Bounds.Bottom && go.Bounds.X < browser.Bounds.Right).IsTrue();
            var opaqueRectangleCount = 0;
            foreach (var command in commands)
            {
                if (command is RectangleDrawCommand rectangle &&
                    rectangle.Brush is SolidColorBrush { Color: var color } && color == Colors.White &&
                    rectangle.Rect.Width > 0 &&
                    rectangle.Rect.Height > 0)
                {
                    opaqueRectangleCount++;
                }
            }

            await Assert.That(opaqueRectangleCount >= MinimumOpaqueRectangleCount).IsTrue();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Creates the opaque address overlay.</summary>
    /// <returns>The address input.</returns>
    private static TextBox CreateAddress() => new()
    {
        Text = "https://example.test/overlay",
        Width = AddressWidth,
        Height = ControlHeight,
        Background = Brushes.White,
        Foreground = Brushes.Black,
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top
    };

    /// <summary>Creates the opaque navigation overlay.</summary>
    /// <returns>The navigation button.</returns>
    private static Button CreateGo() => new()
    {
        Content = "Go",
        Width = GoButtonWidth,
        Height = ControlHeight,
        Background = Brushes.White,
        Foreground = Brushes.Black,
        Margin = new(GoButtonLeftMargin, 0, 0, 0),
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top
    };

    /// <summary>Records drawing in the renderer's parent-before-child visual order.</summary>
    /// <param name="visual">The current visual.</param>
    /// <param name="commands">The accumulated local drawing commands.</param>
    private static void RecordVisual(Visual visual, List<DrawCommand> commands)
    {
        using var drawing = new DrawingRecorder();
        visual.RenderDrawing(drawing);
        commands.AddRange(drawing.Commands);
        foreach (var child in visual.VisualChildren)
        {
            RecordVisual(child, commands);
        }
    }
}
