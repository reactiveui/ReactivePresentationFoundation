// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks that the values a style, the theme style or a trigger gives a text element of a <see cref="RichTextBox"/> are no edits of its document,
/// that local values still are, and the hyperlink style of the Aero2 style of the rich text box.
/// </summary>
[NotInParallel]
public sealed class RichTextBoxStyleValueTests
{
    /// <summary>A rich text box that holds a document with styled elements has no undo unit and has raised no text change.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FreshEditorHasNoUndoUnit()
    {
        var fixture = new Fixture(true);
        await Assert.That(fixture.Editor.CanUndo).IsFalse();
        await Assert.That(fixture.Changes).IsEqualTo(0);
    }

    /// <summary>A value of a style is no edit: it adds no undo unit and raises no text change, but the document lays out and paints again.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleValueIsNoEdit()
    {
        var fixture = new Fixture();
        var generation = fixture.LayoutGeneration;
        var style = new Style(typeof(Run));
        style.Setters.Add(new Setter(TextElement.FontWeightProperty, FontWeights.Bold));
        fixture.Run.Style = style;
        await Assert.That(fixture.Run.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(fixture.Changes).IsEqualTo(0);
        await Assert.That(fixture.Editor.CanUndo).IsFalse();
        await Assert.That(fixture.LayoutGeneration).IsGreaterThan(generation);
    }

    /// <summary>A value that a trigger of a style gives is no edit, when it starts and when it ends.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TriggerValueIsNoEdit()
    {
        var fixture = new Fixture(true);
        var style = new Style(typeof(Run));
        style.Triggers.Add(new Trigger { Property = ContentElement.IsEnabledProperty, Value = false, Setters = { new Setter(TextElement.FontWeightProperty, FontWeights.Bold) } });
        fixture.Run.Style = style;
        fixture.Run.IsEnabled = false;
        await Assert.That(fixture.Run.FontWeight).IsEqualTo(FontWeights.Bold);
        fixture.Run.IsEnabled = true;
        await Assert.That(fixture.Run.FontWeight).IsEqualTo(FontWeights.Normal);
        await Assert.That(fixture.Changes).IsEqualTo(0);
        await Assert.That(fixture.Editor.CanUndo).IsFalse();
    }

    /// <summary>A local value is still an edit of the document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LocalValueIsAnEdit()
    {
        var fixture = new Fixture();
        fixture.Run.FontWeight = FontWeights.Bold;
        await Assert.That(fixture.Changes).IsGreaterThan(0);
        await Assert.That(fixture.Editor.CanUndo).IsTrue();
    }

    /// <summary>A hyperlink in an enabled rich text box has its theme color, is blue under the mouse and gets its theme color back; none of it is an edit.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HyperlinkIsBlueUnderTheMouse()
    {
        var fixture = new Fixture(true);
        await Assert.That(fixture.Link.Foreground).IsSameReferenceAs(SystemColors.HotTrackBrush);
        ContentThemeProbe.PlaceMouse(fixture.Link, true);
        await Assert.That(fixture.Link.Foreground).IsSameReferenceAs(Brushes.Blue);
        ContentThemeProbe.PlaceMouse(fixture.Link, false);
        await Assert.That(fixture.Link.Foreground).IsSameReferenceAs(SystemColors.HotTrackBrush);
        await Assert.That(fixture.Changes).IsEqualTo(0);
        await Assert.That(fixture.Editor.CanUndo).IsFalse();
    }

    /// <summary>A hyperlink in a rich text box that does not enable its document is gray, also under the mouse, and the change is no edit.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HyperlinkIsGrayInADisabledDocument()
    {
        var fixture = new Fixture(true);
        fixture.Editor.IsDocumentEnabled = false;
        await Assert.That(fixture.Link.IsEnabled).IsFalse();
        await Assert.That(fixture.Link.Foreground).IsSameReferenceAs(SystemColors.GrayTextBrush);
        ContentThemeProbe.PlaceMouse(fixture.Link, true);
        await Assert.That(fixture.Link.Foreground).IsSameReferenceAs(SystemColors.GrayTextBrush);
        fixture.Editor.IsDocumentEnabled = true;
        await Assert.That(fixture.Link.Foreground).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(fixture.Changes).IsEqualTo(0);
        await Assert.That(fixture.Editor.CanUndo).IsFalse();
    }

    /// <summary>The style of the hyperlink in the resources of the rich text box style does not apply to a hyperlink outside it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HyperlinkOutsideTheEditorIsRedUnderTheMouse()
    {
        var link = new Hyperlink(new Run("link"));
        _ = new FlowDocument(new Paragraph(link));
        ContentThemeProbe.PlaceMouse(link, true);
        await Assert.That(link.Foreground).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>A rich text box with a document of one paragraph that holds a run and a hyperlink, which counts the text changes.</summary>
    private sealed class Fixture
    {
        /// <summary>The number of text changes.</summary>
        private int _changes;

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        /// <param name="documentEnabled">Whether the rich text box enables its document.</param>
        internal Fixture(bool documentEnabled = false)
        {
            Run = new("text");
            Link = new(new Run("link"));
            Document = new(new Paragraph(Run));
            ((Paragraph)Document.Blocks.FirstBlock).Inlines.Add(Link);
            Editor = new(Document) { IsDocumentEnabled = documentEnabled };
            Editor.TextChanged += (_, _) => _changes++;
        }

        /// <summary>Gets the number of text changes.</summary>
        internal int Changes => _changes;

        /// <summary>Gets the layout generation of the document, which grows when the document has to be laid out again.</summary>
        internal long LayoutGeneration =>
            (long)typeof(FlowDocument).GetProperty(nameof(LayoutGeneration), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Document)!;

        /// <summary>Gets the rich text box.</summary>
        internal RichTextBox Editor { get; }

        /// <summary>Gets the document.</summary>
        internal FlowDocument Document { get; }

        /// <summary>Gets the run.</summary>
        internal Run Run { get; }

        /// <summary>Gets the hyperlink.</summary>
        internal Hyperlink Link { get; }
    }
}
#endif
