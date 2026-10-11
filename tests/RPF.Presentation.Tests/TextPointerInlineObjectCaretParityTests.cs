// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Preserves native WPF caret navigation around nonmergeable inline boundaries.</summary>
public sealed class TextPointerInlineObjectCaretParityTests
{
    /// <summary>Checks every symbol offset with both original pointer gravities against native WPF.</summary>
    /// <param name="kind">The inline between the single-character runs.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("line-break")]
    [Arguments("occupied-container")]
    [Arguments("empty-container")]
    public async Task AllOffsetsMatchNativeInsertionAndNextPositions(string kind)
    {
        const int directionCount = 2;
        var occupied = kind == "occupied-container";
        var backward = ParseOffsets(occupied ? "2,2,2,3,3,3,8,8,8,9,9,9" : "2,2,2,3,3,3,7,7,8,8,8");
        var forward = ParseOffsets(occupied ? "2,2,2,3,3,3,8,8,8,9,9,9" : "2,2,2,3,3,7,7,7,8,8,8");
        var previous = ParseOffsets(occupied ? "-1,-1,-1,2,3,3,3,3,3,7,9,9" : "-1,-1,-1,2,3,3,3,3,6,8,8");
        var next = ParseOffsets(occupied ? "2,2,3,8,8,8,8,8,9,-1,-1,-1" : "2,2,3,7,7,7,7,8,-1,-1,-1");
        var rows = await CaptureOnDocumentThread(kind);
        await Assert.That(rows.Length).IsEqualTo(backward.Length * directionCount);
        for (var offset = 0; offset < backward.Length; offset++)
        {
            foreach (var direction in new[] { LogicalDirection.Forward, LogicalDirection.Backward })
            {
                var isInsertion = backward[offset] == offset && forward[offset] == offset;
                var expected = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{offset} {direction}: {isInsertion}; {backward[offset]} {direction}; {forward[offset]} {direction}; {previous[offset]}; {next[offset]}");
                var row = (offset * directionCount) + (direction == LogicalDirection.Forward ? 0 : 1);
                await Assert.That(rows[row]).IsEqualTo(expected);
            }
        }
    }

    /// <summary>Captures native-compatible document state on an STA thread without depending on test-runner apartment state.</summary>
    /// <param name="kind">The inline fixture.</param>
    /// <returns>The captured rows.</returns>
    private static Task<string[]> CaptureOnDocumentThread(string kind)
    {
        TaskCompletionSource<string[]> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Thread thread = new(() =>
        {
            try
            {
                completion.SetResult(Capture(kind));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }

    /// <summary>Records independent public API results at each structural symbol boundary.</summary>
    /// <param name="kind">The inline fixture.</param>
    /// <returns>The captured rows.</returns>
    private static string[] Capture(string kind)
    {
        Paragraph paragraph = new(new Run("A"));
        paragraph.Inlines.Add(kind switch
        {
            "line-break" => new LineBreak(),
            "occupied-container" => new InlineUIContainer(new Border()),
            _ => new InlineUIContainer(),
        });
        paragraph.Inlines.Add(new Run("B"));
        FlowDocument document = new(paragraph);
        _ = new RichTextBox(document);
        var root = document.ContentStart;
        var count = root.GetOffsetToPosition(document.ContentEnd);
        List<string> rows = [];
        for (var offset = 0; offset <= count; offset++)
        {
            foreach (var direction in new[] { LogicalDirection.Forward, LogicalDirection.Backward })
            {
                var pointer = root.GetPositionAtOffset(offset, direction)!;
                var backward = pointer.GetInsertionPosition(LogicalDirection.Backward);
                var forward = pointer.GetInsertionPosition(LogicalDirection.Forward);
                var previous = pointer.GetNextInsertionPosition(LogicalDirection.Backward);
                var next = pointer.GetNextInsertionPosition(LogicalDirection.Forward);
                var previousOffset = previous is null ? -1 : root.GetOffsetToPosition(previous);
                var nextOffset = next is null ? -1 : root.GetOffsetToPosition(next);
                var insertion = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{offset} {direction}: {pointer.IsAtInsertionPosition}; {root.GetOffsetToPosition(backward)} {backward.LogicalDirection}; ");
                var navigation = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{root.GetOffsetToPosition(forward)} {forward.LogicalDirection}; {previousOffset}; {nextOffset}");
                rows.Add(insertion + navigation);
            }
        }

        return [.. rows];
    }

    /// <summary>Reads the compact native oracle offset tables.</summary>
    /// <param name="offsets">The comma-separated native offsets.</param>
    /// <returns>The parsed offsets.</returns>
    private static int[] ParseOffsets(string offsets) =>
        Array.ConvertAll(offsets.Split(','), static value => int.Parse(value, CultureInfo.InvariantCulture));
}
