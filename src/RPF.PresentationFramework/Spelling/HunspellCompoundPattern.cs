// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>One <c>CHECKCOMPOUNDPATTERN</c> of an affix file: a pair of text at the end of a part and at the start of the next one that a compound word must not have.</summary>
internal sealed class HunspellCompoundPattern
{
    /// <summary>Initializes a new instance of the <see cref="HunspellCompoundPattern"/> class.</summary>
    /// <param name="endText">The text the first part ends with; empty for the pattern <c>0</c>.</param>
    /// <param name="endFlag">The flag the first part needs, or <see cref="HunspellAffixData.NoFlag"/>.</param>
    /// <param name="onlyStems">Whether the pattern only applies to a first part that has no affix (the end text <c>0</c>).</param>
    /// <param name="beginText">The text the second part starts with.</param>
    /// <param name="beginFlag">The flag the second part needs, or <see cref="HunspellAffixData.NoFlag"/>.</param>
    /// <param name="replacement">The text that stands for both texts in a simplified compound form, or an empty text.</param>
    internal HunspellCompoundPattern(string endText, int endFlag, bool onlyStems, string beginText, int beginFlag, string replacement)
    {
        EndText = endText;
        EndFlag = endFlag;
        OnlyStems = onlyStems;
        BeginText = beginText;
        BeginFlag = beginFlag;
        Replacement = replacement;
    }

    /// <summary>Gets the text the first part ends with.</summary>
    internal string EndText { get; }

    /// <summary>Gets the flag the first part needs, or <see cref="HunspellAffixData.NoFlag"/>.</summary>
    internal int EndFlag { get; }

    /// <summary>Gets a value indicating whether the pattern only applies to a first part that has no affix.</summary>
    internal bool OnlyStems { get; }

    /// <summary>Gets the text the second part starts with.</summary>
    internal string BeginText { get; }

    /// <summary>Gets the flag the second part needs, or <see cref="HunspellAffixData.NoFlag"/>.</summary>
    internal int BeginFlag { get; }

    /// <summary>Gets the text that stands for both texts in a simplified compound form, or an empty text.</summary>
    internal string Replacement { get; }
}
