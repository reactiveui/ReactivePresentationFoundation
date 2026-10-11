// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Spelling;

/// <summary>Reads the custom dictionaries that the <see cref="SpellCheck.CustomDictionariesProperty"/> of a control lists.</summary>
internal static class CustomDictionaryLoader
{
    /// <summary>Reads the custom dictionaries of a control; a dictionary that cannot be read is left out, as the platform speller does.</summary>
    /// <param name="owner">The control.</param>
    /// <returns>The dictionaries, in the order of the list.</returns>
    internal static IReadOnlyList<LexiconWordSet> Load(TextBoxBase owner)
    {
        if (owner.GetValue(SpellCheck.CustomDictionariesProperty) is not IList uris)
        {
            return [];
        }

        var sets = new List<LexiconWordSet>(uris.Count);
        foreach (var item in uris)
        {
            if (item is Uri uri && Read(uri) is { } content)
            {
                sets.Add(new(content));
            }
        }

        return sets;
    }

    /// <summary>Reads the content of a dictionary file.</summary>
    /// <param name="uri">The location: a file path, a UNC path, a pack URI, or a path relative to the application.</param>
    /// <returns>The content, or null when the file cannot be found or read.</returns>
    private static string? Read(Uri uri)
    {
        try
        {
            using var stream = Open(uri);
            if (stream is null)
            {
                return null;
            }

            using var reader = new StreamReader(stream, new UTF8Encoding(false), true);
            return reader.ReadToEnd();
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Opens a dictionary file.</summary>
    /// <param name="uri">The location.</param>
    /// <returns>The stream, or null when there is no such file.</returns>
    private static Stream? Open(Uri uri)
    {
        if (uri.IsAbsoluteUri)
        {
            if (uri.IsFile)
            {
                return File.Exists(uri.LocalPath) ? File.OpenRead(uri.LocalPath) : null;
            }

            return (Application.GetResourceStream(uri) ?? Application.GetContentStream(uri))?.Stream;
        }

        var path = uri.OriginalString;
        return File.Exists(path) ? File.OpenRead(path) : Application.GetContentStream(uri)?.Stream;
    }
}
