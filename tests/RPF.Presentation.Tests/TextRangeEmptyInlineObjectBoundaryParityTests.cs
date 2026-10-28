// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks insertion and range boundaries around empty inlines and objects against native WPF.</summary>
[NotInParallel]
public sealed class TextRangeEmptyInlineObjectBoundaryParityTests
{
    /// <summary>Checks native pointer and range boundaries for all positions in each inline layout.</summary>
    /// <param name="layout">The inline layout.</param>
    /// <param name="forward">Native forward insertion offsets, starting at paragraph ContentStart.</param>
    /// <param name="backward">Native backward insertion offsets, starting at paragraph ContentStart.</param>
    /// <param name="text">The whole paragraph text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("leading", "2,2,2,6,6,6,7,8,8", "2,2,2,2,6,6,7,8,8", "\r\ncd")]
    [Arguments("nested", "5,5,5,5,5,8,8,8,9,10,10", "3,3,3,3,3,3,8,8,9,10,10", "\r\ncd")]
    [Arguments("span-text", "3,3,3,4,7,7,7,10,10,10,11,12,12", "3,3,3,4,5,5,5,5,10,10,11,12,12", "ab\r\ncd")]
    [Arguments("trailing", "2,2,3,4,4,8,8,8,8", "2,2,3,4,4,4,8,8,8", "ab\r\n")]
    [Arguments("object", "2,2,2,2,7,7,7,8,9,9", "2,2,2,2,7,7,7,8,9,9", " cd")]
    [Arguments("double", "2,2,2,5,5,8,8,8,9,10,10", "2,2,2,2,5,5,8,8,9,10,10", "\r\n\r\ncd")]
    [Arguments("text", "4,4,4,4,5,6,6", "2,2,2,2,5,6,6", "cd")]
    [Arguments("plain-break", "1,4,4,4,5,6,6", "1,1,4,4,5,6,6", "\r\ncd")]
    public async Task InsertionAndRangeBoundariesMatchNative(string layout, string forward, string backward, string text)
    {
        var observations = await OnSta(() => Capture(layout));
        var forwardOffsets = Array.ConvertAll(forward.Split(','), int.Parse);
        var backwardOffsets = Array.ConvertAll(backward.Split(','), int.Parse);
        await Assert.That(observations.Text).IsEqualTo(text);
        await Assert.That(observations.Rows.Length).IsEqualTo(forwardOffsets.Length);
        for (var index = 0; index < observations.Rows.Length; index++)
        {
            var row = observations.Rows[index];
            await Assert.That(row.Forward).IsEqualTo(forwardOffsets[index]);
            await Assert.That(row.Backward).IsEqualTo(backwardOffsets[index]);
            if (index < observations.Rows.Length - 1)
            {
                await Assert.That(row.ConstructedStart).IsEqualTo(forwardOffsets[index]);
                await Assert.That(row.SelectedStart).IsEqualTo(forwardOffsets[index]);
            }

            if (index > 0)
            {
                await Assert.That(row.ConstructedEnd).IsEqualTo(backwardOffsets[index]);
                await Assert.That(row.SelectedEnd).IsEqualTo(backwardOffsets[index]);
            }
        }
    }

    /// <summary>Builds the paragraph and observes both pointer gravities and argument orders.</summary>
    /// <param name="layout">The inline layout.</param>
    /// <returns>The native-comparable observations.</returns>
    private static (string Text, (int Forward, int Backward, int ConstructedStart, int SelectedStart, int ConstructedEnd, int SelectedEnd)[] Rows) Capture(string layout)
    {
        var paragraph = new Paragraph();
        Inline[] inlines = layout switch
        {
            "leading" => [new Run(string.Empty), new LineBreak(), new Run("cd")],
            "nested" => [new Span(new Run(string.Empty)), new LineBreak(), new Run("cd")],
            "span-text" => [new Span(new Run("ab")), new LineBreak(), new Run("cd")],
            "trailing" => [new Run("ab"), new LineBreak(), new Run(string.Empty)],
            "object" => [new Run(string.Empty), new InlineUIContainer(new Button()), new Run("cd")],
            "double" => [new Run(string.Empty), new LineBreak(), new LineBreak(), new Run("cd")],
            "text" => [new Run(string.Empty), new Run("cd")],
            "plain-break" => [new LineBreak(), new Run("cd")],
            _ => throw new ArgumentOutOfRangeException(nameof(layout)),
        };
        foreach (var inline in inlines)
        {
            paragraph.Inlines.Add(inline);
        }

        var document = new FlowDocument(paragraph);
        var root = document.ContentStart;
        var rows = new List<(int, int, int, int, int, int)>();
        var first = root.GetOffsetToPosition(paragraph.ContentStart);
        var last = root.GetOffsetToPosition(paragraph.ContentEnd);
        for (var offset = first; offset <= last; offset++)
        {
            var forward = root.GetPositionAtOffset(offset, LogicalDirection.Forward)!;
            var backward = root.GetPositionAtOffset(offset, LogicalDirection.Backward)!;
            var from = new TextRange(forward, paragraph.ContentEnd);
            var to = new TextRange(backward, paragraph.ContentStart);
            var selectedFrom = new TextRange(document.ContentStart, document.ContentEnd);
            selectedFrom.Select(paragraph.ContentEnd, backward);
            var selectedTo = new TextRange(document.ContentStart, document.ContentEnd);
            selectedTo.Select(paragraph.ContentStart, forward);
            rows.Add((root.GetOffsetToPosition(forward.GetInsertionPosition(LogicalDirection.Forward)),
                root.GetOffsetToPosition(backward.GetInsertionPosition(LogicalDirection.Backward)),
                root.GetOffsetToPosition(from.Start), root.GetOffsetToPosition(selectedFrom.Start),
                root.GetOffsetToPosition(to.End), root.GetOffsetToPosition(selectedTo.End)));
        }

        return (new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text, [.. rows]);
    }

    /// <summary>Runs document operations on an STA thread when available.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The operation to execute.</param>
    /// <returns>The operation result.</returns>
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
