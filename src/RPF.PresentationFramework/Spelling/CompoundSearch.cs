// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>The state of the search for the parts of one compound word.</summary>
internal ref struct CompoundSearch
{
    /// <summary>The value of <see cref="IgnoredPattern"/> when every pattern applies.</summary>
    internal const int NoPattern = -1;

    /// <summary>Initializes a new instance of the <see cref="CompoundSearch"/> struct.</summary>
    /// <param name="word">The text that is split into parts.</param>
    /// <param name="keepCaseAllowed">Whether a part that has to keep its capitalisation may match.</param>
    /// <param name="upperAllowed">Whether the text started with a capital letter in the input.</param>
    /// <param name="budget">The number of splits that may still be tried.</param>
    internal CompoundSearch(ReadOnlySpan<char> word, bool keepCaseAllowed, bool upperAllowed, int budget)
    {
        Word = word;
        KeepCaseAllowed = keepCaseAllowed;
        UpperAllowed = upperAllowed;
        Budget = budget;
        IgnoredPattern = NoPattern;
        IgnoredAt = NoPattern;
        SimplifiedAt = NoPattern;
    }

    /// <summary>Gets the text that is split into parts.</summary>
    internal readonly ReadOnlySpan<char> Word { get; }

    /// <summary>Gets a value indicating whether a part that has to keep its capitalisation may match.</summary>
    internal readonly bool KeepCaseAllowed { get; }

    /// <summary>Gets a value indicating whether the text started with a capital letter in the input.</summary>
    internal readonly bool UpperAllowed { get; }

    /// <summary>Gets or sets the number of splits that may still be tried.</summary>
    internal int Budget { get; set; }

    /// <summary>Gets or sets the index of the pattern that does not apply at <see cref="IgnoredAt"/>, because the text is the simplified form of it.</summary>
    internal int IgnoredPattern { get; set; }

    /// <summary>Gets or sets the position in the text where the pattern <see cref="IgnoredPattern"/> does not apply.</summary>
    internal int IgnoredAt { get; set; }

    /// <summary>Gets or sets the position in the text where a letter was restored and so the triple-letter check does not apply.</summary>
    internal int SimplifiedAt { get; set; }

    /// <summary>Takes one split from the budget.</summary>
    /// <returns>Whether there was a split left.</returns>
    internal bool TryUseSplit()
    {
        if (Budget <= 0)
        {
            return false;
        }

        Budget--;
        return true;
    }
}
