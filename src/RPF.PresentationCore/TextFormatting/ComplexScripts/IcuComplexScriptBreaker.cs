// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace System.Windows.Media.TextFormatting;

/// <summary>Finds word boundaries with the word break iterator of the ICU library of the system, whose exports carry the major version as a suffix.</summary>
internal sealed unsafe class IcuComplexScriptBreaker : IComplexScriptBreaker
{
    /// <summary>The oldest major version of ICU that is probed.</summary>
    private const int OldestVersion = 50;

    /// <summary>The newest major version of ICU that is probed.</summary>
    private const int NewestVersion = 99;

    /// <summary>The value of <c>UBRK_WORD</c> in <c>UBreakIteratorType</c>.</summary>
    private const int WordBreakType = 1;

    /// <summary>The value <c>ubrk_following</c> returns when no boundary follows (<c>UBRK_DONE</c>).</summary>
    private const int Done = -1;

    /// <summary>The name of the library without its version.</summary>
    private const string LibraryName = "libicuuc.so";

    /// <summary>The <c>ubrk_open</c> function: type, locale, text, text length and error code in, iterator out.</summary>
    private readonly delegate* unmanaged<int, byte*, char*, int, int*, nint> _open;

    /// <summary>The <c>ubrk_close</c> function.</summary>
    private readonly delegate* unmanaged<nint, void> _close;

    /// <summary>The <c>ubrk_following</c> function: iterator and offset in, the next boundary out.</summary>
    private readonly delegate* unmanaged<nint, int, int> _following;

    /// <summary>Initializes a new instance of the <see cref="IcuComplexScriptBreaker"/> class.</summary>
    /// <param name="open">The address of <c>ubrk_open</c>.</param>
    /// <param name="close">The address of <c>ubrk_close</c>.</param>
    /// <param name="following">The address of <c>ubrk_following</c>.</param>
    private IcuComplexScriptBreaker(nint open, nint close, nint following)
    {
        _open = (delegate* unmanaged<int, byte*, char*, int, int*, nint>)open;
        _close = (delegate* unmanaged<nint, void>)close;
        _following = (delegate* unmanaged<nint, int, int>)following;
    }

    /// <inheritdoc/>
    public bool TryFindBoundaries(ReadOnlySpan<char> text, List<int> boundaries)
    {
        if (text.IsEmpty)
        {
            return true;
        }

        fixed (char* characters = text)
        fixed (byte* locale = "th\0"u8)
        {
            var status = 0;
            var iterator = _open(WordBreakType, locale, characters, text.Length, &status);
            if (iterator == 0 || status > 0)
            {
                return false;
            }

            try
            {
                var offset = _following(iterator, 0);
                while (offset != Done && offset < text.Length)
                {
                    boundaries.Add(offset);
                    offset = _following(iterator, offset);
                }

                return true;
            }
            finally
            {
                _close(iterator);
            }
        }
    }

    /// <summary>Loads the ICU library of the system, newest version first.</summary>
    /// <returns>The breaker, or null when no library with the word break functions was found.</returns>
    [UnsupportedOSPlatform("windows")]
    internal static IcuComplexScriptBreaker? TryCreate()
    {
        for (var version = NewestVersion; version >= OldestVersion; version--)
        {
            var suffix = string.Create(CultureInfo.InvariantCulture, $"_{version}");
            if (TryCreate(string.Create(CultureInfo.InvariantCulture, $"{LibraryName}.{version}"), suffix) is { } breaker)
            {
                return breaker;
            }
        }

        return TryCreate(LibraryName, string.Empty);
    }

    /// <summary>Loads a library and resolves the three functions.</summary>
    /// <param name="library">The name of the library.</param>
    /// <param name="suffix">The suffix of the exported names.</param>
    /// <returns>The breaker, or null when the library or one of the functions is missing.</returns>
    [UnsupportedOSPlatform("windows")]
    private static IcuComplexScriptBreaker? TryCreate(string library, string suffix)
    {
        if (!NativeLibrary.TryLoad(library, out var handle))
        {
            return null;
        }

        if (NativeLibrary.TryGetExport(handle, $"ubrk_open{suffix}", out var open)
            && NativeLibrary.TryGetExport(handle, $"ubrk_close{suffix}", out var close)
            && NativeLibrary.TryGetExport(handle, $"ubrk_following{suffix}", out var following))
        {
            return new(open, close, following);
        }

        NativeLibrary.Free(handle);
        return null;
    }
}
