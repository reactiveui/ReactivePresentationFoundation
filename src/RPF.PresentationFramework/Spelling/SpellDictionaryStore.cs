// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Windows.Controls;

namespace RPF.Presentation.Spelling;

/// <summary>Holds the dictionaries an application registered, finds the dictionaries the system provides, and loads them once.</summary>
internal static class SpellDictionaryStore
{
    /// <summary>The ending of the file that holds the words.</summary>
    private const string WordListExtension = ".dic";

    /// <summary>The ending of the file that holds the rules.</summary>
    private const string AffixExtension = ".aff";

    /// <summary>The text that marks the files of a dictionary of the spelling before a reform.</summary>
    private const string PrereformMarker = "_OLDSPELL";

    /// <summary>The characters that separate the language of a tag from its region.</summary>
    private static readonly SearchValues<char> TagSeparators = SearchValues.Create("-_");

    /// <summary>Protects the registrations and the loaded dictionaries.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The dictionaries an application registered, by language and reform.</summary>
    private static readonly Dictionary<string, Registration> Registered = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The dictionaries that were read from files, by path without ending; null when a file could not be used.</summary>
    private static readonly Dictionary<string, HunspellDictionary?> Loaded = [with(StringComparer.Ordinal)];

    /// <summary>The directories an application added.</summary>
    private static readonly List<string> AddedDirectories = [];

    /// <summary>A number that changes whenever the set of dictionaries changes.</summary>
    private static long _version;

    /// <summary>Gets a number that changes whenever the set of dictionaries changes.</summary>
    internal static long Version => Interlocked.Read(ref _version);

    /// <summary>Registers a dictionary for a language.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <param name="reform">The reform the dictionary is for.</param>
    /// <param name="affixBytes">The content of the affix file.</param>
    /// <param name="wordListBytes">The content of the word list.</param>
    internal static void Register(string languageTag, SpellingReform reform, byte[] affixBytes, byte[] wordListBytes)
    {
        lock (Gate)
        {
            Registered[KeyOf(languageTag, reform)] = new(affixBytes, wordListBytes);
            _ = Interlocked.Increment(ref _version);
        }
    }

    /// <summary>Removes the dictionary that was registered for a language.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <param name="reform">The reform the dictionary is for.</param>
    /// <returns>Whether a dictionary was registered.</returns>
    internal static bool Unregister(string languageTag, SpellingReform reform)
    {
        lock (Gate)
        {
            var removed = Registered.Remove(KeyOf(languageTag, reform));
            _ = Interlocked.Increment(ref _version);
            return removed;
        }
    }

    /// <summary>Removes every registered dictionary and every added directory, and forgets the files that were read.</summary>
    internal static void Clear()
    {
        lock (Gate)
        {
            Registered.Clear();
            Loaded.Clear();
            AddedDirectories.Clear();
            _ = Interlocked.Increment(ref _version);
        }
    }

    /// <summary>Adds a directory that is searched for dictionary files before the directories of the system.</summary>
    /// <param name="directory">The directory.</param>
    internal static void AddSearchDirectory(string directory)
    {
        lock (Gate)
        {
            if (!AddedDirectories.Contains(directory))
            {
                AddedDirectories.Add(directory);
            }

            Loaded.Clear();
            _ = Interlocked.Increment(ref _version);
        }
    }

    /// <summary>Finds the dictionaries that check the spelling of a language.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <param name="reform">The reform whose spelling is checked.</param>
    /// <returns>The dictionaries: none when the language has no speller; more than one when words are correct in any of them.</returns>
    internal static IReadOnlyList<HunspellDictionary> Resolve(string languageTag, SpellingReform reform)
    {
        lock (Gate)
        {
            var all = Find(languageTag, SpellingReform.PreAndPostreform);
            var pre = Find(languageTag, SpellingReform.Prereform);
            var post = Find(languageTag, SpellingReform.Postreform);
            var result = new List<HunspellDictionary>();
            if (reform == SpellingReform.Prereform)
            {
                AddDistinct(result, pre ?? all);
                return result;
            }

            if (reform == SpellingReform.Postreform)
            {
                AddDistinct(result, post ?? all);
                return result;
            }

            AddDistinct(result, all);
            AddDistinct(result, post);
            AddDistinct(result, pre);

            return result;
        }
    }

    /// <summary>Adds a dictionary to a list when it exists and is not in the list yet.</summary>
    /// <param name="list">The list.</param>
    /// <param name="dictionary">The dictionary, or null.</param>
    private static void AddDistinct(List<HunspellDictionary> list, HunspellDictionary? dictionary)
    {
        if (dictionary is null || list.Contains(dictionary))
        {
            return;
        }

        list.Add(dictionary);
    }

    /// <summary>Gets the key of a registration.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <param name="reform">The reform.</param>
    /// <returns>The key.</returns>
    private static string KeyOf(string languageTag, SpellingReform reform) => $"{languageTag}|{(int)reform}";

    /// <summary>Finds the dictionary for a language and one reform kind.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <param name="reform">The reform kind.</param>
    /// <returns>The dictionary, or null when there is none.</returns>
    private static HunspellDictionary? Find(string languageTag, SpellingReform reform)
    {
        var separator = languageTag.AsSpan().IndexOfAny(TagSeparators);
        var primary = separator < 0 ? languageTag : languageTag[..separator];
        if (Registered.TryGetValue(KeyOf(languageTag, reform), out var exact))
        {
            return exact.Dictionary;
        }

        if (separator >= 0 && Registered.TryGetValue(KeyOf(primary, reform), out var neutral))
        {
            return neutral.Dictionary;
        }

        return reform == SpellingReform.Postreform ? null : FindFile(languageTag, primary, reform == SpellingReform.Prereform);
    }

    /// <summary>Finds the dictionary files of a language in the directories.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <param name="primary">The primary language of the tag.</param>
    /// <param name="prereform">Whether the files of the spelling before the reform are wanted.</param>
    /// <returns>The dictionary, or null when there is none.</returns>
    private static HunspellDictionary? FindFile(string languageTag, string primary, bool prereform)
    {
        var suffix = prereform ? PrereformMarker : string.Empty;
        string[] names = [languageTag.Replace('-', '_') + suffix, languageTag + suffix, primary + suffix];
        foreach (var directory in SpellDictionaryDirectories.Enumerate(AddedDirectories))
        {
            foreach (var name in names)
            {
                var path = Path.Combine(directory, name);
                var dictionary = Load(path);
                if (dictionary is not null)
                {
                    return dictionary;
                }
            }

            var sibling = FindSibling(directory, primary, suffix);
            if (sibling is not null)
            {
                return sibling;
            }
        }

        return null;
    }

    /// <summary>Finds a dictionary of another region of the same language.</summary>
    /// <param name="directory">The directory.</param>
    /// <param name="primary">The primary language.</param>
    /// <param name="suffix">The marker of the spelling before a reform, or an empty text.</param>
    /// <returns>The dictionary, or null when there is none.</returns>
    private static HunspellDictionary? FindSibling(string directory, string primary, string suffix)
    {
        try
        {
            if (!Directory.Exists(directory))
            {
                return null;
            }

            var files = Directory.GetFiles(directory, $"{primary}_*{suffix}{WordListExtension}");
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var file in files)
            {
                var dictionary = Load(file[..^WordListExtension.Length]);
                if (dictionary is not null)
                {
                    return dictionary;
                }
            }
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }

        return null;
    }

    /// <summary>Reads the dictionary files with a path.</summary>
    /// <param name="basePath">The path without the ending of the files.</param>
    /// <returns>The dictionary, or null when the files are missing or cannot be used.</returns>
    private static HunspellDictionary? Load(string basePath)
    {
        if (Loaded.TryGetValue(basePath, out var cached))
        {
            return cached;
        }

        HunspellDictionary? dictionary = null;
        try
        {
            if (File.Exists(basePath + AffixExtension) && File.Exists(basePath + WordListExtension))
            {
                dictionary = HunspellDictionary.Create(File.ReadAllBytes(basePath + AffixExtension), File.ReadAllBytes(basePath + WordListExtension));
            }
        }
        catch (IOException)
        {
            dictionary = null;
        }
        catch (UnauthorizedAccessException)
        {
            dictionary = null;
        }

        Loaded[basePath] = dictionary;
        return dictionary;
    }

    /// <summary>The files of a registered dictionary, parsed on first use.</summary>
    private sealed class Registration
    {
        /// <summary>The dictionary, which is read from the files on first use, or null when the files cannot be used.</summary>
        private readonly Lazy<HunspellDictionary?> _dictionary;

        /// <summary>Initializes a new instance of the <see cref="Registration"/> class.</summary>
        /// <param name="affixBytes">The content of the affix file.</param>
        /// <param name="wordListBytes">The content of the word list.</param>
        internal Registration(byte[] affixBytes, byte[] wordListBytes) =>
            _dictionary = new(() => HunspellDictionary.Create(affixBytes, wordListBytes));

        /// <summary>Gets the dictionary, which is read on first use.</summary>
        internal HunspellDictionary? Dictionary => _dictionary.Value;
    }
}
