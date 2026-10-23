// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>Checks the word, sentence and line stretches screen readers move through.</summary>
public sealed class TextSegmenterTests
{
    /// <summary>A stretch of the given size around an offset starts and ends where a screen reader expects.</summary>
    /// <param name="text">The text.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="granularity">The size of stretch.</param>
    /// <param name="start">The expected start.</param>
    /// <param name="end">The expected end.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Hello world", 2, (int)TextGranularity.Word, 0, 6)]
    [Arguments("Hello world", 8, (int)TextGranularity.Word, 6, 11)]
    [Arguments("First one. Second one!", 2, (int)TextGranularity.Sentence, 0, 11)]
    [Arguments("First one. Second one!", 14, (int)TextGranularity.Sentence, 11, 22)]
    [Arguments("ab\ncd", 1, (int)TextGranularity.Line, 0, 3)]
    [Arguments("ab\ncd", 4, (int)TextGranularity.Line, 3, 5)]
    [Arguments("abc", 1, (int)TextGranularity.Character, 1, 2)]
    public async Task StretchAtOffset(string text, int offset, int granularity, int start, int end)
    {
        var stretch = TextSegmenter.At(text, offset, (TextGranularity)granularity);
        await Assert.That(stretch.Start).IsEqualTo(start);
        await Assert.That(stretch.End).IsEqualTo(end);
    }

    /// <summary>The stretch before an offset steps one unit back.</summary>
    /// <param name="text">The text.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="start">The expected start.</param>
    /// <param name="end">The expected end.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("one two three", 5, 0, 4)]
    [Arguments("one", 0, 0, 0)]
    public async Task StretchBeforeOffset(string text, int offset, int start, int end)
    {
        var stretch = TextSegmenter.Before(text, offset, TextGranularity.Word);
        await Assert.That(stretch.Start).IsEqualTo(start);
        await Assert.That(stretch.End).IsEqualTo(end);
    }

    /// <summary>The stretch after an offset steps one unit forward.</summary>
    /// <param name="text">The text.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="start">The expected start.</param>
    /// <param name="end">The expected end.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("one two three", 5, 8, 13)]
    [Arguments("one", 0, 3, 3)]
    public async Task StretchAfterOffset(string text, int offset, int start, int end)
    {
        var stretch = TextSegmenter.After(text, offset, TextGranularity.Word);
        await Assert.That(stretch.Start).IsEqualTo(start);
        await Assert.That(stretch.End).IsEqualTo(end);
    }

    /// <summary>The common ending of two texts is measured from the end.</summary>
    /// <param name="first">The first text.</param>
    /// <param name="second">The second text.</param>
    /// <param name="expected">The expected length.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("hello world", "jello world", 10)]
    [Arguments("abc", "xyz", 0)]
    public async Task CommonSuffixIsMeasuredFromTheEnd(string first, string second, int expected) =>
        await Assert.That(TextSegmenter.CommonSuffixLength(first, second)).IsEqualTo(expected);
}
