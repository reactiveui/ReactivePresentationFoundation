// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks collapsed range positions inside empty inlines against native WPF.</summary>
[NotInParallel]
public sealed class TextRangeEmptySpanEndpointParityTests
{
    /// <summary>Native WPF preserves the first pointer inside an empty formatting element.</summary>
    /// <param name="layout">The empty inline layout.</param>
    /// <param name="direction">The first pointer's gravity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("span", LogicalDirection.Backward)]
    [Arguments("span", LogicalDirection.Forward)]
    [Arguments("bold", LogicalDirection.Backward)]
    [Arguments("bold", LogicalDirection.Forward)]
    [Arguments("nested", LogicalDirection.Backward)]
    [Arguments("nested", LogicalDirection.Forward)]
    [Arguments("empty-run", LogicalDirection.Backward)]
    [Arguments("empty-run", LogicalDirection.Forward)]
    public async Task CollapsedRangeRetainsEmptyInlinePointer(string layout, LogicalDirection direction)
    {
        var observations = await OnSta(() =>
        {
            var paragraph = new Paragraph(new Run("A"));
            var empty = layout switch
            {
                "span" => (Inline)new Span(),
                "bold" => new Bold(),
                "nested" => new Span(),
                "empty-run" => new Run(string.Empty),
                _ => throw new ArgumentOutOfRangeException(nameof(layout)),
            };
            paragraph.Inlines.Add(layout == "nested" ? new Span(empty) : empty);
            paragraph.Inlines.Add(new Run("B"));
            var document = new FlowDocument(paragraph);
            var pointer = empty.ContentStart.GetPositionAtOffset(0, direction)!;
            var other = empty.ContentStart.GetPositionAtOffset(0, direction == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward)!;
            var constructed = new TextRange(pointer, other);
            var selected = new TextRange(document.ContentStart, document.ContentEnd);
            selected.Select(pointer, other);
            return ((bool IsEmpty, string Text, bool StartRetained, bool EndRetained, LogicalDirection Direction)[])
                [Capture(constructed, pointer), Capture(selected, pointer)];
        });

        foreach (var observation in observations)
        {
            await Assert.That(observation.IsEmpty).IsTrue();
            await Assert.That(observation.Text).IsEqualTo(string.Empty);
            await Assert.That(observation.StartRetained).IsTrue();
            await Assert.That(observation.EndRetained).IsTrue();
            await Assert.That(observation.Direction).IsEqualTo(direction);
        }
    }

    /// <summary>Captures range state while on the document thread.</summary>
    /// <param name="range">The range to inspect.</param>
    /// <param name="pointer">The supplied first pointer.</param>
    /// <returns>The observed state.</returns>
    private static (bool IsEmpty, string Text, bool StartRetained, bool EndRetained, LogicalDirection Direction) Capture(TextRange range, TextPointer pointer) =>
        (range.IsEmpty, range.Text, ReferenceEquals(range.Start, pointer), ReferenceEquals(range.End, pointer), range.Start.LogicalDirection);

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
