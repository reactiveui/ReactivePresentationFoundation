// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies geometry reads during reactive document changes see committed content.</summary>
[NotInParallel]
public sealed class RichTextBoxReactiveGeometryTests
{
    /// <summary>The arranged viewport width.</summary>
    private const double EditorWidth = 240;

    /// <summary>The arranged viewport height.</summary>
    private const double EditorHeight = 120;

    /// <summary>The first character of the second line.</summary>
    private const int SecondLineOffset = 3;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Observers query the new line before the document publishes its revision.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RunObserverReadsCurrentGeometryBeforeDocumentRevisionChanges()
    {
        var run = new Run("abcd");
        var editor = Create(run);
        var before = editor.GetCharacterRect(SecondLineOffset);
        var revision = editor.Document.Revision;
        Rect observed = default;
        long observedRevision = -1;
        using var observation = run.ObserveChanges(Run.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ =>
        {
            observed = editor.GetCharacterRect(SecondLineOffset);
            observedRevision = editor.Document.Revision;
        }));
        run.Text = "a\r\nb";
        var after = editor.GetCharacterRect(SecondLineOffset);
        await Assert.That(observedRevision).IsEqualTo(revision);
        await Assert.That(observed.Y).IsGreaterThan(before.Y);
        await Assert.That(observed).IsEqualTo(after);
    }

    /// <summary>A failed publication leaves geometry consistent with the committed run value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingObserverCannotRetainGeometryForPreviousText()
    {
        var run = new Run("abcd");
        var editor = Create(run);
        var before = editor.GetCharacterRect(SecondLineOffset);
        using var observation = run.ObserveChanges(Run.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(static _ => throw new InvalidOperationException("observer")));
        await Assert.That(() => run.Text = "a\r\nb").Throws<InvalidOperationException>();
        var after = editor.GetCharacterRect(SecondLineOffset);
        await Assert.That(run.Text).IsEqualTo("a\r\nb");
        await Assert.That(after.Y).IsGreaterThan(before.Y);
        await Assert.That(editor.GetCharacterRect(SecondLineOffset)).IsEqualTo(after);
    }

    /// <summary>Nested text changes refresh geometry within a formatting batch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormattingObserverReadsGeometryAfterNestedTextMutation()
    {
        var run = new Run("abcd");
        var editor = Create(run);
        var warmed = editor.GetCharacterRect(SecondLineOffset);
        var revision = editor.Document.Revision;
        Rect before = default;
        Rect after = default;
        long observedRevision = -1;
        using var observation = run.ObserveChanges(TextElement.FontWeightProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ =>
        {
            before = editor.GetCharacterRect(SecondLineOffset);
            run.Text = "a\r\nb";
            after = editor.GetCharacterRect(SecondLineOffset);
            observedRevision = editor.Document.Revision;
        }));
        new TextRange(editor.Document.ContentStart, run.ContentEnd).ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);
        await Assert.That(observedRevision).IsEqualTo(revision);
        await Assert.That(before.Y).IsEqualTo(warmed.Y);
        await Assert.That(after.Y).IsGreaterThan(before.Y);
        await Assert.That(editor.GetCharacterRect(SecondLineOffset)).IsEqualTo(after);
    }

    /// <summary>Creates a measured editor containing the supplied run.</summary>
    /// <param name="run">The document content.</param>
    /// <returns>The arranged editor.</returns>
    private static RichTextBox Create(Run run)
    {
        var editor = new RichTextBox(new(new Paragraph(run)));
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        return editor;
    }

    /// <summary>Measures each character using its font size.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
