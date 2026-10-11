// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies that the map of UTF-8 byte offsets to UTF-16 offsets agrees with a dictionary of the same pairs.</summary>
public sealed class Utf8OffsetMapTests
{
    /// <summary>The text of a lone high surrogate between two letters, which the encoder replaces by three bytes.</summary>
    private const string LoneSurrogate = "a\uD800b";

    /// <summary>Verifies every start of a character and the end of the text against the dictionary that the map replaces.</summary>
    /// <param name="text">The text of the span.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments("abc")]
    [Arguments("café au lait")]
    [Arguments("a\U0001F600b")]
    [Arguments("日本語 text")]
    [Arguments(LoneSurrogate)]
    public async Task OffsetsAgreeWithTheDictionaryOfTheSamePairs(string text)
    {
        var expected = Reference(text);
        var map = Utf8OffsetMap.Create(text);
        foreach (var pair in expected)
        {
            await Assert.That(map[pair.Key]).IsEqualTo(pair.Value);
        }
    }

    /// <summary>Verifies that a byte offset inside a character or beyond the text is rejected as the dictionary did.</summary>
    /// <param name="text">The text of the span.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("abc")]
    [Arguments("café")]
    [Arguments("日本")]
    public async Task OffsetsInsideACharacterOrBeyondTheTextAreRejected(string text)
    {
        var expected = Reference(text);
        var map = Utf8OffsetMap.Create(text);
        var end = Encoding.UTF8.GetByteCount(text);
        for (var offset = -1; offset <= end + 1; offset++)
        {
            if (expected.ContainsKey(offset))
            {
                continue;
            }

            var rejected = offset;
            await Assert.That(() => map[rejected]).Throws<KeyNotFoundException>();
        }
    }

    /// <summary>Builds the dictionary that the layout used before the map.</summary>
    /// <param name="text">The text of the span.</param>
    /// <returns>The UTF-16 offset of each UTF-8 byte offset.</returns>
    private static Dictionary<int, int> Reference(string text)
    {
        var offsets = new Dictionary<int, int>();
        var bytes = 0;
        var characters = 0;
        foreach (var rune in text.AsSpan().EnumerateRunes())
        {
            offsets.Add(bytes, characters);
            bytes += rune.Utf8SequenceLength;
            characters += rune.Utf16SequenceLength;
        }

        offsets.Add(bytes, characters);
        return offsets;
    }
}
