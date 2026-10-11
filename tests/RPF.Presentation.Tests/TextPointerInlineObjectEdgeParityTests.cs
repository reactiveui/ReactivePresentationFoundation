// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Preserves native insertion normalization at paragraph edges and neighboring inline objects.</summary>
[NotInParallel]
public sealed class TextPointerInlineObjectEdgeParityTests
{
    /// <summary>The nested inline fixture.</summary>
    private const string Nested = "nested";

    /// <summary>Checks all symbol positions for both pointer gravities against native WPF tables.</summary>
    /// <param name="fixture">The inline sequence, with L for a break and U for an occupied container.</param>
    /// <param name="backwardOffsets">The native backward insertion offsets.</param>
    /// <param name="insertionFlags">The native insertion-position flags.</param>
    /// <param name="forwardOffsets">The native forward insertion offsets.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("LA", "1,1,1,4,4,5,5,5", "01001100", "1,1,4,4,4,5,5,5")]
    [Arguments("AL", "2,2,2,3,3,3,6,6", "00110010", "2,2,2,3,3,6,6,6")]
    [Arguments("UA", "1,1,1,5,5,5,6,6,6", "010001100", "1,1,1,5,5,5,6,6,6")]
    [Arguments("AU", "2,2,2,3,3,3,7,7,7", "001100010", "2,2,2,3,3,3,7,7,7")]
    [Arguments("ALLB", "2,2,2,3,3,3,6,6,9,9,10,10,10", "0011001001100", "2,2,2,3,3,6,6,9,9,9,10,10,10")]
    [Arguments("AULB", "2,2,2,3,3,3,7,7,7,10,10,11,11,11", "00110001001100", "2,2,2,3,3,3,7,7,10,10,10,11,11,11")]
    [Arguments("ALUB", "2,2,2,3,3,3,6,6,10,10,10,11,11,11", "00110010001100", "2,2,2,3,3,6,6,6,10,10,10,11,11,11")]
    [Arguments("AUUB", "2,2,2,3,3,3,7,7,7,11,11,11,12,12,12", "001100010001100", "2,2,2,3,3,3,7,7,7,11,11,11,12,12,12")]
    [Arguments(Nested, "3,3,3,3,4,4,4,8,8,9,9,9,9", "0001100011000", "3,3,3,3,4,4,8,8,8,9,9,9,9")]
    [Arguments("ASB", "2,2,2,3,3,3,3,7,7,7,10,10,10", "0011010101100", "2,2,2,5,5,5,9,9,9,9,10,10,10")]
    [Arguments("ASLB", "2,2,2,3,3,3,3,7,7,7,11,11,12,12,12", "001101011001100", "2,2,2,5,5,5,8,8,8,11,11,11,12,12,12")]
    [Arguments("ALSB", "2,2,2,3,3,3,6,6,6,9,9,9,12,12,12", "001100110101100", "2,2,2,3,3,7,7,7,11,11,11,11,12,12,12")]
    public async Task EdgeOffsetsMatchNative(string fixture, string backwardOffsets, string insertionFlags, string forwardOffsets)
    {
        const int directionCount = 2;
        var backward = ParseOffsets(backwardOffsets);
        var forward = ParseOffsets(forwardOffsets);
        var rows = await CaptureOnDocumentThread(fixture);
        await Assert.That(rows.Length).IsEqualTo(backward.Length * directionCount);
        for (var offset = 0; offset < backward.Length; offset++)
        {
            foreach (var direction in new[] { LogicalDirection.Forward, LogicalDirection.Backward })
            {
                var isInsertion = insertionFlags[offset] == '1';
                var expected = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{offset} {direction}: {isInsertion}; {backward[offset]} {direction}; {forward[offset]} {direction}");
                var row = (offset * directionCount) + (direction == LogicalDirection.Forward ? 0 : 1);
                await Assert.That(rows[row]).IsEqualTo(expected);
            }
        }
    }

    /// <summary>Runs document capture in an STA apartment for compatibility with native WPF.</summary>
    /// <param name="fixture">The inline fixture.</param>
    /// <returns>The captured rows.</returns>
    private static Task<string[]> CaptureOnDocumentThread(string fixture)
    {
        TaskCompletionSource<string[]> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Thread thread = new(() =>
        {
            try
            {
                completion.SetResult(Capture(fixture));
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

    /// <summary>Captures the insertion APIs without arranging or attaching an editor.</summary>
    /// <param name="fixture">The inline fixture.</param>
    /// <returns>The captured rows.</returns>
    private static string[] Capture(string fixture)
    {
        var sequence = fixture == Nested ? "ALB" : fixture;
        Paragraph paragraph = new();
        Span span = new();
        var inlines = fixture == Nested ? span.Inlines : paragraph.Inlines;
        foreach (var symbol in sequence)
        {
            inlines.Add(symbol switch
            {
                'L' => new LineBreak(),
                'S' => new Span(new LineBreak()),
                'U' => new InlineUIContainer(new Button()),
                _ => new Run(symbol.ToString()),
            });
        }

        if (fixture == Nested)
        {
            paragraph.Inlines.Add(span);
        }

        FlowDocument document = new(paragraph);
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
                var prefix = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{offset} {direction}: {pointer.IsAtInsertionPosition}; {root.GetOffsetToPosition(backward)} {backward.LogicalDirection}; ");
                var suffix = string.Create(CultureInfo.InvariantCulture, $"{root.GetOffsetToPosition(forward)} {forward.LogicalDirection}");
                rows.Add(prefix + suffix);
            }
        }

        return [.. rows];
    }

    /// <summary>Reads a compact native offset table.</summary>
    /// <param name="offsets">The comma-separated offsets.</param>
    /// <returns>The parsed offsets.</returns>
    private static int[] ParseOffsets(string offsets) =>
        Array.ConvertAll(offsets.Split(','), static value => int.Parse(value, CultureInfo.InvariantCulture));
}
