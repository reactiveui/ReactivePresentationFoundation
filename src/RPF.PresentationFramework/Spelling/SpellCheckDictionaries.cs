// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;
using RPF.Presentation.Spelling;

namespace RPF.Text;

/// <summary>
/// RPF addition (WPF has no equivalent): supplies the Hunspell dictionaries the managed spell checker uses where the platform has none,
/// which on Windows is every language. A dictionary is a Hunspell affix file (<c>.aff</c>) and word list (<c>.dic</c>).
/// </summary>
public static class SpellCheckDictionaries
{
    /// <summary>Registers a dictionary for a language; it replaces a dictionary of the same language that was registered before.</summary>
    /// <param name="culture">The language of the dictionary. A dictionary of a neutral culture such as <c>en</c> serves the regional cultures that have none of their own.</param>
    /// <param name="affixStream">The content of the affix file. The stream is read to the end before this method returns.</param>
    /// <param name="dictionaryStream">The content of the word list. The stream is read to the end before this method returns.</param>
    public static void Register(CultureInfo culture, Stream affixStream, Stream dictionaryStream) =>
        Register(culture, affixStream, dictionaryStream, SpellingReform.PreAndPostreform);

    /// <summary>Registers a dictionary for a language and a spelling reform.</summary>
    /// <param name="culture">The language of the dictionary.</param>
    /// <param name="affixStream">The content of the affix file. The stream is read to the end before this method returns.</param>
    /// <param name="dictionaryStream">The content of the word list. The stream is read to the end before this method returns.</param>
    /// <param name="reform">
    /// <see cref="SpellingReform.PreAndPostreform"/> for a dictionary that serves every setting of <see cref="SpellCheck.SpellingReform"/>;
    /// <see cref="SpellingReform.Prereform"/> or <see cref="SpellingReform.Postreform"/> for a dictionary of one spelling, which is used when that spelling is set.
    /// </param>
    public static void Register(CultureInfo culture, Stream affixStream, Stream dictionaryStream, SpellingReform reform)
    {
        ArgumentNullException.ThrowIfNull(culture);
        ArgumentNullException.ThrowIfNull(affixStream);
        ArgumentNullException.ThrowIfNull(dictionaryStream);
        SpellDictionaryStore.Register(culture.Name, reform, ReadAll(affixStream), ReadAll(dictionaryStream));
    }

    /// <summary>Removes a dictionary that <see cref="Register(CultureInfo, Stream, Stream)"/> registered.</summary>
    /// <param name="culture">The language of the dictionary.</param>
    /// <returns>Whether a dictionary was registered for the language.</returns>
    public static bool Unregister(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        return SpellDictionaryStore.Unregister(culture.Name, SpellingReform.PreAndPostreform);
    }

    /// <summary>Adds a directory that holds dictionary files, <c>en_US.aff</c> and <c>en_US.dic</c> for example. It is searched before the directories of the platform.</summary>
    /// <param name="directory">The path of the directory.</param>
    public static void AddSearchDirectory(string directory)
    {
        ArgumentException.ThrowIfNullOrEmpty(directory);
        SpellDictionaryStore.AddSearchDirectory(directory);
    }

    /// <summary>Removes every dictionary that was registered and every directory that was added.</summary>
    public static void Clear() => SpellDictionaryStore.Clear();

    /// <summary>Reads a stream to its end.</summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The content.</returns>
    private static byte[] ReadAll(Stream stream)
    {
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}
