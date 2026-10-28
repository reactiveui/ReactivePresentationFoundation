// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Preserves native WPF caret stops, which differ from extended grapheme boundaries.</summary>
public sealed class TextPointerUnicodeCaretParityTests
{
    /// <summary>Verifies every UTF-16 offset against native WPF insertion and traversal results.</summary>
    /// <param name="text">The native-probed run text.</param>
    /// <param name="expectedStops">Comma-separated legal UTF-16 insertion offsets, including the end.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("abc", "0,1,2,3")]
    [Arguments("a\u0301b", "0,2,3")]
    [Arguments("\0\u0301x", "0,1,2,3")]
    [Arguments("\r\n\u0301x", "0,2,3,4")]
    [Arguments("\u200d\u0301x", "0,1,2,3")]
    [Arguments("\u0378\u0301x", "0,1,2,3")]
    [Arguments("a\U0001F600b", "0,1,3,4")]
    [Arguments("a\U0001F469\u200d\U0001F4bbb", "0,1,3,4,6,7")]
    [Arguments("a\u2764\ufe0fb", "0,1,3,4")]
    [Arguments("a\U0001F1FA\U0001F1F8b", "0,1,3,5,6")]
    [Arguments("a\r\nb", "0,1,3,4")]
    [Arguments("a\U0001F44D\U0001F3FDb", "0,1,3,5,6")]
    [Arguments("\u0301a", "0,1,2")]
    [Arguments("a\u0301\u0327b", "0,3,4")]
    [Arguments("a\u093eB", "0,2,3")]
    [Arguments("a\u20ddB", "0,2,3")]
    [Arguments("\u0915\u094d\u0937", "0,2,3")]
    [Arguments("\u1100\u1161\u11a8", "0,1,2,3")]
    [Arguments("1\ufe0f\u20e3", "0,3")]
    [Arguments("a\u200db", "0,1,2,3")]
    [Arguments("a\u200cb", "0,1,2,3")]
    [Arguments("a\rb", "0,1,2,3")]
    [Arguments("a\nb", "0,1,2,3")]
    [Arguments("a\U000E0100b", "0,1,3,4")]
    [Arguments("a\ud800b", "0,1,2,3")]
    [Arguments("a\udc00b", "0,1,2,3")]
    [Arguments("\u0600a", "0,1,2")]
    [Arguments("\U0001F1FA\U0001F1F8\U0001F1E8", "0,2,4,6")]
    public async Task UnicodeOffsetsMatchNativeCaretStops(string text, string expectedStops)
    {
        Run run = new(text);
        _ = new FlowDocument(new Paragraph(run));
        var stops = Array.ConvertAll(expectedStops.Split(','), static stop => int.Parse(stop, CultureInfo.InvariantCulture));
        for (var offset = 0; offset <= text.Length; offset++)
        {
            await VerifyOffset(run, stops, offset);
        }
    }

    /// <summary>Verifies separate runs retain native formatting-boundary caret stops.</summary>
    /// <param name="firstText">The first run text.</param>
    /// <param name="secondText">The second run text.</param>
    /// <param name="backwardDistance">The native distance from the backward stop to the first run end.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("a", "\u0301b", 1)]
    [Arguments("\r", "\n", 1)]
    [Arguments("\ud83d", "\ude00", 1)]
    [Arguments("\u2764", "\ufe0f", 1)]
    [Arguments("\U0001F469", "\u200d\U0001F4bb", 2)]
    public async Task RunBoundariesMatchNativeCaretStops(string firstText, string secondText, int backwardDistance)
    {
        Run first = new(firstText);
        Run second = new(secondText);
        Paragraph paragraph = new(first);
        paragraph.Inlines.Add(second);
        _ = new FlowDocument(paragraph);
        await Assert.That(first.ContentEnd.IsAtInsertionPosition).IsTrue();
        await Assert.That(second.ContentStart.IsAtInsertionPosition).IsTrue();
        var next = first.ContentEnd.GetNextInsertionPosition(LogicalDirection.Forward)!;
        var previous = second.ContentStart.GetNextInsertionPosition(LogicalDirection.Backward)!;
        await Assert.That(next.GetOffsetToPosition(second.ContentStart)).IsEqualTo(-1);
        await Assert.That(previous.GetOffsetToPosition(first.ContentEnd)).IsEqualTo(backwardDistance);
    }

    /// <summary>Checks normalization and strict traversal for one raw text offset.</summary>
    /// <param name="run">The run containing the offset.</param>
    /// <param name="stops">The native legal insertion offsets.</param>
    /// <param name="offset">The UTF-16 offset to check.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyOffset(Run run, int[] stops, int offset)
    {
        var stopIndex = Array.BinarySearch(stops, offset);
        var followingIndex = stopIndex >= 0 ? stopIndex : ~stopIndex;
        var precedingIndex = stopIndex >= 0 ? stopIndex : followingIndex - 1;
        var pointer = run.ContentStart.GetPositionAtOffset(offset, LogicalDirection.Backward)!;
        var backward = pointer.GetInsertionPosition(LogicalDirection.Backward);
        var forward = pointer.GetInsertionPosition(LogicalDirection.Forward);
        await Assert.That(pointer.IsAtInsertionPosition).IsEqualTo(stopIndex >= 0);
        await Assert.That(run.ContentStart.GetOffsetToPosition(backward)).IsEqualTo(stops[precedingIndex]);
        await Assert.That(run.ContentStart.GetOffsetToPosition(forward)).IsEqualTo(stops[followingIndex]);
        await Assert.That(backward.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(forward.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        var previous = pointer.GetNextInsertionPosition(LogicalDirection.Backward);
        var next = pointer.GetNextInsertionPosition(LogicalDirection.Forward);
        if (offset == 0)
        {
            await Assert.That(previous).IsNull();
        }
        else
        {
            await Assert.That(run.ContentStart.GetOffsetToPosition(previous!)).IsEqualTo(stops[stopIndex >= 0 ? stopIndex - 1 : precedingIndex]);
        }

        if (offset == run.Text.Length)
        {
            await Assert.That(next).IsNull();
        }
        else
        {
            await Assert.That(run.ContentStart.GetOffsetToPosition(next!)).IsEqualTo(stops[stopIndex >= 0 ? stopIndex + 1 : followingIndex]);
        }
    }
}
