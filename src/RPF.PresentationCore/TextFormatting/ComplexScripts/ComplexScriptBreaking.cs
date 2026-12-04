// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Finds the places inside runs of Thai, Lao, Khmer and Myanmar text where a dictionary allows a line to break, through the breaker of the platform.</summary>
internal static class ComplexScriptBreaking
{
    /// <summary>The first Thai character.</summary>
    private const int ThaiFirst = 0x0E01;

    /// <summary>The last Thai character that takes part in words (the Thai block ends at U+0E7F; the last assigned character is U+0E5B).</summary>
    private const int ThaiLast = 0x0E5B;

    /// <summary>The first Lao character.</summary>
    private const int LaoFirst = 0x0E81;

    /// <summary>The last Lao character.</summary>
    private const int LaoLast = 0x0EDF;

    /// <summary>The first Myanmar character.</summary>
    private const int MyanmarFirst = 0x1000;

    /// <summary>The last character of the Myanmar block.</summary>
    private const int MyanmarLast = 0x109F;

    /// <summary>The first Khmer character.</summary>
    private const int KhmerFirst = 0x1780;

    /// <summary>The last character of the Khmer block.</summary>
    private const int KhmerLast = 0x17FF;

    /// <summary>The first character of the Khmer symbols.</summary>
    private const int KhmerSymbolsFirst = 0x19E0;

    /// <summary>The last character of the Khmer symbols.</summary>
    private const int KhmerSymbolsLast = 0x19FF;

    /// <summary>The first character of Myanmar Extended-B.</summary>
    private const int MyanmarExtendedBFirst = 0xA9E0;

    /// <summary>The last character of Myanmar Extended-B.</summary>
    private const int MyanmarExtendedBLast = 0xA9FF;

    /// <summary>The first character of Myanmar Extended-A.</summary>
    private const int MyanmarExtendedAFirst = 0xAA60;

    /// <summary>The last character of Myanmar Extended-A.</summary>
    private const int MyanmarExtendedALast = 0xAA7F;

    /// <summary>The number of values of one range in <see cref="Ranges"/>: its first and its last character.</summary>
    private const int RangeWidth = 2;

    /// <summary>The first and the last character of each script that is broken with a dictionary.</summary>
    private static readonly char[] Ranges =
    [
        (char)ThaiFirst, (char)ThaiLast, (char)LaoFirst, (char)LaoLast, (char)MyanmarFirst, (char)MyanmarLast, (char)KhmerFirst, (char)KhmerLast,
        (char)KhmerSymbolsFirst, (char)KhmerSymbolsLast, (char)MyanmarExtendedBFirst, (char)MyanmarExtendedBLast, (char)MyanmarExtendedAFirst, (char)MyanmarExtendedALast,
    ];

    /// <summary>The breaker of the platform, created on first use.</summary>
    private static readonly Lazy<IComplexScriptBreaker> PlatformBreaker = new(CreatePlatformBreaker);

    /// <summary>Gets or sets the breaker that replaces the one of the platform, or null to use the platform's. Tests set it.</summary>
    internal static IComplexScriptBreaker? Override { get; set; }

    /// <summary>Gets the breaker in use.</summary>
    internal static IComplexScriptBreaker Current => Override ?? PlatformBreaker.Value;

    /// <summary>Gets whether a character belongs to a script that is broken with a dictionary: Thai, Lao, Khmer and Myanmar.</summary>
    /// <param name="character">The character.</param>
    /// <returns>True for a character of those scripts.</returns>
    internal static bool IsComplexScript(char character)
    {
        for (var index = 0; index < Ranges.Length; index += RangeWidth)
        {
            if (character >= Ranges[index] && character <= Ranges[index + 1])
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the offsets of a text before which a dictionary allows a break.</summary>
    /// <param name="text">The text of a segment.</param>
    /// <returns>The offsets in ascending order, or null when the text has none.</returns>
    internal static int[]? FindBoundaries(string text)
    {
        List<int>? boundaries = null;
        var position = 0;
        while (position < text.Length)
        {
            if (!IsComplexScript(text[position]))
            {
                position++;
                continue;
            }

            var end = position + 1;
            while (end < text.Length && IsComplexScript(text[end]))
            {
                end++;
            }

            boundaries ??= [];
            AddRunBoundaries(text.AsSpan(position, end - position), position, boundaries);
            position = end;
        }

        return boundaries is { Count: > 0 } ? [.. boundaries] : null;
    }

    /// <summary>Creates the breaker of the operating system.</summary>
    /// <returns>The breaker, or the one that breaks between clusters when the system has none.</returns>
    private static IComplexScriptBreaker CreatePlatformBreaker()
    {
        if (OperatingSystem.IsWindows())
        {
            return UniscribeComplexScriptBreaker.Instance;
        }

        return OperatingSystem.IsMacOS()
            ? CoreFoundationComplexScriptBreaker.Instance
            : IcuComplexScriptBreaker.TryCreate() ?? (IComplexScriptBreaker)ClusterComplexScriptBreaker.Instance;
    }

    /// <summary>Adds the boundaries of one run of complex script text, falling back to the boundaries between clusters when the breaker cannot analyze it.</summary>
    /// <param name="run">The run.</param>
    /// <param name="offset">The offset of the run in the text of the segment.</param>
    /// <param name="boundaries">Receives the boundaries as offsets in the text of the segment.</param>
    private static void AddRunBoundaries(ReadOnlySpan<char> run, int offset, List<int> boundaries)
    {
        var first = boundaries.Count;
        if (!TryFind(Current, run, boundaries))
        {
            boundaries.RemoveRange(first, boundaries.Count - first);
            _ = ClusterComplexScriptBreaker.Instance.TryFindBoundaries(run, boundaries);
        }

        for (var index = first; index < boundaries.Count; index++)
        {
            boundaries[index] += offset;
        }
    }

    /// <summary>Asks a breaker for the boundaries of a run, treating a failure of the native library as a breaker that cannot analyze the text.</summary>
    /// <param name="breaker">The breaker.</param>
    /// <param name="run">The run.</param>
    /// <param name="boundaries">Receives the boundaries.</param>
    /// <returns>Whether the breaker analyzed the run.</returns>
    private static bool TryFind(IComplexScriptBreaker breaker, ReadOnlySpan<char> run, List<int> boundaries)
    {
        try
        {
            return breaker.TryFindBoundaries(run, boundaries);
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or InvalidOperationException)
        {
            return false;
        }
    }
}
