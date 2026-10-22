// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies public document pointer behavior with and without arranged geometry.</summary>
[NotInParallel]
public sealed class TextPointerLayoutTests
{
    /// <summary>The finite editor width.</summary>
    private const double EditorWidth = 200;

    /// <summary>The finite editor height.</summary>
    private const double EditorHeight = 100;

    /// <summary>The deterministic document font size.</summary>
    private const double FontSize = 10;

    /// <summary>An interior character offset.</summary>
    private const int InteriorOffset = 1;

    /// <summary>The distance between the two visual lines.</summary>
    private const int OneLine = 1;

    /// <summary>A movement beyond either document boundary.</summary>
    private const int BeyondLines = 10;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Unarranged pointers report no geometry and retain their exact symbol position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutLayoutRetainsSymbolPositionWithForwardDirection()
    {
        var run = new Run("abc");
        var document = new FlowDocument(new Paragraph(run));
        _ = new RichTextBox(document);
        var pointer = run.ElementStart.GetPositionAtOffset(0, LogicalDirection.Backward)!;

        var result = pointer.GetLineStartPosition(0, out var actualCount);

        await Assert.That(pointer.HasValidLayout).IsFalse();
        await Assert.That(pointer.IsAtLineStartPosition).IsFalse();
        await Assert.That(pointer.GetCharacterRect(LogicalDirection.Forward)).IsEqualTo(Rect.Empty);
        await Assert.That(pointer.GetCharacterRect(LogicalDirection.Backward)).IsEqualTo(Rect.Empty);
        await Assert.That(actualCount).IsEqualTo(0);
        await Assert.That(pointer.GetOffsetToPosition(result)).IsEqualTo(0);
        await Assert.That(result.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(pointer.GetLineStartPosition(OneLine)).IsNull();
        await Assert.That(pointer.GetLineStartPosition(-OneLine)).IsNull();
    }

    /// <summary>Arranged pointers move between visual lines and clamp the reported movement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrangedTwoLinesReportStartsAndClampMovement()
    {
        var first = new Run("abc");
        var second = new Run("def");
        var document = new FlowDocument(new Paragraph(first)) { FontSize = FontSize };
        document.Blocks.Add(new Paragraph(second));
        var editor = new RichTextBox(document)
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        var interior = first.ContentStart.GetPositionAtOffset(InteriorOffset)!;

        var next = interior.GetLineStartPosition(OneLine, out var nextCount);
        var clampedEnd = interior.GetLineStartPosition(BeyondLines, out var endCount);
        var clampedStart = next.GetLineStartPosition(-BeyondLines, out var startCount);
        var firstCaret = first.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var interiorCaret = interior.GetCharacterRect(LogicalDirection.Forward);
        var secondCaret = next.GetCharacterRect(LogicalDirection.Forward);

        await Assert.That(interior.HasValidLayout).IsTrue();
        await Assert.That(interior.IsAtLineStartPosition).IsFalse();
        await Assert.That(first.ContentStart.IsAtLineStartPosition).IsTrue();
        await Assert.That(next.IsAtLineStartPosition).IsTrue();
        await Assert.That(nextCount).IsEqualTo(OneLine);
        await Assert.That(second.ContentStart.GetOffsetToPosition(next)).IsEqualTo(0);
        await Assert.That(next.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(endCount).IsEqualTo(OneLine);
        await Assert.That(next.GetOffsetToPosition(clampedEnd)).IsEqualTo(0);
        await Assert.That(startCount).IsEqualTo(-OneLine);
        await Assert.That(first.ContentStart.GetOffsetToPosition(clampedStart)).IsEqualTo(0);
        await Assert.That(interior.GetLineStartPosition(BeyondLines)).IsNull();
        await Assert.That(next.GetLineStartPosition(-BeyondLines)).IsNull();
        await Assert.That(firstCaret.IsEmpty).IsFalse();
        await Assert.That(firstCaret.Width).IsEqualTo(0);
        await Assert.That(firstCaret.Height).IsGreaterThan(0);
        await Assert.That(interiorCaret.X - firstCaret.X).IsEqualTo(FontSize);
        await Assert.That(interiorCaret.Y).IsEqualTo(firstCaret.Y);
        await Assert.That(secondCaret.Y).IsGreaterThan(firstCaret.Y);
    }

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
