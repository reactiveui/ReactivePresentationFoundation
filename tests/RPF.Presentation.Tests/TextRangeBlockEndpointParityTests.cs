// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks block boundary range normalization against native WPF on .NET 10 and .NET 11.</summary>
[NotInParallel]
public sealed class TextRangeBlockEndpointParityTests
{
    /// <summary>Native snapshots, extended from the paragraph terminator matrix to empty sections.</summary>
    private static readonly (string Layout, int First, int Last, string Backward, string Forward)[] NativeCases =
    [
        ("single", 0, 5, "2|5|Backward|Forward|False|A\r\n", "2|5|Backward|Forward|False|A\r\n"),
        ("single", 0, 0, "2|2|Backward|Backward|True|", "2|2|Forward|Forward|True|"),
        ("single", 0, 1, "2|2|Backward|Backward|True|", "2|2|Forward|Forward|True|"),
        ("single", 1, 1, "2|2|Backward|Backward|True|", "2|2|Forward|Forward|True|"),
        ("single", 1, 4, "2|3|Backward|Forward|False|A", "2|3|Backward|Forward|False|A"),
        ("single", 1, 5, "2|5|Backward|Forward|False|A\r\n", "2|5|Backward|Forward|False|A\r\n"),
        ("single", 4, 4, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("single", 4, 5, "3|5|Backward|Forward|False|\r\n", "3|5|Backward|Forward|False|\r\n"),
        ("single", 5, 5, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("two", 0, 10, "2|10|Backward|Forward|False|A\r\nB\r\n", "2|10|Backward|Forward|False|A\r\nB\r\n"),
        ("two", 0, 0, "2|2|Backward|Backward|True|", "2|2|Forward|Forward|True|"),
        ("two", 0, 1, "2|2|Backward|Backward|True|", "2|2|Forward|Forward|True|"),
        ("two", 1, 1, "2|2|Backward|Backward|True|", "2|2|Forward|Forward|True|"),
        ("two", 1, 4, "2|3|Backward|Forward|False|A", "2|3|Backward|Forward|False|A"),
        ("two", 1, 10, "2|10|Backward|Forward|False|A\r\nB\r\n", "2|10|Backward|Forward|False|A\r\nB\r\n"),
        ("two", 4, 4, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("two", 4, 5, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("two", 4, 10, "3|10|Backward|Forward|False|\r\nB\r\n", "3|10|Backward|Forward|False|\r\nB\r\n"),
        ("two", 5, 5, "3|3|Backward|Backward|True|", "7|7|Forward|Forward|True|"),
        ("two", 5, 6, "7|7|Backward|Backward|True|", "7|7|Forward|Forward|True|"),
        ("two", 5, 10, "7|10|Backward|Forward|False|B\r\n", "7|10|Backward|Forward|False|B\r\n"),
        ("two", 6, 6, "7|7|Backward|Backward|True|", "7|7|Forward|Forward|True|"),
        ("two", 6, 9, "7|8|Backward|Forward|False|B", "7|8|Backward|Forward|False|B"),
        ("two", 6, 10, "7|10|Backward|Forward|False|B\r\n", "7|10|Backward|Forward|False|B\r\n"),
        ("two", 9, 9, "8|8|Backward|Backward|True|", "8|8|Forward|Forward|True|"),
        ("two", 9, 10, "8|10|Backward|Forward|False|\r\n", "8|10|Backward|Forward|False|\r\n"),
        ("two", 10, 10, "8|8|Backward|Backward|True|", "8|8|Forward|Forward|True|"),
        ("section-single", 0, 7, "3|7|Backward|Forward|False|A\r\n", "3|7|Backward|Forward|False|A\r\n"),
        ("section-single", 0, 0, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("section-single", 0, 1, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("section-single", 1, 1, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("section-single", 1, 2, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("section-single", 1, 7, "3|7|Backward|Forward|False|A\r\n", "3|7|Backward|Forward|False|A\r\n"),
        ("section-single", 2, 2, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("section-single", 2, 5, "3|4|Backward|Forward|False|A", "3|4|Backward|Forward|False|A"),
        ("section-single", 2, 7, "3|7|Backward|Forward|False|A\r\n", "3|7|Backward|Forward|False|A\r\n"),
        ("section-single", 5, 5, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("section-single", 5, 6, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("section-single", 5, 7, "4|7|Backward|Forward|False|\r\n", "4|7|Backward|Forward|False|\r\n"),
        ("section-single", 6, 6, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("section-single", 6, 7, "4|7|Backward|Forward|False|\r\n", "4|7|Backward|Forward|False|\r\n"),
        ("section-single", 7, 7, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("section-two", 0, 12, "3|12|Backward|Forward|False|A\r\nB\r\n", "3|12|Backward|Forward|False|A\r\nB\r\n"),
        ("section-two", 0, 0, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("section-two", 0, 1, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("section-two", 1, 1, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("section-two", 1, 2, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("section-two", 1, 12, "3|12|Backward|Forward|False|A\r\nB\r\n", "3|12|Backward|Forward|False|A\r\nB\r\n"),
        ("section-two", 2, 2, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("section-two", 2, 5, "3|4|Backward|Forward|False|A", "3|4|Backward|Forward|False|A"),
        ("section-two", 2, 12, "3|12|Backward|Forward|False|A\r\nB\r\n", "3|12|Backward|Forward|False|A\r\nB\r\n"),
        ("section-two", 5, 5, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("section-two", 5, 6, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("section-two", 5, 12, "4|12|Backward|Forward|False|\r\nB\r\n", "4|12|Backward|Forward|False|\r\nB\r\n"),
        ("section-two", 6, 6, "4|4|Backward|Backward|True|", "8|8|Forward|Forward|True|"),
        ("section-two", 6, 7, "8|8|Backward|Backward|True|", "8|8|Forward|Forward|True|"),
        ("section-two", 6, 12, "8|12|Backward|Forward|False|B\r\n", "8|12|Backward|Forward|False|B\r\n"),
        ("section-two", 7, 7, "8|8|Backward|Backward|True|", "8|8|Forward|Forward|True|"),
        ("section-two", 7, 10, "8|9|Backward|Forward|False|B", "8|9|Backward|Forward|False|B"),
        ("section-two", 7, 12, "8|12|Backward|Forward|False|B\r\n", "8|12|Backward|Forward|False|B\r\n"),
        ("section-two", 10, 10, "9|9|Backward|Backward|True|", "9|9|Forward|Forward|True|"),
        ("section-two", 10, 11, "9|9|Backward|Backward|True|", "9|9|Forward|Forward|True|"),
        ("section-two", 10, 12, "9|12|Backward|Forward|False|\r\n", "9|12|Backward|Forward|False|\r\n"),
        ("section-two", 11, 11, "9|9|Backward|Backward|True|", "9|9|Forward|Forward|True|"),
        ("section-two", 11, 12, "9|12|Backward|Forward|False|\r\n", "9|12|Backward|Forward|False|\r\n"),
        ("section-two", 12, 12, "9|9|Backward|Backward|True|", "9|9|Forward|Forward|True|"),
        ("adjacent-sections", 0, 14, "3|14|Backward|Forward|False|A\r\nB\r\n", "3|14|Backward|Forward|False|A\r\nB\r\n"),
        ("adjacent-sections", 0, 0, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("adjacent-sections", 0, 1, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("adjacent-sections", 1, 1, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("adjacent-sections", 1, 2, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("adjacent-sections", 1, 14, "3|14|Backward|Forward|False|A\r\nB\r\n", "3|14|Backward|Forward|False|A\r\nB\r\n"),
        ("adjacent-sections", 2, 2, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("adjacent-sections", 2, 5, "3|4|Backward|Forward|False|A", "3|4|Backward|Forward|False|A"),
        ("adjacent-sections", 2, 14, "3|14|Backward|Forward|False|A\r\nB\r\n", "3|14|Backward|Forward|False|A\r\nB\r\n"),
        ("adjacent-sections", 5, 5, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("adjacent-sections", 5, 6, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("adjacent-sections", 5, 14, "4|14|Backward|Forward|False|\r\nB\r\n", "4|14|Backward|Forward|False|\r\nB\r\n"),
        ("adjacent-sections", 6, 6, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("adjacent-sections", 6, 7, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("adjacent-sections", 6, 14, "4|14|Backward|Forward|False|\r\nB\r\n", "4|14|Backward|Forward|False|\r\nB\r\n"),
        ("adjacent-sections", 7, 7, "4|4|Backward|Backward|True|", "10|10|Forward|Forward|True|"),
        ("adjacent-sections", 7, 8, "10|10|Backward|Backward|True|", "10|10|Forward|Forward|True|"),
        ("adjacent-sections", 7, 14, "10|14|Backward|Forward|False|B\r\n", "10|14|Backward|Forward|False|B\r\n"),
        ("adjacent-sections", 8, 8, "10|10|Backward|Backward|True|", "10|10|Forward|Forward|True|"),
        ("adjacent-sections", 8, 9, "10|10|Backward|Backward|True|", "10|10|Forward|Forward|True|"),
        ("adjacent-sections", 8, 14, "10|14|Backward|Forward|False|B\r\n", "10|14|Backward|Forward|False|B\r\n"),
        ("adjacent-sections", 9, 9, "10|10|Backward|Backward|True|", "10|10|Forward|Forward|True|"),
        ("adjacent-sections", 9, 12, "10|11|Backward|Forward|False|B", "10|11|Backward|Forward|False|B"),
        ("adjacent-sections", 9, 14, "10|14|Backward|Forward|False|B\r\n", "10|14|Backward|Forward|False|B\r\n"),
        ("adjacent-sections", 12, 12, "11|11|Backward|Backward|True|", "11|11|Forward|Forward|True|"),
        ("adjacent-sections", 12, 13, "11|11|Backward|Backward|True|", "11|11|Forward|Forward|True|"),
        ("adjacent-sections", 12, 14, "11|14|Backward|Forward|False|\r\n", "11|14|Backward|Forward|False|\r\n"),
        ("adjacent-sections", 13, 13, "11|11|Backward|Backward|True|", "11|11|Forward|Forward|True|"),
        ("adjacent-sections", 13, 14, "11|14|Backward|Forward|False|\r\n", "11|14|Backward|Forward|False|\r\n"),
        ("adjacent-sections", 14, 14, "11|11|Backward|Backward|True|", "11|11|Forward|Forward|True|"),
        ("nested-section", 0, 14, "4|14|Backward|Forward|False|A\r\nB\r\n", "4|14|Backward|Forward|False|A\r\nB\r\n"),
        ("nested-section", 0, 0, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("nested-section", 0, 1, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("nested-section", 1, 1, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("nested-section", 1, 2, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("nested-section", 1, 14, "4|14|Backward|Forward|False|A\r\nB\r\n", "4|14|Backward|Forward|False|A\r\nB\r\n"),
        ("nested-section", 2, 2, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("nested-section", 2, 3, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("nested-section", 2, 14, "4|14|Backward|Forward|False|A\r\nB\r\n", "4|14|Backward|Forward|False|A\r\nB\r\n"),
        ("nested-section", 3, 3, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("nested-section", 3, 6, "4|5|Backward|Forward|False|A", "4|5|Backward|Forward|False|A"),
        ("nested-section", 3, 14, "4|14|Backward|Forward|False|A\r\nB\r\n", "4|14|Backward|Forward|False|A\r\nB\r\n"),
        ("nested-section", 6, 6, "5|5|Backward|Backward|True|", "5|5|Forward|Forward|True|"),
        ("nested-section", 6, 7, "5|5|Backward|Backward|True|", "5|5|Forward|Forward|True|"),
        ("nested-section", 6, 14, "5|14|Backward|Forward|False|\r\nB\r\n", "5|14|Backward|Forward|False|\r\nB\r\n"),
        ("nested-section", 7, 7, "5|5|Backward|Backward|True|", "5|5|Forward|Forward|True|"),
        ("nested-section", 7, 8, "5|5|Backward|Backward|True|", "5|5|Forward|Forward|True|"),
        ("nested-section", 7, 14, "5|14|Backward|Forward|False|\r\nB\r\n", "5|14|Backward|Forward|False|\r\nB\r\n"),
        ("nested-section", 8, 8, "5|5|Backward|Backward|True|", "10|10|Forward|Forward|True|"),
        ("nested-section", 8, 9, "10|10|Backward|Backward|True|", "10|10|Forward|Forward|True|"),
        ("nested-section", 8, 14, "10|14|Backward|Forward|False|B\r\n", "10|14|Backward|Forward|False|B\r\n"),
        ("nested-section", 9, 9, "10|10|Backward|Backward|True|", "10|10|Forward|Forward|True|"),
        ("nested-section", 9, 12, "10|11|Backward|Forward|False|B", "10|11|Backward|Forward|False|B"),
        ("nested-section", 9, 14, "10|14|Backward|Forward|False|B\r\n", "10|14|Backward|Forward|False|B\r\n"),
        ("nested-section", 12, 12, "11|11|Backward|Backward|True|", "11|11|Forward|Forward|True|"),
        ("nested-section", 12, 13, "11|11|Backward|Backward|True|", "11|11|Forward|Forward|True|"),
        ("nested-section", 12, 14, "11|14|Backward|Forward|False|\r\n", "11|14|Backward|Forward|False|\r\n"),
        ("nested-section", 13, 13, "11|11|Backward|Backward|True|", "11|11|Forward|Forward|True|"),
        ("nested-section", 13, 14, "11|14|Backward|Forward|False|\r\n", "11|14|Backward|Forward|False|\r\n"),
        ("nested-section", 14, 14, "11|11|Backward|Backward|True|", "11|11|Forward|Forward|True|"),
        ("empty-first", 0, 7, "1|7|Backward|Forward|False|\r\nB\r\n", "1|7|Backward|Forward|False|\r\nB\r\n"),
        ("empty-first", 0, 0, "1|1|Backward|Backward|True|", "1|1|Forward|Forward|True|"),
        ("empty-first", 0, 1, "1|1|Backward|Backward|True|", "1|1|Forward|Forward|True|"),
        ("empty-first", 1, 1, "1|1|Backward|Backward|True|", "1|1|Forward|Forward|True|"),
        ("empty-first", 1, 2, "1|1|Backward|Backward|True|", "1|1|Forward|Forward|True|"),
        ("empty-first", 1, 7, "1|7|Backward|Forward|False|\r\nB\r\n", "1|7|Backward|Forward|False|\r\nB\r\n"),
        ("empty-first", 2, 2, "1|1|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("empty-first", 2, 3, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("empty-first", 2, 7, "4|7|Backward|Forward|False|B\r\n", "4|7|Backward|Forward|False|B\r\n"),
        ("empty-first", 3, 3, "4|4|Backward|Backward|True|", "4|4|Forward|Forward|True|"),
        ("empty-first", 3, 6, "4|5|Backward|Forward|False|B", "4|5|Backward|Forward|False|B"),
        ("empty-first", 3, 7, "4|7|Backward|Forward|False|B\r\n", "4|7|Backward|Forward|False|B\r\n"),
        ("empty-first", 6, 6, "5|5|Backward|Backward|True|", "5|5|Forward|Forward|True|"),
        ("empty-first", 6, 7, "5|7|Backward|Forward|False|\r\n", "5|7|Backward|Forward|False|\r\n"),
        ("empty-first", 7, 7, "5|5|Backward|Backward|True|", "5|5|Forward|Forward|True|"),
        ("empty-section", 0, 2, "0|2|Backward|Forward|False|", "0|2|Backward|Forward|False|"),
        ("empty-section", 0, 0, "0|0|Backward|Backward|True|", "0|0|Forward|Forward|True|"),
        ("empty-section", 0, 1, "0|1|Backward|Forward|False|", "0|1|Backward|Forward|False|"),
        ("empty-section", 1, 1, "1|1|Backward|Backward|True|", "1|1|Forward|Forward|True|"),
        ("empty-section", 1, 2, "1|2|Backward|Forward|False|", "1|2|Backward|Forward|False|"),
        ("empty-section", 2, 2, "2|2|Backward|Backward|True|", "2|2|Forward|Forward|True|"),
        ("empty-section-between", 0, 12, "2|12|Backward|Forward|False|A\r\nB\r\n", "2|12|Backward|Forward|False|A\r\nB\r\n"),
        ("empty-section-between", 0, 0, "2|2|Backward|Backward|True|", "2|2|Forward|Forward|True|"),
        ("empty-section-between", 0, 1, "2|2|Backward|Backward|True|", "2|2|Forward|Forward|True|"),
        ("empty-section-between", 1, 1, "2|2|Backward|Backward|True|", "2|2|Forward|Forward|True|"),
        ("empty-section-between", 1, 4, "2|3|Backward|Forward|False|A", "2|3|Backward|Forward|False|A"),
        ("empty-section-between", 1, 12, "2|12|Backward|Forward|False|A\r\nB\r\n", "2|12|Backward|Forward|False|A\r\nB\r\n"),
        ("empty-section-between", 4, 4, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("empty-section-between", 4, 5, "3|3|Backward|Backward|True|", "3|3|Forward|Forward|True|"),
        ("empty-section-between", 4, 12, "3|12|Backward|Forward|False|\r\nB\r\n", "3|12|Backward|Forward|False|\r\nB\r\n"),
        ("empty-section-between", 5, 5, "3|3|Backward|Backward|True|", "9|9|Forward|Forward|True|"),
        ("empty-section-between", 5, 6, "3|3|Backward|Backward|True|", "9|9|Forward|Forward|True|"),
        ("empty-section-between", 5, 12, "9|12|Backward|Forward|False|B\r\n", "9|12|Backward|Forward|False|B\r\n"),
        ("empty-section-between", 6, 6, "3|3|Backward|Backward|True|", "9|9|Forward|Forward|True|"),
        ("empty-section-between", 6, 7, "3|3|Backward|Backward|True|", "9|9|Forward|Forward|True|"),
        ("empty-section-between", 6, 12, "9|12|Backward|Forward|False|B\r\n", "9|12|Backward|Forward|False|B\r\n"),
        ("empty-section-between", 7, 7, "3|3|Backward|Backward|True|", "9|9|Forward|Forward|True|"),
        ("empty-section-between", 7, 8, "9|9|Backward|Backward|True|", "9|9|Forward|Forward|True|"),
        ("empty-section-between", 7, 12, "9|12|Backward|Forward|False|B\r\n", "9|12|Backward|Forward|False|B\r\n"),
        ("empty-section-between", 8, 8, "9|9|Backward|Backward|True|", "9|9|Forward|Forward|True|"),
        ("empty-section-between", 8, 11, "9|10|Backward|Forward|False|B", "9|10|Backward|Forward|False|B"),
        ("empty-section-between", 8, 12, "9|12|Backward|Forward|False|B\r\n", "9|12|Backward|Forward|False|B\r\n"),
        ("empty-section-between", 11, 11, "10|10|Backward|Backward|True|", "10|10|Forward|Forward|True|"),
        ("empty-section-between", 11, 12, "10|12|Backward|Forward|False|\r\n", "10|12|Backward|Forward|False|\r\n"),
        ("empty-section-between", 12, 12, "10|10|Backward|Backward|True|", "10|10|Forward|Forward|True|"),
    ];

    /// <summary>Provides independently identifiable native boundary cases.</summary>
    /// <returns>The layout, raw offsets and expected observable snapshots.</returns>
    public static IEnumerable<(string Layout, int First, int Last, string Backward, string Forward)> Cases() => NativeCases;

    /// <summary>Checks construction and repeated Select with either endpoint order and both gravities.</summary>
    /// <param name="layout">The block structure.</param>
    /// <param name="first">The lower raw offset.</param>
    /// <param name="last">The upper raw offset.</param>
    /// <param name="backward">The native snapshot for backward lower gravity.</param>
    /// <param name="forward">The native snapshot for forward lower gravity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task ConstructorAndSelectMatchNativeBlockEndpoints(string layout, int first, int last, string backward, string forward)
    {
        var results = await OnSta(() =>
        {
            var document = Build(layout);
            var root = document.ContentStart;
            var observations = new List<(string Actual, string Expected)>();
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
                        string expected = gravity == LogicalDirection.Backward ? backward : forward;
                        var constructed = new TextRange(position1, position2);
                        observations.Add((Capture(root, constructed), expected));
                        var selected = new TextRange(root, document.ContentEnd);
                        selected.Select(position1, position2);
                        observations.Add((Capture(root, selected), expected));
                        selected.Select(position1, position2);
                        observations.Add((Capture(root, selected), expected));
                    }
                }
            }

            return observations;
        });

        foreach (var result in results)
        {
            await Assert.That(result.Actual).IsEqualTo(result.Expected);
        }
    }

    /// <summary>Empty documents retain legal pointers while empty sections clone their collapsed endpoints.</summary>
    /// <param name="sectionDepth">The number of nested empty sections.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task EmptyBlockCollapsedPointerIdentityMatchesNative(int sectionDepth)
    {
        var observations = await OnSta(() =>
        {
            var document = new FlowDocument();
            Block? block = null;
            for (int depth = 0; depth < sectionDepth; depth++)
            {
                block = block is null ? CreateSection() : CreateSection(block);
            }

            if (block is not null)
            {
                document.Blocks.Add(block);
            }

            var root = document.ContentStart;
            int end = root.GetOffsetToPosition(document.ContentEnd);
            var results = new List<(string Actual, string Expected)>();
            for (int offset = 0; offset <= end; offset++)
            {
                foreach (var direction in new[] { LogicalDirection.Backward, LogicalDirection.Forward })
                {
                    var pointer = root.GetPositionAtOffset(offset, direction)!;
                    var constructed = new TextRange(pointer, pointer);
                    var selected = new TextRange(root, document.ContentEnd);
                    selected.Select(pointer, pointer);
                    foreach (var range in new[] { constructed, selected })
                    {
                        string identity = $"{ReferenceEquals(range.Start, pointer)}|{ReferenceEquals(range.End, pointer)}|{ReferenceEquals(range.Start, range.End)}";
                        string expectedIdentity = $"{sectionDepth == 0}|{sectionDepth == 0}|True";
                        results.Add((identity, expectedIdentity));
                        string expected = string.Create(CultureInfo.InvariantCulture, $"{offset}|{offset}|{direction}|{direction}|True|");
                        results.Add((Capture(root, range), expected));
                    }
                }
            }

            return results;
        });
        foreach (var result in observations)
        {
            await Assert.That(result.Actual).IsEqualTo(result.Expected);
        }
    }

    /// <summary>Records offsets, both gravities, emptiness and projected text.</summary>
    /// <param name="root">The document origin.</param>
    /// <param name="range">The selected range.</param>
    /// <returns>The observable range snapshot.</returns>
    private static string Capture(TextPointer root, TextRange range) => string.Create(
        CultureInfo.InvariantCulture,
        $"{root.GetOffsetToPosition(range.Start)}|{root.GetOffsetToPosition(range.End)}|{range.Start.LogicalDirection}|{range.End.LogicalDirection}|{range.IsEmpty}|{range.Text}");

    /// <summary>Creates exactly the block layouts used by the native oracle.</summary>
    /// <param name="layout">The native layout name.</param>
    /// <returns>The constructed document.</returns>
    private static FlowDocument Build(string layout)
    {
        var first = new Paragraph(new Run("A"));
        var second = new Paragraph(new Run("B"));
        var inner = new Section();
        if (layout == "empty-first")
        {
            first.Inlines.Clear();
        }

        Block[] blocks = layout switch
        {
            "single" => [first],
            "two" or "empty-first" => [first, second],
            "section-single" => [CreateSection(first)],
            "section-two" => [CreateSection(first, second)],
            "adjacent-sections" => [CreateSection(first), CreateSection(second)],
            "nested-section" => [CreateSection(CreateSection(first), second)],
            "empty-section" => [inner],
            "empty-section-between" => [first, inner, second],
            _ => throw new ArgumentOutOfRangeException(nameof(layout)),
        };
        var document = new FlowDocument();
        foreach (var block in blocks)
        {
            document.Blocks.Add(block);
        }

        return document;
    }

    /// <summary>Composes two blocks in a section.</summary>
    /// <param name="blocks">The child blocks in document order.</param>
    /// <returns>The composed section.</returns>
    private static Section CreateSection(params Block[] blocks)
    {
        var section = new Section();
        foreach (var block in blocks)
        {
            section.Blocks.Add(block);
        }

        return section;
    }

    /// <summary>Runs document operations on their own STA thread.</summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="action">The document operation.</param>
    /// <returns>The asynchronous result.</returns>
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
