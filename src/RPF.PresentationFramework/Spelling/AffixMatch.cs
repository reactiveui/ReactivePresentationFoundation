// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>A word that was found in the list, with the rules that were removed from the checked text to reach it.</summary>
/// <param name="Stem">The word of the list.</param>
/// <param name="Flags">The flags of the word.</param>
/// <param name="Chain">The rules that were removed from the checked text to reach the word.</param>
internal readonly record struct AffixMatch(string Stem, int[] Flags, AffixChain Chain);
