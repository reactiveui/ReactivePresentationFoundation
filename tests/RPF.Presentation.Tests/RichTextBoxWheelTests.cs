// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies document wheel scrolling and preview cancellation.</summary>
[NotInParallel]
public sealed class RichTextBoxWheelTests
{
    /// <summary>The arranged editor width.</summary>
    private const double EditorWidth = 100;

    /// <summary>The arranged editor height.</summary>
    private const double EditorHeight = 40;

    /// <summary>The delta for scrolling down one detent.</summary>
    private const int DownwardDelta = -120;

    /// <summary>The pointer coordinate within the text viewport.</summary>
    private const int PointerCoordinate = 10;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new WheelTextMeasurer();
    }

    /// <summary>Restores measurement and modifier state.</summary>
    [After(Test)]
    public void AfterTest()
    {
        new RichTextBox().RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Left) { RoutedEvent = UIElement.KeyUpEvent });
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>Vertical wheel input changes only the vertical offset and clamps at the end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerticalWheelScrollsAndClamps()
    {
        var editor = Create();
        editor.DispatchMouseWheel(new(PointerCoordinate, PointerCoordinate), DownwardDelta);
        var first = editor.VerticalOffset;
        editor.DispatchMouseWheel(new(PointerCoordinate, PointerCoordinate), int.MinValue);
        var maximum = editor.VerticalOffset;
        editor.DispatchMouseWheel(new(PointerCoordinate, PointerCoordinate), int.MinValue);
        await Assert.That(first).IsGreaterThan(0);
        await Assert.That(editor.HorizontalOffset).IsEqualTo(0);
        await Assert.That(editor.VerticalOffset).IsEqualTo(maximum);
        editor.DispatchMouseWheel(new(PointerCoordinate, PointerCoordinate), int.MaxValue);
        await Assert.That(editor.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>Horizontal packets and Shift-wheel input scroll the horizontal axis.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HorizontalAndShiftWheelScrollHorizontally()
    {
        var editor = Create();
        editor.DispatchMouseWheel(new(PointerCoordinate, PointerCoordinate), -DownwardDelta, true);
        var first = editor.HorizontalOffset;
        editor.DispatchMouseWheel(new(PointerCoordinate, PointerCoordinate), DownwardDelta, false, System.Windows.Input.ModifierKeys.Shift);
        await Assert.That(first).IsGreaterThan(0);
        await Assert.That(editor.HorizontalOffset).IsGreaterThan(first);
        await Assert.That(editor.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>Disabled scrolling clamps to zero and leaves wheel input unhandled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisabledAxesRemainAtZero()
    {
        var editor = Create();
        editor.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        editor.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        editor.DispatchMouseWheel(new(PointerCoordinate, PointerCoordinate), DownwardDelta);
        editor.DispatchMouseWheel(new(PointerCoordinate, PointerCoordinate), -DownwardDelta, true);
        await Assert.That(editor.VerticalOffset).IsEqualTo(0);
        await Assert.That(editor.HorizontalOffset).IsEqualTo(0);
    }

    /// <summary>Preview handlers can cancel default scrolling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreviewHandledPreventsScrolling()
    {
        var editor = Create();
        editor.PreviewMouseWheel += static (_, args) => args.Handled = true;
        editor.DispatchMouseWheel(new(PointerCoordinate, PointerCoordinate), DownwardDelta);
        await Assert.That(editor.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>Creates an editor with overflow on both axes.</summary>
    /// <returns>The arranged editor.</returns>
    private static RichTextBox Create()
    {
        var run = new System.Windows.Documents.Run("x\r\none\r\ntwo\r\nthree\r\nfour\r\nfive");
        var document = new System.Windows.Documents.FlowDocument(new System.Windows.Documents.Paragraph(run));
        var editor = new RichTextBox(document)
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        return editor;
    }

    /// <summary>Provides deterministic text dimensions.</summary>
    private sealed class WheelTextMeasurer : ITextMeasurer
    {
        /// <summary>The oversized glyph width relative to the viewport.</summary>
        private const int OversizedGlyphFactor = 10;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text == "x" ? EditorWidth * OversizedGlyphFactor : text.Length * fontSize, fontSize);
    }
}
