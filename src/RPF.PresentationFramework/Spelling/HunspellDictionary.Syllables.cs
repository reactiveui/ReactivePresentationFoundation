// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <content>
/// Counts the syllables of the parts of a compound word for <c>COMPOUNDSYLLABLE</c> and <c>SYLLABLENUM</c>, as the Hunspell 1.7.2 binary was observed to:
/// for most languages only the last part counts, and for Hungarian (<c>LANG hu</c>) every part counts, with the rules of the Hungarian dictionary.
/// </content>
internal sealed partial class HunspellDictionary
{
    /// <summary>The suffix flag that adds two syllables in Hungarian when <c>SYLLABLENUM</c> is set.</summary>
    private const int TwoSyllableSuffixFlag = 'c';

    /// <summary>The flag that adds one syllable in Hungarian when <c>SYLLABLENUM</c> is set: on a suffix, or on the stem of a suffix of <see cref="StemSyllableSuffixFlag"/>.</summary>
    private const int OneSyllableFlag = 'J';

    /// <summary>
    /// The suffix flag that adds one syllable in Hungarian when <c>SYLLABLENUM</c> is set and the stem has <see cref="OneSyllableFlag"/>; on the stem of an unaffixed last part it
    /// takes one syllable off.
    /// </summary>
    private const int StemSyllableSuffixFlag = 'I';

    /// <summary>The syllables the suffix flag <see cref="TwoSyllableSuffixFlag"/> adds.</summary>
    private const int TwoExtraSyllables = 2;

    /// <summary>The syllable the flags <see cref="OneSyllableFlag"/> and <see cref="StemSyllableSuffixFlag"/> add or take off.</summary>
    private const int OneExtraSyllable = 1;

    /// <summary>Counts the syllables of a first or middle part of a compound word.</summary>
    /// <param name="part">The written text of the part.</param>
    /// <param name="match">The part.</param>
    /// <returns>The syllables of the part; zero when the file sets no syllable limit or only the last part counts.</returns>
    private int InnerPartSyllables(ReadOnlySpan<char> part, in AffixMatch match) =>
        _affixes.CompoundMaxSyllables > 0 && _affixes.CompoundWordMax > 0 && _affixes.HungarianCompounding ? HungarianSyllables(part, match) : 0;

    /// <summary>Counts the syllables of the last part of a compound word.</summary>
    /// <param name="part">The written text of the part.</param>
    /// <param name="last">The part.</param>
    /// <returns>The syllables of the part.</returns>
    private int LastPartSyllables(ReadOnlySpan<char> part, in AffixMatch last)
    {
        if (!_affixes.HungarianCompounding)
        {
            // Outside Hungarian a last part with a suffix is not limited, and one without counts its vowels.
            return last.Chain.SuffixCount > 0 ? 0 : _affixes.CountVowels(part);
        }

        var syllables = HungarianSyllables(part, last);
        return last.Chain.IsEmpty && HasFlag(last.Flags, StemSyllableSuffixFlag) && !HasFlag(last.Flags, OneSyllableFlag) ? syllables - OneExtraSyllable : syllables;
    }

    /// <summary>
    /// Counts the syllables of a part of a Hungarian compound word: the vowels of its text, without those a suffix with no continuation flags adds, and the extra syllables of
    /// <c>SYLLABLENUM</c>.
    /// </summary>
    /// <param name="part">The written text of the part.</param>
    /// <param name="match">The part.</param>
    /// <returns>The syllables of the part.</returns>
    private int HungarianSyllables(ReadOnlySpan<char> part, in AffixMatch match)
    {
        var syllables = _affixes.CountVowels(part);
        var suffix = match.Chain.SuffixFirst;
        if (suffix is null)
        {
            return syllables;
        }

        if (suffix.Continuation.Length == 0)
        {
            syllables -= _affixes.CountVowels(suffix.Add);
        }

        return !_affixes.SyllableNumbering ? syllables : suffix.Flag switch
        {
            TwoSyllableSuffixFlag => syllables + TwoExtraSyllables,
            OneSyllableFlag => syllables + OneExtraSyllable,
            StemSyllableSuffixFlag when HasFlag(match.Flags, OneSyllableFlag) => syllables + OneExtraSyllable,
            _ => syllables,
        };
    }
}
