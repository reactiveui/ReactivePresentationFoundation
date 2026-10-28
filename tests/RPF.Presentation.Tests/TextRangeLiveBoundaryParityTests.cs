// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native live range normalization independently of previously returned public pointers.</summary>
public sealed class TextRangeLiveBoundaryParityTests
{
    /// <summary>Owned range endpoints normalize inward after a split while returned pointers retain ordinary gravity.</summary>
    /// <param name="kind">The inserted inline type.</param>
    /// <param name="selection">Whether to use a rich text editor selection.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task OwnedEndNormalizesAfterSplitWhileReturnedPointerRetainsGravity(
        [Matrix("Run", "Span", "LineBreak")] string kind,
        [Matrix(false, true)] bool selection)
    {
        var result = await OnSta(() =>
        {
            const int splitOffset = 2;
            const int trailingOffset = 3;
            var run = new Run("abcd");
            var paragraph = new Paragraph(run);
            var document = new FlowDocument(paragraph);
            var trailing = run.ContentStart.GetPositionAtOffset(trailingOffset)!;
            var range = CreateRange(document, trailing, run.ContentEnd, selection);
            var returnedEnd = range.End;
            var returnedStart = range.Start;
            var split = run.ContentStart.GetPositionAtOffset(splitOffset)!;
            _ = kind switch
            {
                "Run" => (Inline)new Run("x", split),
                "Span" => new Span(new Run("x"), split),
                _ => new LineBreak(split),
            };
            var after = (Run)paragraph.Inlines.LastInline!;
            return (
                returnedEndOffset: after.ElementEnd.GetOffsetToPosition(returnedEnd),
                ownedEndOffset: after.ContentEnd.GetOffsetToPosition(range.End),
                startOffset: returnedStart.GetOffsetToPosition(range.Start),
                width: range.Start.GetOffsetToPosition(range.End),
                replaced: !ReferenceEquals(returnedEnd, range.End),
                text: range.Text);
        });

        await Assert.That(result.returnedEndOffset).IsEqualTo(0);
        await Assert.That(result.ownedEndOffset).IsEqualTo(0);
        await Assert.That(result.startOffset).IsEqualTo(0);
        await Assert.That(result.width).IsEqualTo(1);
        await Assert.That(result.replaced).IsTrue();
        await Assert.That(result.text).IsEqualTo("d");
    }

    /// <summary>A dirty collapsed range retains its chosen gravity and one shared caret pointer.</summary>
    /// <param name="direction">The original caret gravity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(LogicalDirection.Backward)]
    [Arguments(LogicalDirection.Forward)]
    public async Task CollapsedRangeRetainsGravityAfterSplit(LogicalDirection direction)
    {
        var result = await OnSta(() =>
        {
            const int splitOffset = 2;
            var run = new Run("abcd");
            var paragraph = new Paragraph(run);
            _ = new FlowDocument(paragraph);
            var caret = run.ContentStart.GetPositionAtOffset(splitOffset, direction)!;
            var range = new TextRange(caret, caret);
            _ = run.ContentStart.GetPositionAtOffset(splitOffset)!.InsertLineBreak();
            var expected = direction == LogicalDirection.Backward ? run.ContentEnd : paragraph.Inlines.LastInline!.ContentStart;
            return (
                offset: expected.GetOffsetToPosition(range.Start),
                direction: range.Start.LogicalDirection,
                shared: ReferenceEquals(range.Start, range.End),
                empty: range.IsEmpty);
        });

        await Assert.That(result.offset).IsEqualTo(0);
        await Assert.That(result.direction).IsEqualTo(direction);
        await Assert.That(result.shared).IsTrue();
        await Assert.That(result.empty).IsTrue();
    }

    /// <summary>Creates either a standalone range or the editor-owned selection.</summary>
    /// <param name="document">The source document.</param>
    /// <param name="start">The first selected boundary.</param>
    /// <param name="end">The last selected boundary.</param>
    /// <param name="selection">Whether to return an editor selection.</param>
    /// <returns>The selected native-style range.</returns>
    private static TextRange CreateRange(FlowDocument document, TextPointer start, TextPointer end, bool selection)
    {
        if (!selection)
        {
            return new(start, end);
        }

        var editor = new RichTextBox(document);
        editor.Selection.Select(start, end);
        return editor.Selection;
    }

    /// <summary>Executes document operations on an STA thread when available.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="action">The scenario to execute.</param>
    /// <returns>A task representing the scenario.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }
}
