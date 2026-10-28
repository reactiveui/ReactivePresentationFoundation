// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks run-local range normalization against native WPF.</summary>
public sealed class TextRangeRunEndpointParityTests
{
    /// <summary>Checks both endpoint orders and gravities, including raw Unicode interior positions.</summary>
    /// <param name="text">The run text.</param>
    /// <param name="first">The lower raw offset.</param>
    /// <param name="last">The upper raw offset.</param>
    /// <param name="backwardStart">The native normalized start with backward lower gravity.</param>
    /// <param name="backwardEnd">The native normalized end with backward lower gravity.</param>
    /// <param name="forwardStart">The native normalized start with forward lower gravity.</param>
    /// <param name="forwardEnd">The native normalized end with forward lower gravity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("abc", 0, 0, 0, 0, 0, 0)]
    [Arguments("abc", 1, 1, 1, 1, 1, 1)]
    [Arguments("abc", 3, 3, 3, 3, 3, 3)]
    [Arguments("abc", 0, 3, 0, 3, 0, 3)]
    [Arguments("abc", 1, 2, 1, 2, 1, 2)]
    [Arguments("a\u0301b", 1, 1, 0, 0, 2, 2)]
    [Arguments("a\u0301b", 0, 1, 0, 0, 0, 0)]
    [Arguments("a\u0301b", 1, 2, 2, 2, 2, 2)]
    [Arguments("a\u0301b", 1, 3, 2, 3, 2, 3)]
    [Arguments("a\u0301\u0327b", 1, 2, 0, 0, 3, 3)]
    [Arguments("a\U0001F600b", 2, 2, 1, 1, 3, 3)]
    [Arguments("a\U0001F600b", 1, 2, 1, 1, 1, 1)]
    [Arguments("a\U0001F600b", 2, 3, 3, 3, 3, 3)]
    [Arguments("a\U0001F600b", 2, 4, 3, 4, 3, 4)]
    [Arguments("a\U0001F469\u200d\U0001F4bbb", 2, 2, 1, 1, 3, 3)]
    [Arguments("a\U0001F469\u200d\U0001F4bbb", 3, 3, 3, 3, 3, 3)]
    [Arguments("a\U0001F469\u200d\U0001F4bbb", 4, 4, 4, 4, 4, 4)]
    [Arguments("a\U0001F469\u200d\U0001F4bbb", 5, 5, 4, 4, 6, 6)]
    [Arguments("a\U0001F469\u200d\U0001F4bbb", 2, 5, 3, 4, 3, 4)]
    public async Task ConstructorAndSelectMatchNativeRunEndpoints(string text, int first, int last, int backwardStart, int backwardEnd, int forwardStart, int forwardEnd)
    {
        foreach (var lowerDirection in new[] { LogicalDirection.Backward, LogicalDirection.Forward })
        {
            foreach (var upperDirection in new[] { LogicalDirection.Backward, LogicalDirection.Forward })
            {
                foreach (var reversed in new[] { false, true })
                {
                    await VerifySelection(
                        (text, first, last),
                        (lowerDirection, upperDirection, reversed),
                        (backwardStart, backwardEnd),
                        (forwardStart, forwardEnd));
                }
            }
        }
    }

    /// <summary>Verifies constructor and repeated selection for one endpoint combination.</summary>
    /// <param name="input">The text and raw offsets.</param>
    /// <param name="directions">The pointer gravities and argument order.</param>
    /// <param name="backward">The native backward offsets.</param>
    /// <param name="forward">The native forward offsets.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifySelection(
        (string Text, int First, int Last) input,
        (LogicalDirection Lower, LogicalDirection Upper, bool Reversed) directions,
        (int Start, int End) backward,
        (int Start, int End) forward)
    {
        const int RepeatedSelectionChanges = 2;
        var run = new Run(input.Text);
        _ = new FlowDocument(new Paragraph(run));
        var lower = run.ContentStart.GetPositionAtOffset(input.First, directions.Lower)!;
        var upper = run.ContentStart.GetPositionAtOffset(input.Last, directions.Upper)!;
        var position1 = directions.Reversed ? upper : lower;
        var position2 = directions.Reversed ? lower : upper;
        var collapseDirection = input.First == input.Last ? position1.LogicalDirection : directions.Lower;
        var expected = collapseDirection == LogicalDirection.Backward ? backward : forward;
        var range = new TextRange(position1, position2);
        await VerifyRange(run, range, expected.Start, expected.End, collapseDirection);
        var selected = new TextRange(run.ContentStart, run.ContentEnd);
        int changes = 0;
        selected.Changed += (_, _) => changes++;
        selected.Select(position1, position2);
        await VerifyRange(run, selected, expected.Start, expected.End, collapseDirection);
        await Assert.That(changes).IsEqualTo(1);
        selected.Select(position1, position2);
        await VerifyRange(run, selected, expected.Start, expected.End, collapseDirection);
        await Assert.That(changes).IsEqualTo(RepeatedSelectionChanges);
    }

    /// <summary>Checks every externally visible normalized endpoint property.</summary>
    /// <param name="run">The containing run.</param>
    /// <param name="range">The normalized range.</param>
    /// <param name="start">The expected start offset.</param>
    /// <param name="end">The expected end offset.</param>
    /// <param name="collapsedDirection">The gravity used when the range collapses.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyRange(Run run, TextRange range, int start, int end, LogicalDirection collapsedDirection)
    {
        await Assert.That(run.ContentStart.GetOffsetToPosition(range.Start)).IsEqualTo(start);
        await Assert.That(run.ContentStart.GetOffsetToPosition(range.End)).IsEqualTo(end);
        await Assert.That(range.Start.LogicalDirection).IsEqualTo(start == end ? collapsedDirection : LogicalDirection.Backward);
        await Assert.That(range.End.LogicalDirection).IsEqualTo(start == end ? collapsedDirection : LogicalDirection.Forward);
        await Assert.That(range.IsEmpty).IsEqualTo(start == end);
        await Assert.That(range.Text).IsEqualTo(run.Text.Substring(start, end - start));
    }
}
