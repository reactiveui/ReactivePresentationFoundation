// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>The shared <c>NSSpellChecker</c> of AppKit behind <see cref="IMacSpellChecker"/>. It is used on the main thread, as AppKit requires.</summary>
internal sealed class MacNativeSpellChecker : IMacSpellChecker
{
    /// <summary>The spell checker of the process.</summary>
    private readonly NSSpellChecker _checker = NSSpellChecker.SharedSpellChecker;

    /// <inheritdoc/>
    public IReadOnlyList<string> AvailableLanguages => _checker.AvailableLanguages ?? [];

    /// <inheritdoc/>
    public nint OpenDocument() => NSSpellChecker.UniqueSpellDocumentTag;

    /// <inheritdoc/>
    public void CloseDocument(nint tag) => _checker.CloseSpellDocument(tag);

    /// <inheritdoc/>
    public MacSpellRange CheckSpelling(string text, string language, nint tag)
    {
        var range = _checker.CheckSpelling(text, 0, language, false, tag, out _);
        return new((long)range.Location, (long)range.Length);
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> Guesses(string word, string language, nint tag) =>
        _checker.GuessesForWordRange(new(0, word.Length), word, language, tag) ?? [];

    /// <inheritdoc/>
    public void IgnoreWord(string word, nint tag) => _checker.IgnoreWord(word, tag);

    /// <inheritdoc/>
    public void SetIgnoredWords(IReadOnlyList<string> words, nint tag)
    {
        var array = new string[words.Count];
        for (var index = 0; index < array.Length; index++)
        {
            array[index] = words[index];
        }

        _checker.SetIgnoredWords(array, tag);
    }
}
