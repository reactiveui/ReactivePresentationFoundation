// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>What the parts of a compound word before the next part count against <c>COMPOUNDWORDMAX</c> and <c>COMPOUNDSYLLABLE</c>.</summary>
/// <param name="Words">The number of words of the parts.</param>
/// <param name="Syllables">The syllables of the parts that count towards the syllable limit.</param>
internal readonly record struct CompoundTally(int Words, int Syllables);
