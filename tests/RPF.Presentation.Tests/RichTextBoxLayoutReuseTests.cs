// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies document layout reuse and invalidation through public geometry operations.</summary>
[NotInParallel]
public sealed class RichTextBoxLayoutReuseTests
{
    /// <summary>The editor viewport width.</summary>
    private const double EditorWidth = 240;

    /// <summary>The editor viewport height.</summary>
    private const double EditorHeight = 60;

    /// <summary>The replacement font and embedded visual size.</summary>
    private const double LargerSize = 48;

    /// <summary>The narrower wrapping viewport.</summary>
    private const double NarrowWidth = 40;

    /// <summary>The alternate measurement multiplier.</summary>
    private const double MeasurementScale = 2;

    /// <summary>Stores deterministic measurement counters.</summary>
    private readonly CountingTextMeasurer _measurer = new();

    /// <summary>Stores the original text service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = _measurer;
    }

    /// <summary>Restores the original text service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Repeated layout, geometry, scrolling, and drawing reuse warmed text measurements.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StableGeometryAndRenderingReuseMeasurements()
    {
        var editor = Create(new("sample text"));
        var rectangle = editor.GetCharacterRect(0);
        var calls = _measurer.Calls;
        Layout(editor);
        var repeated = editor.GetCharacterRect(0);
        var point = new Point(rectangle.X, rectangle.Y + 1);
        var offset = editor.HitTestPosition(point);
        var position = editor.GetPositionFromPoint(point, true);
        editor.ScrollToHorizontalOffset(0);
        editor.ScrollToVerticalOffset(0);
        Layout(editor);
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderDocument(editor, drawing);
        await Assert.That(repeated).IsEqualTo(rectangle);
        await Assert.That(offset).IsEqualTo(0);
        await Assert.That(position?.CompareTo(editor.Document.ContentStart.GetInsertionPosition(System.Windows.Documents.LogicalDirection.Forward))).IsEqualTo(0);
        await Assert.That(drawing.Commands.Count).IsGreaterThan(0);
        await Assert.That(_measurer.Calls).IsEqualTo(calls);
    }

    /// <summary>Scrolling translates existing geometry without measuring five lines again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollingTranslatesCachedGeometry()
    {
        var editor = Create(new("one\r\ntwo\r\nthree\r\nfour\r\nfive"));
        var before = editor.GetCharacterRect(0);
        var calls = _measurer.Calls;
        editor.ScrollToVerticalOffset(EditorHeight);
        var after = editor.GetCharacterRect(0);
        await Assert.That(editor.VerticalOffset).IsGreaterThan(0);
        await Assert.That(after.Y).IsEqualTo(before.Y - editor.VerticalOffset);
        await Assert.That(after.X).IsEqualTo(before.X);
        await Assert.That(_measurer.Calls).IsEqualTo(calls);
    }

    /// <summary>Run edits replace cached insertion geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RunEditsInvalidateGeometry()
    {
        var run = new System.Windows.Documents.Run("a");
        var editor = Create(run);
        var before = editor.GetCharacterRect(run.Text.Length);
        var calls = _measurer.Calls;
        run.Text = "aaaa";
        var after = editor.GetCharacterRect(run.Text.Length);
        await Assert.That(after.X).IsGreaterThan(before.X);
        await Assert.That(_measurer.Calls).IsGreaterThan(calls);
    }

    /// <summary>Changing viewport width recomputes wrapping geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WidthChangesInvalidateWrapping()
    {
        var editor = Create(new("a a a a"));
        var before = editor.GetCharacterRect("a a a ".Length);
        var calls = _measurer.Calls;
        editor.Measure(new(NarrowWidth, EditorHeight));
        editor.Arrange(new(0, 0, NarrowWidth, EditorHeight));
        var after = editor.GetCharacterRect("a a a ".Length);
        await Assert.That(after.Y).IsGreaterThan(before.Y);
        await Assert.That(_measurer.Calls).IsGreaterThan(calls);
    }

    /// <summary>Inherited editor font changes invalidate geometry without a document revision change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritedFontChangesInvalidateGeometry()
    {
        var editor = Create(new("a"));
        var before = editor.GetCharacterRect(0);
        var revision = editor.Document.Revision;
        var calls = _measurer.Calls;
        editor.FontSize = LargerSize;
        var after = editor.GetCharacterRect(0);
        await Assert.That(editor.Document.Revision).IsEqualTo(revision);
        await Assert.That(after.Width).IsGreaterThan(before.Width);
        await Assert.That(_measurer.Calls).IsGreaterThan(calls);
    }

    /// <summary>Replacing the measurement service recomputes geometry from its dimensions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementMeasurerInvalidatesGeometry()
    {
        var editor = Create(new("a"));
        var before = editor.GetCharacterRect(0);
        CountingTextMeasurer replacement = new() { Scale = MeasurementScale };
        TextServices.Measurer = replacement;
        var after = editor.GetCharacterRect(0);
        await Assert.That(after.Width).IsEqualTo(before.Width * replacement.Scale);
        await Assert.That(replacement.Calls).IsGreaterThan(0);
    }

    /// <summary>Explicit measure invalidation observes changed dimensions from the same service instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitMeasureInvalidationRefreshesMutableMeasurer()
    {
        var editor = Create(new("a"));
        var before = editor.GetCharacterRect(0);
        var calls = _measurer.Calls;
        _measurer.Scale = MeasurementScale;
        editor.InvalidateMeasure();
        Layout(editor);
        var after = editor.GetCharacterRect(0);
        await Assert.That(after.Width).IsEqualTo(before.Width * _measurer.Scale);
        await Assert.That(_measurer.Calls).IsGreaterThan(calls);
    }

    /// <summary>Invalid or independently measured inline visuals invalidate the cached desired size.</summary>
    /// <param name="remeasureChild">Whether the child becomes measure-valid before querying the editor.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InlineChildSizeChangesInvalidateGeometry(bool remeasureChild)
    {
        var child = new ResizableChild();
        var paragraph = new System.Windows.Documents.Paragraph(new System.Windows.Documents.InlineUIContainer(child));
        paragraph.Inlines.Add(new System.Windows.Documents.Run("a"));
        var editor = new RichTextBox(new(paragraph));
        Layout(editor);
        var before = editor.GetCharacterRect(1);
        var calls = _measurer.Calls;
        child.Extent = LargerSize;
        child.InvalidateMeasure();
        if (remeasureChild)
        {
            child.Measure(new(EditorWidth, double.PositiveInfinity));
        }

        var after = editor.GetCharacterRect(1);
        await Assert.That(after.X).IsGreaterThan(before.X);
        await Assert.That(child.DesiredSize.Width).IsEqualTo(LargerSize);
        await Assert.That(_measurer.Calls).IsGreaterThan(calls);
    }

    /// <summary>Creates a warmed editor containing one run.</summary>
    /// <param name="run">The document content.</param>
    /// <returns>The arranged editor.</returns>
    private static RichTextBox Create(System.Windows.Documents.Run run)
    {
        var editor = new RichTextBox(new(new System.Windows.Documents.Paragraph(run)));
        Layout(editor);
        return editor;
    }

    /// <summary>Measures and arranges at the standard viewport.</summary>
    /// <param name="editor">The editor to lay out.</param>
    private static void Layout(RichTextBox editor)
    {
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
    }

    /// <summary>Counts deterministic font-dependent measurements.</summary>
    private sealed class CountingTextMeasurer : ITextMeasurer
    {
        /// <summary>Gets the number of measured text fragments.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets or sets the dimension multiplier.</summary>
        internal double Scale { get; set; } = 1;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize)
        {
            Calls++;
            return new(System.Globalization.StringInfo.ParseCombiningCharacters(text).Length * fontSize * Scale, fontSize * Scale);
        }
    }

    /// <summary>Exposes controllable embedded visual dimensions.</summary>
    private sealed class ResizableChild : UIElement
    {
        /// <summary>Gets or sets the desired width and height.</summary>
        internal double Extent { get; set; } = 12;

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => new(Extent, Extent);
    }
}
