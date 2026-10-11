// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Finds the word boundaries of text in a script that is written without spaces between words (Thai, Lao, Khmer and Myanmar), where a dictionary decides where a line may break.</summary>
internal interface IComplexScriptBreaker
{
    /// <summary>Finds the word boundaries of a run of text of one of those scripts.</summary>
    /// <param name="text">The run: only characters of the complex scripts.</param>
    /// <param name="boundaries">Receives the offsets in <paramref name="text"/> before which a word starts, in ascending order, without 0 and without the length of the text.</param>
    /// <returns>True when the breaker analyzed the text, even when it found no boundary; false when it cannot analyze the text, which then breaks between clusters.</returns>
    bool TryFindBoundaries(ReadOnlySpan<char> text, List<int> boundaries);
}
