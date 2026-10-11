// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using System.Windows.Media.TextFormatting;

namespace RPF.Text;

/// <summary>
/// The hyphenation patterns the application supplies for the languages it wants hyphenated. RPF adds this entry point: WPF
/// hyphenates with a component of Windows that is not available on other platforms, so RPF hyphenates (when
/// <c>IsHyphenationEnabled</c> is set) with Liang patterns in the format of the TeX hyphenation pattern files. No patterns
/// ship with RPF: register the pattern file of each language (for example the files of the TeX hyphenation patterns project,
/// under their own licenses).
/// </summary>
public static class HyphenationPatterns
{
    /// <summary>Holds the default minimum left.</summary>
    private const int DefaultMinimumLeft = 2;

    /// <summary>Holds the default minimum right.</summary>
    private const int DefaultMinimumRight = 2;

    /// <summary>Holds the gate.</summary>
    private static readonly Lock Gate = new();

    /// <summary>Holds the sets.</summary>
    private static Dictionary<string, HyphenationPatternSet> _sets = [];

    /// <summary>Registers the patterns of a language from the text of a TeX pattern file (UTF-8), replacing earlier ones.</summary>
    /// <param name="culture">The language the patterns hyphenate. Text of a more specific culture uses the patterns of its parent cultures.</param>
    /// <param name="patterns">
    /// The pattern file: patterns such as <c>a1b</c> and <c>.ab2c</c>, optionally in <c>\patterns{}</c> blocks, and exception words
    /// such as <c>ta-ble</c> in <c>\hyphenation{}</c> blocks.
    /// </param>
    public static void Register(CultureInfo culture, Stream patterns) => Register(culture, patterns, DefaultMinimumLeft, DefaultMinimumRight);

    /// <summary>Registers the patterns of a language with the fewest characters kept before and after a hyphen.</summary>
    /// <param name="culture">The language the patterns hyphenate.</param>
    /// <param name="patterns">The pattern file.</param>
    /// <param name="minimumLeft">The fewest characters before a hyphen (at least 1).</param>
    /// <param name="minimumRight">The fewest characters after a hyphen (at least 1).</param>
    public static void Register(CultureInfo culture, Stream patterns, int minimumLeft, int minimumRight)
    {
        ArgumentNullException.ThrowIfNull(culture);
        ArgumentNullException.ThrowIfNull(patterns);
        ArgumentOutOfRangeException.ThrowIfLessThan(minimumLeft, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(minimumRight, 1);
        using var reader = new StreamReader(patterns, Encoding.UTF8, true, -1, true);
        var set = HyphenationPatternSet.Parse(reader, minimumLeft, minimumRight);
        lock (Gate)
        {
            _sets = new(_sets, StringComparer.OrdinalIgnoreCase) { [culture.Name] = set };
        }
    }

    /// <summary>Removes the patterns of a language.</summary>
    /// <param name="culture">The language.</param>
    /// <returns>True when patterns were registered for it.</returns>
    public static bool Unregister(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        lock (Gate)
        {
            var copy = new Dictionary<string, HyphenationPatternSet>(_sets, StringComparer.OrdinalIgnoreCase);
            var removed = copy.Remove(culture.Name);
            _sets = copy;
            return removed;
        }
    }

    /// <summary>Removes every registered pattern set.</summary>
    public static void Clear()
    {
        lock (Gate)
        {
            _sets = [];
        }
    }

    /// <summary>Finds the patterns for a culture, trying the culture, its parents and its language.</summary>
    /// <param name="culture">The culture.</param>
    /// <returns>The patterns, or null.</returns>
    internal static HyphenationPatternSet? Find(CultureInfo culture)
    {
        var snapshot = Volatile.Read(ref _sets);
        if (snapshot.Count == 0)
        {
            return null;
        }

        for (var current = culture; current is { Name.Length: > 0 }; current = current.Parent)
        {
            if (snapshot.TryGetValue(current.Name, out var found))
            {
                return found;
            }
        }

        return null;
    }
}
