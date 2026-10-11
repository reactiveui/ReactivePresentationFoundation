// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using static System.Windows.Media.TextFormatting.CoreFoundationComplexScriptBreaker.NativeMethods;

namespace System.Windows.Media.TextFormatting;

/// <summary>Finds the word boundaries of Thai, Lao, Khmer and Myanmar text with <c>CFStringTokenizer</c> of CoreFoundation, whose word boundary unit uses the dictionaries of the system.</summary>
[SupportedOSPlatform("macos")]
internal sealed unsafe partial class CoreFoundationComplexScriptBreaker : IComplexScriptBreaker
{
    /// <summary>The value of <c>kCFStringTokenizerUnitWordBoundary</c>, which finds the boundaries of words as the break iterators of the system do.</summary>
    private const nuint UnitWordBoundary = 4;

    /// <summary>The token type that means no token follows (<c>kCFStringTokenizerTokenNone</c>).</summary>
    private const nuint NoToken = 0;

    /// <summary>Gets the only instance.</summary>
    internal static CoreFoundationComplexScriptBreaker Instance { get; } = new();

    /// <inheritdoc/>
    public bool TryFindBoundaries(ReadOnlySpan<char> text, List<int> boundaries)
    {
        if (text.IsEmpty)
        {
            return true;
        }

        fixed (char* characters = text)
        {
            var value = CFStringCreateWithCharacters(0, characters, text.Length);
            if (value == 0)
            {
                return false;
            }

            try
            {
                return Tokenize(value, text.Length, boundaries);
            }
            finally
            {
                CFRelease(value);
            }
        }
    }

    /// <summary>Walks the word tokens of a string and records where each starts.</summary>
    /// <param name="value">The string.</param>
    /// <param name="length">The number of characters of the string.</param>
    /// <param name="boundaries">Receives the starts of the tokens after the first one.</param>
    /// <returns>Whether a tokenizer could be created.</returns>
    private static bool Tokenize(nint value, int length, List<int> boundaries)
    {
        var locale = CFLocaleCopyCurrent();
        var tokenizer = CFStringTokenizerCreate(0, value, new(0, length), UnitWordBoundary, locale);
        if (tokenizer == 0)
        {
            CFRelease(locale);
            return false;
        }

        try
        {
            while (CFStringTokenizerAdvanceToNextToken(tokenizer) != NoToken)
            {
                var start = (int)CFStringTokenizerGetCurrentTokenRange(tokenizer).Location;
                if (start > 0 && start < length && (boundaries.Count == 0 || boundaries[^1] < start))
                {
                    boundaries.Add(start);
                }
            }

            return true;
        }
        finally
        {
            CFRelease(tokenizer);
            CFRelease(locale);
        }
    }

    /// <summary>The functions of CoreFoundation that the breaker calls.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>The path of the CoreFoundation framework.</summary>
        private const string Library = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

        /// <summary>Creates a string from UTF-16 characters (<c>CFStringCreateWithCharacters</c>).</summary>
        /// <param name="allocator">The allocator, zero for the default one.</param>
        /// <param name="characters">The characters.</param>
        /// <param name="count">The number of characters.</param>
        /// <returns>The string, or zero.</returns>
        [LibraryImport(Library)]
        internal static partial nint CFStringCreateWithCharacters(nint allocator, char* characters, nint count);

        /// <summary>Gets the current locale (<c>CFLocaleCopyCurrent</c>).</summary>
        /// <returns>The locale, which the caller releases.</returns>
        [LibraryImport(Library)]
        internal static partial nint CFLocaleCopyCurrent();

        /// <summary>Creates a tokenizer for a range of a string (<c>CFStringTokenizerCreate</c>).</summary>
        /// <param name="allocator">The allocator, zero for the default one.</param>
        /// <param name="value">The string.</param>
        /// <param name="range">The range to tokenize.</param>
        /// <param name="options">The unit of the tokens.</param>
        /// <param name="locale">The locale.</param>
        /// <returns>The tokenizer, or zero.</returns>
        [LibraryImport(Library)]
        internal static partial nint CFStringTokenizerCreate(nint allocator, nint value, CFRange range, nuint options, nint locale);

        /// <summary>Moves a tokenizer to the next token (<c>CFStringTokenizerAdvanceToNextToken</c>).</summary>
        /// <param name="tokenizer">The tokenizer.</param>
        /// <returns>The type of the token, zero when there is none.</returns>
        [LibraryImport(Library)]
        internal static partial nuint CFStringTokenizerAdvanceToNextToken(nint tokenizer);

        /// <summary>Gets the range of the current token (<c>CFStringTokenizerGetCurrentTokenRange</c>).</summary>
        /// <param name="tokenizer">The tokenizer.</param>
        /// <returns>The range.</returns>
        [LibraryImport(Library)]
        internal static partial CFRange CFStringTokenizerGetCurrentTokenRange(nint tokenizer);

        /// <summary>Releases an object (<c>CFRelease</c>).</summary>
        /// <param name="value">The object.</param>
        [LibraryImport(Library)]
        internal static partial void CFRelease(nint value);

        /// <summary>The native <c>CFRange</c> structure.</summary>
        /// <param name="Location">The index of the first character.</param>
        /// <param name="Length">The number of characters.</param>
        [StructLayout(LayoutKind.Sequential)]
        internal readonly record struct CFRange(long Location, long Length);
    }
}
