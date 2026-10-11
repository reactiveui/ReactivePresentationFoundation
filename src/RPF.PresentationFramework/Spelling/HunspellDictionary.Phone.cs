// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Presentation.Spelling;

/// <content>Finds the words of the list that sound like a word, with the <c>PHONE</c> table of the affix file.</content>
internal sealed partial class HunspellDictionary
{
    /// <summary>The words that can be suggested, by the phonetic code of the word; built when the first word is looked for.</summary>
    private Dictionary<string, List<string>>? _phoneIndex;

    /// <summary>Calculates the phonetic code of a word.</summary>
    /// <param name="word">The word.</param>
    /// <returns>The code, or an empty text when the affix file has no <c>PHONE</c> table or no rule matches the word.</returns>
    internal string PhoneCode(string word) => _affixes.Phone?.Encode(word, _affixes.Culture) ?? string.Empty;

    /// <summary>Gets the words of the list that have a phonetic code and can be suggested.</summary>
    /// <param name="code">The phonetic code.</param>
    /// <returns>The words, in an unspecified order; an empty list when there are none.</returns>
    internal IReadOnlyList<string> WordsSounding(string code)
    {
        if (code.Length == 0 || _affixes.Phone is not { } table)
        {
            return [];
        }

        _phoneIndex ??= BuildPhoneIndex(table);
        return _phoneIndex.TryGetValue(code, out var words) ? words : [];
    }

    /// <summary>Calculates the code of every word that can be suggested.</summary>
    /// <param name="table">The phonetic table.</param>
    /// <returns>The words by code.</returns>
    private Dictionary<string, List<string>> BuildPhoneIndex(HunspellPhoneTable table)
    {
        Dictionary<string, List<string>> index = [with(StringComparer.Ordinal)];
        foreach (var (stem, flags) in _stems)
        {
            if (!IsSuggestible(flags))
            {
                continue;
            }

            var code = table.Encode(stem, _affixes.Culture);
            if (code.Length == 0)
            {
                continue;
            }

            ref var words = ref CollectionsMarshal.GetValueRefOrAddDefault(index, code, out _);
            words ??= [];
            words.Add(stem);
        }

        return index;
    }
}
