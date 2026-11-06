// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Verifies editable RPF controls over a browser viewport.</summary>
[NotInParallel]
public sealed partial class BrowserOverlayInputTests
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

    /// <summary>The pointer coordinate that targets the overlay controls.</summary>
    private const int OverlayPointerX = 5;

    /// <summary>The pointer coordinate within the overlay controls.</summary>
    private const int OverlayPointerY = 10;

    /// <summary>The pointer coordinate that targets the uncovered browser area.</summary>
    private const int BrowserPointerX = 80;

    /// <summary>The browser pointer's vertical coordinate.</summary>
    private const int BrowserPointerY = 70;

    /// <summary>The pointer coordinate that targets the Go button.</summary>
    private const int GoPointerX = 180;

    /// <summary>The version field value for window input packets.</summary>
    private const int InputPacketVersion = 1;

    /// <summary>The kind field value for committed text packets.</summary>
    private const int TextInputKind = 3;

    /// <summary>The kind field value for physical key packets.</summary>
    private const int KeyInputKind = 1;

    /// <summary>The kind field value for physical key release packets.</summary>
    private const int KeyReleaseKind = 2;

    /// <summary>The Enter key code.</summary>
    private const int EnterKey = 13;

    /// <summary>The Tab key code used to move focus.</summary>
    private const int TabKey = 2;

    /// <summary>The modifier bit used to move focus backward with Tab.</summary>
    private const int ShiftModifier = 4;

    /// <summary>Overlay typing and Go activation bypass the browser input sink.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OverlayTextAndGoRouteToControlsAboveBrowser()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new OverlayTextMeasurer();
        using var browser = new WebBrowser();
        var backend = new OverlayBackend();
        browser.AttachBackend(backend);
        var address = new TextBox
        {
            Width = AddressWidth,
            Height = ControlHeight,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };
        var go = new Button
        {
            Content = "Go",
            Width = GoButtonWidth,
            Height = ControlHeight,
            Margin = new(GoButtonLeftMargin, 0, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };
        go.Click += (_, _) => browser.Navigate(address.Text);
        var root = CreateRoot(browser, address, go);
        var input = new WindowInputDispatcher(root);
        try
        {
            input.PointerPressed(new(OverlayPointerX, OverlayPointerY));
            input.PointerReleased(new(OverlayPointerX, OverlayPointerY));
            var focused = address.IsKeyboardFocused;
            const string Destination = "https://example.test/overlay";
            foreach (var character in Destination)
            {
                input.Dispatch(new() { Version = InputPacketVersion, Kind = TextInputKind, Scalar = character });
            }

            input.Dispatch(new() { Version = InputPacketVersion, Kind = KeyInputKind, Key = EnterKey });
            input.Dispatch(new() { Version = InputPacketVersion, Kind = KeyReleaseKind, Key = EnterKey });
            input.PointerPressed(new(GoPointerX, OverlayPointerY));
            input.PointerReleased(new(GoPointerX, OverlayPointerY));
            await Assert.That(focused).IsTrue();
            await Assert.That(address.Text).IsEqualTo(Destination);
            await Assert.That(backend.PendingRequest?.Uri).IsEqualTo(new(Destination));
            await Assert.That(backend.Inputs.Count).IsEqualTo(0);
            await Assert.That(backend.KeyCount).IsEqualTo(0);
            await Assert.That(backend.TextCount).IsEqualTo(0);
        }
        finally
        {
            RetireInput(input, root, previous);
        }
    }

    /// <summary>Uncovered browser pixels receive input and Tab still reaches both overlays.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UncoveredBrowserAndOverlayTabTargetsRemainUsable()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new OverlayTextMeasurer();
        using var browser = new WebBrowser();
        var backend = new OverlayBackend();
        browser.AttachBackend(backend);
        var address = new TextBox
        {
            Width = AddressWidth,
            Height = ControlHeight,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };
        var go = new Button
        {
            Content = "Go",
            Width = GoButtonWidth,
            Height = ControlHeight,
            Margin = new(GoButtonLeftMargin, 0, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };
        var root = CreateRoot(browser, address, go);
        var input = new WindowInputDispatcher(root);
        try
        {
            input.PointerPressed(new(BrowserPointerX, BrowserPointerY));
            input.PointerReleased(new(BrowserPointerX, BrowserPointerY));
            var browserFocused = browser.IsKeyboardFocused;
            input.PointerPressed(new(OverlayPointerX, OverlayPointerY));
            input.PointerReleased(new(OverlayPointerX, OverlayPointerY));
            input.Dispatch(new() { Version = InputPacketVersion, Kind = KeyInputKind, Key = TabKey });
            var goFocused = go.IsKeyboardFocused;
            input.Dispatch(new() { Version = InputPacketVersion, Kind = KeyInputKind, Key = TabKey, Modifiers = ShiftModifier });
            await Assert.That(browserFocused).IsTrue();
            await Assert.That(backend.Inputs.Exists(static packet =>
                packet.Action == BrowserPointerAction.Pressed &&
                packet.Position == new Point(BrowserPointerX, BrowserPointerY))).IsTrue();
            await Assert.That(goFocused).IsTrue();
            await Assert.That(address.IsKeyboardFocused).IsTrue();
            await Assert.That(backend.KeyCount).IsEqualTo(0);
        }
        finally
        {
            RetireInput(input, root, previous);
        }
    }

    /// <summary>Retires input and the visual tree before restoring the ambient text backend.</summary>
    /// <param name="input">The fixture's input dispatcher.</param>
    /// <param name="root">The fixture's arranged root.</param>
    /// <param name="previous">The previous text backend.</param>
    private static void RetireInput(WindowInputDispatcher input, Grid root, ITextMeasurer? previous)
    {
        try
        {
            input.Deactivate();
        }
        finally
        {
            try
            {
                root.Children.Clear();
                root.UpdateLayout();
            }
            finally
            {
                TextServices.Measurer = previous;
            }
        }
    }

    /// <summary>Layers the controls in the same grid cell as the browser.</summary>
    /// <param name="browser">The covered viewport.</param>
    /// <param name="address">The overlay editor.</param>
    /// <param name="go">The overlay button.</param>
    /// <returns>The arranged root.</returns>
    private static Grid CreateRoot(WebBrowser browser, TextBox address, Button go)
    {
        var root = new Grid();
        _ = root.Children.Add(browser);
        _ = root.Children.Add(address);
        _ = root.Children.Add(go);
        root.Measure(new(SurfaceWidth, SurfaceHeight));
        root.Arrange(new(0, 0, SurfaceWidth, SurfaceHeight));
        return root;
    }

    /// <summary>Measures text without a native renderer.</summary>
    private sealed class OverlayTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
