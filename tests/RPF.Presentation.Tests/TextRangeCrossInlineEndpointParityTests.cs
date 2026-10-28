// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks cross-inline endpoint normalization against native WPF on .NET 10 and .NET 11.</summary>
[NotInParallel]
public sealed class TextRangeCrossInlineEndpointParityTests
{
    /// <summary>Native WPF snapshots for every same-paragraph cross-inline raw endpoint pair.</summary>
    private static readonly (string Layout, int First, int Last, string Backward, string Forward)[] NativeCases =
    [
        ("runs", 2, 2, "2|2|", "2|2|"),
        ("runs", 2, 3, "2|3|A", "2|3|A"),
        ("runs", 2, 4, "2|3|A", "2|3|A"),
        ("runs", 2, 5, "2|3|A", "2|3|A"),
        ("runs", 2, 6, "2|6|AB", "2|6|AB"),
        ("runs", 2, 7, "2|6|AB", "2|6|AB"),
        ("runs", 3, 3, "3|3|", "5|5|"),
        ("runs", 3, 4, "3|3|", "5|5|"),
        ("runs", 3, 5, "3|3|", "5|5|"),
        ("runs", 3, 6, "5|6|B", "5|6|B"),
        ("runs", 3, 7, "5|6|B", "5|6|B"),
        ("runs", 4, 4, "3|3|", "5|5|"),
        ("runs", 4, 5, "3|3|", "5|5|"),
        ("runs", 4, 6, "5|6|B", "5|6|B"),
        ("runs", 4, 7, "5|6|B", "5|6|B"),
        ("runs", 5, 5, "3|3|", "5|5|"),
        ("runs", 5, 6, "5|6|B", "5|6|B"),
        ("runs", 5, 7, "5|6|B", "5|6|B"),
        ("runs", 6, 6, "6|6|", "6|6|"),
        ("runs", 6, 7, "6|6|", "6|6|"),
        ("runs", 7, 7, "6|6|", "6|6|"),
        ("linebreak", 2, 2, "2|2|", "2|2|"),
        ("linebreak", 2, 3, "2|3|A", "2|3|A"),
        ("linebreak", 2, 4, "2|3|A", "2|3|A"),
        ("linebreak", 2, 5, "2|3|A", "2|3|A"),
        ("linebreak", 2, 6, "2|7|A\r\n", "2|7|A\r\n"),
        ("linebreak", 2, 7, "2|7|A\r\n", "2|7|A\r\n"),
        ("linebreak", 2, 8, "2|8|A\r\nB", "2|8|A\r\nB"),
        ("linebreak", 2, 9, "2|8|A\r\nB", "2|8|A\r\nB"),
        ("linebreak", 3, 3, "3|3|", "3|3|"),
        ("linebreak", 3, 4, "3|3|", "3|3|"),
        ("linebreak", 3, 5, "3|3|", "3|3|"),
        ("linebreak", 3, 6, "3|7|\r\n", "3|7|\r\n"),
        ("linebreak", 3, 7, "3|7|\r\n", "3|7|\r\n"),
        ("linebreak", 3, 8, "3|8|\r\nB", "3|8|\r\nB"),
        ("linebreak", 3, 9, "3|8|\r\nB", "3|8|\r\nB"),
        ("linebreak", 4, 4, "3|3|", "3|3|"),
        ("linebreak", 4, 5, "3|3|", "3|3|"),
        ("linebreak", 4, 6, "3|7|\r\n", "3|7|\r\n"),
        ("linebreak", 4, 7, "3|7|\r\n", "3|7|\r\n"),
        ("linebreak", 4, 8, "3|8|\r\nB", "3|8|\r\nB"),
        ("linebreak", 4, 9, "3|8|\r\nB", "3|8|\r\nB"),
        ("linebreak", 5, 5, "3|3|", "7|7|"),
        ("linebreak", 5, 6, "7|7|", "7|7|"),
        ("linebreak", 5, 7, "7|7|", "7|7|"),
        ("linebreak", 5, 8, "7|8|B", "7|8|B"),
        ("linebreak", 5, 9, "7|8|B", "7|8|B"),
        ("linebreak", 6, 6, "7|7|", "7|7|"),
        ("linebreak", 6, 7, "7|7|", "7|7|"),
        ("linebreak", 6, 8, "7|8|B", "7|8|B"),
        ("linebreak", 6, 9, "7|8|B", "7|8|B"),
        ("linebreak", 7, 7, "7|7|", "7|7|"),
        ("linebreak", 7, 8, "7|8|B", "7|8|B"),
        ("linebreak", 7, 9, "7|8|B", "7|8|B"),
        ("linebreak", 8, 8, "8|8|", "8|8|"),
        ("linebreak", 8, 9, "8|8|", "8|8|"),
        ("linebreak", 9, 9, "8|8|", "8|8|"),
        ("ui", 2, 2, "2|2|", "2|2|"),
        ("ui", 2, 3, "2|3|A", "2|3|A"),
        ("ui", 2, 4, "2|3|A", "2|3|A"),
        ("ui", 2, 5, "2|3|A", "2|3|A"),
        ("ui", 2, 6, "2|8|A ", "2|8|A "),
        ("ui", 2, 7, "2|8|A ", "2|8|A "),
        ("ui", 2, 8, "2|8|A ", "2|8|A "),
        ("ui", 2, 9, "2|9|A B", "2|9|A B"),
        ("ui", 2, 10, "2|9|A B", "2|9|A B"),
        ("ui", 3, 3, "3|3|", "3|3|"),
        ("ui", 3, 4, "3|3|", "3|3|"),
        ("ui", 3, 5, "3|3|", "3|3|"),
        ("ui", 3, 6, "3|8| ", "3|8| "),
        ("ui", 3, 7, "3|8| ", "3|8| "),
        ("ui", 3, 8, "3|8| ", "3|8| "),
        ("ui", 3, 9, "3|9| B", "3|9| B"),
        ("ui", 3, 10, "3|9| B", "3|9| B"),
        ("ui", 4, 4, "3|3|", "3|3|"),
        ("ui", 4, 5, "3|3|", "3|3|"),
        ("ui", 4, 6, "3|8| ", "3|8| "),
        ("ui", 4, 7, "3|8| ", "3|8| "),
        ("ui", 4, 8, "3|8| ", "3|8| "),
        ("ui", 4, 9, "3|9| B", "3|9| B"),
        ("ui", 4, 10, "3|9| B", "3|9| B"),
        ("ui", 5, 5, "3|3|", "3|3|"),
        ("ui", 5, 6, "3|8| ", "3|8| "),
        ("ui", 5, 7, "3|8| ", "3|8| "),
        ("ui", 5, 8, "3|8| ", "3|8| "),
        ("ui", 5, 9, "3|9| B", "3|9| B"),
        ("ui", 5, 10, "3|9| B", "3|9| B"),
        ("ui", 6, 6, "8|8|", "8|8|"),
        ("ui", 6, 7, "8|8|", "8|8|"),
        ("ui", 6, 8, "8|8|", "8|8|"),
        ("ui", 6, 9, "8|9|B", "8|9|B"),
        ("ui", 6, 10, "8|9|B", "8|9|B"),
        ("ui", 7, 7, "8|8|", "8|8|"),
        ("ui", 7, 8, "8|8|", "8|8|"),
        ("ui", 7, 9, "8|9|B", "8|9|B"),
        ("ui", 7, 10, "8|9|B", "8|9|B"),
        ("ui", 8, 8, "8|8|", "8|8|"),
        ("ui", 8, 9, "8|9|B", "8|9|B"),
        ("ui", 8, 10, "8|9|B", "8|9|B"),
        ("ui", 9, 9, "9|9|", "9|9|"),
        ("ui", 9, 10, "9|9|", "9|9|"),
        ("ui", 10, 10, "9|9|", "9|9|"),
        ("empty-ui", 2, 2, "2|2|", "2|2|"),
        ("empty-ui", 2, 3, "2|3|A", "2|3|A"),
        ("empty-ui", 2, 4, "2|3|A", "2|3|A"),
        ("empty-ui", 2, 5, "2|3|A", "2|3|A"),
        ("empty-ui", 2, 6, "2|7|A", "2|7|A"),
        ("empty-ui", 2, 7, "2|7|A", "2|7|A"),
        ("empty-ui", 2, 8, "2|8|AB", "2|8|AB"),
        ("empty-ui", 2, 9, "2|8|AB", "2|8|AB"),
        ("empty-ui", 3, 3, "3|3|", "3|3|"),
        ("empty-ui", 3, 4, "3|3|", "3|3|"),
        ("empty-ui", 3, 5, "3|3|", "3|3|"),
        ("empty-ui", 3, 6, "3|7|", "3|7|"),
        ("empty-ui", 3, 7, "3|7|", "3|7|"),
        ("empty-ui", 3, 8, "3|8|B", "3|8|B"),
        ("empty-ui", 3, 9, "3|8|B", "3|8|B"),
        ("empty-ui", 4, 4, "3|3|", "3|3|"),
        ("empty-ui", 4, 5, "3|3|", "3|3|"),
        ("empty-ui", 4, 6, "3|7|", "3|7|"),
        ("empty-ui", 4, 7, "3|7|", "3|7|"),
        ("empty-ui", 4, 8, "3|8|B", "3|8|B"),
        ("empty-ui", 4, 9, "3|8|B", "3|8|B"),
        ("empty-ui", 5, 5, "3|3|", "7|7|"),
        ("empty-ui", 5, 6, "7|7|", "7|7|"),
        ("empty-ui", 5, 7, "7|7|", "7|7|"),
        ("empty-ui", 5, 8, "7|8|B", "7|8|B"),
        ("empty-ui", 5, 9, "7|8|B", "7|8|B"),
        ("empty-ui", 6, 6, "7|7|", "7|7|"),
        ("empty-ui", 6, 7, "7|7|", "7|7|"),
        ("empty-ui", 6, 8, "7|8|B", "7|8|B"),
        ("empty-ui", 6, 9, "7|8|B", "7|8|B"),
        ("empty-ui", 7, 7, "7|7|", "7|7|"),
        ("empty-ui", 7, 8, "7|8|B", "7|8|B"),
        ("empty-ui", 7, 9, "7|8|B", "7|8|B"),
        ("empty-ui", 8, 8, "8|8|", "8|8|"),
        ("empty-ui", 8, 9, "8|8|", "8|8|"),
        ("empty-ui", 9, 9, "8|8|", "8|8|"),
    ];

    /// <summary>Supplies the native endpoint and text observations.</summary>
    /// <returns>The native comparison cases.</returns>
    public static IEnumerable<(string Layout, int First, int Last, string Backward, string Forward)> Cases() => NativeCases;

    /// <summary>Checks all positions between the first and last run content boundaries in one paragraph.</summary>
    /// <param name="layout">The native inline arrangement.</param>
    /// <param name="first">The lower raw document offset.</param>
    /// <param name="last">The upper raw document offset.</param>
    /// <param name="backward">The native start, end and text for backward lower gravity.</param>
    /// <param name="forward">The native start, end and text for forward lower gravity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task ConstructorAndSelectMatchNativeCrossInlineEndpoints(string layout, int first, int last, string backward, string forward)
    {
        var results = await OnSta(() =>
        {
            var paragraph = new Paragraph(new Run("A"));
            if (layout != "runs")
            {
                paragraph.Inlines.Add(layout switch
                {
                    "linebreak" => new LineBreak(),
                    "ui" => new InlineUIContainer(new Button()),
                    "empty-ui" => new InlineUIContainer(),
                    _ => throw new ArgumentOutOfRangeException(nameof(layout)),
                });
            }

            paragraph.Inlines.Add(new Run("B"));
            var document = new FlowDocument(paragraph);
            var root = document.ContentStart;
            var observations = new List<(string Expected, LogicalDirection Gravity, RangeState Actual)>();
            foreach (var lowerDirection in new[] { LogicalDirection.Backward, LogicalDirection.Forward })
            {
                foreach (var upperDirection in new[] { LogicalDirection.Backward, LogicalDirection.Forward })
                {
                    foreach (bool reversed in new[] { false, true })
                    {
                        var lower = root.GetPositionAtOffset(first, lowerDirection)!;
                        var upper = root.GetPositionAtOffset(last, upperDirection)!;
                        var position1 = reversed ? upper : lower;
                        var position2 = reversed ? lower : upper;
                        var gravity = first == last ? position1.LogicalDirection : lowerDirection;
                        var expected = gravity == LogicalDirection.Backward ? backward : forward;
                        var range = new TextRange(position1, position2);
                        observations.Add((expected, gravity, Capture(root, range)));
                        var selected = new TextRange(root, document.ContentEnd);
                        selected.Select(position1, position2);
                        observations.Add((expected, gravity, Capture(root, selected)));
                        selected.Select(position1, position2);
                        observations.Add((expected, gravity, Capture(root, selected)));
                    }
                }
            }

            return observations;
        });

        foreach (var result in results)
        {
            const int ExpectedFieldCount = 3;
            string[] expected = result.Expected.Split('|', ExpectedFieldCount);
            int start = int.Parse(expected[0], CultureInfo.InvariantCulture);
            int end = int.Parse(expected[1], CultureInfo.InvariantCulture);
            await Assert.That(result.Actual.Start).IsEqualTo(start);
            await Assert.That(result.Actual.End).IsEqualTo(end);
            await Assert.That(result.Actual.Empty).IsEqualTo(start == end);
            await Assert.That(result.Actual.Text).IsEqualTo(expected[2]);
            await Assert.That(result.Actual.StartGravity).IsEqualTo(start == end ? result.Gravity : LogicalDirection.Backward);
            await Assert.That(result.Actual.EndGravity).IsEqualTo(start == end ? result.Gravity : LogicalDirection.Forward);
        }
    }

    /// <summary>Collapsed legal pointers retain their identity, while formatting edges normalize directionally.</summary>
    /// <param name="offset">The raw document position.</param>
    /// <param name="direction">The pointer gravity.</param>
    /// <param name="expectedOffset">The normalized native position.</param>
    /// <param name="retained">Whether native WPF retains the input pointer instance.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(3, LogicalDirection.Backward, 3, true)]
    [Arguments(3, LogicalDirection.Forward, 3, true)]
    [Arguments(4, LogicalDirection.Backward, 4, true)]
    [Arguments(4, LogicalDirection.Forward, 6, false)]
    [Arguments(6, LogicalDirection.Backward, 4, false)]
    [Arguments(6, LogicalDirection.Forward, 6, true)]
    [Arguments(7, LogicalDirection.Backward, 7, true)]
    [Arguments(7, LogicalDirection.Forward, 7, true)]
    public async Task CollapsedPointerIdentityMatchesNative(int offset, LogicalDirection direction, int expectedOffset, bool retained)
    {
        var results = await OnSta(() =>
        {
            var paragraph = new Paragraph(new Run("AB"));
            paragraph.Inlines.Add(new Run("CD"));
            var document = new FlowDocument(paragraph);
            var root = document.ContentStart;
            var pointer = root.GetPositionAtOffset(offset, direction)!;
            var constructed = new TextRange(pointer, pointer);
            var selected = new TextRange(root, document.ContentEnd);
            selected.Select(pointer, pointer);
            var observations = new List<(RangeState State, bool StartRetained, bool EndRetained, bool SharedEndpoint)>();
            foreach (var range in new[] { constructed, selected })
            {
                observations.Add((
                    Capture(root, range),
                    ReferenceEquals(range.Start, pointer),
                    ReferenceEquals(range.End, pointer),
                    ReferenceEquals(range.Start, range.End)));
            }

            return observations;
        });

        foreach (var result in results)
        {
            await Assert.That(result.State.Start).IsEqualTo(expectedOffset);
            await Assert.That(result.State.End).IsEqualTo(expectedOffset);
            await Assert.That(result.State.StartGravity).IsEqualTo(direction);
            await Assert.That(result.State.EndGravity).IsEqualTo(direction);
            await Assert.That(result.State.Empty).IsTrue();
            await Assert.That(result.State.Text).IsEqualTo(string.Empty);
            await Assert.That(result.StartRetained).IsEqualTo(retained);
            await Assert.That(result.EndRetained).IsEqualTo(retained);
            await Assert.That(result.SharedEndpoint).IsTrue();
        }
    }

    /// <summary>Captures the observable normalized range state while on its document thread.</summary>
    /// <param name="root">The document origin.</param>
    /// <param name="range">The range being observed.</param>
    /// <returns>The endpoint, gravity, emptiness and text snapshot.</returns>
    private static RangeState Capture(TextPointer root, TextRange range) =>
        new(
            root.GetOffsetToPosition(range.Start),
            root.GetOffsetToPosition(range.End),
            range.Start.LogicalDirection,
            range.End.LogicalDirection,
            range.IsEmpty,
            range.Text);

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

    /// <summary>The native-comparable observable state of a text range.</summary>
    /// <param name="Start">The start offset.</param>
    /// <param name="End">The end offset.</param>
    /// <param name="StartGravity">The start gravity.</param>
    /// <param name="EndGravity">The end gravity.</param>
    /// <param name="Empty">Whether the normalized range is empty.</param>
    /// <param name="Text">The projected text.</param>
    private sealed record RangeState(int Start, int End, LogicalDirection StartGravity, LogicalDirection EndGravity, bool Empty, string Text);
}
