// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13, licensed under the .NET Foundation MIT license.

using System.Diagnostics.CodeAnalysis;
using System.IO.Packaging;

namespace System.Windows.Media;

/// <summary>Canonicalizes the family references used for font-family value equality.</summary>
internal static class FontFamilyIdentity
{
    /// <summary>The maximum number of family references considered by WPF.</summary>
    private const int MaximumFamilies = 32;

    /// <summary>The length of an escaped comma in a friendly name.</summary>
    private const int EscapedCommaLength = 2;

    /// <summary>The multiplier used by the WPF font-cache hash.</summary>
    private const int HashMultiplier = 101;

    /// <summary>The scrambling multiplier used by the WPF font-cache hash.</summary>
    private const int HashScrambler = 314_159_269;

    /// <summary>The unsigned modulus used by the WPF font-cache hash.</summary>
    private const uint HashPrime = 1_000_000_007;

    /// <summary>Compares two named family references.</summary>
    /// <param name="left">The first source string.</param>
    /// <param name="leftBase">The first base URI.</param>
    /// <param name="right">The second source string.</param>
    /// <param name="rightBase">The second base URI.</param>
    /// <returns>Whether their canonical references are equal.</returns>
    internal static bool Equals(string left, Uri? leftBase, string right, Uri? rightBase)
    {
        if (left == right && leftBase == rightBase)
        {
            return true;
        }

        var leftReferences = Canonicalize(left, leftBase);
        var rightReferences = Canonicalize(right, rightBase);
        return leftReferences.AsSpan().SequenceEqual(rightReferences);
    }

    /// <summary>Gets a single explicit font location and canonical family name, when available.</summary>
    /// <param name="source">The family source.</param>
    /// <param name="baseUri">The optional base URI.</param>
    /// <param name="location">The explicit font location.</param>
    /// <param name="familyName">The canonical family name.</param>
    /// <returns>Whether one explicit location was found.</returns>
    internal static bool TryGetSingleLocation(string source, Uri? baseUri, out Uri? location, out string? familyName)
    {
        var references = Canonicalize(source, baseUri);
        if (references.Length == 1 && references[0].Location is { } resolved && references[0].FamilyName.Length != 0)
        {
            location = resolved;
            familyName = references[0].FamilyName;
            return true;
        }

        location = null;
        familyName = null;
        return false;
    }

    /// <summary>Gets the canonical references of a family source, in order.</summary>
    /// <param name="source">The family source.</param>
    /// <param name="baseUri">The optional base URI.</param>
    /// <returns>For each reference its font location or default-folder file name, both null for a bare family name, and its upper-case family name, empty when unresolvable.</returns>
    internal static (Uri? Location, string? FileName, string FamilyName)[] GetReferences(string source, Uri? baseUri)
    {
        var references = Canonicalize(source, baseUri);
        var result = new (Uri? Location, string? FileName, string FamilyName)[references.Length];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = (references[i].Location, references[i].FileName, references[i].FamilyName);
        }

        return result;
    }

    /// <summary>Computes the WPF font-family identifier hash.</summary>
    /// <param name="source">The source string.</param>
    /// <param name="baseUri">The base URI.</param>
    /// <returns>The canonical reference hash.</returns>
    internal static int GetHashCode(string source, Uri? baseUri)
    {
        unchecked
        {
            var hash = 1;
            foreach (var reference in Canonicalize(source, baseUri))
            {
                hash = (hash * HashMultiplier) + reference.GetHashCode();
            }

            return Scramble(hash);
        }
    }

    /// <summary>Splits a friendly name into canonical references.</summary>
    /// <param name="source">The friendly name.</param>
    /// <param name="baseUri">The base URI.</param>
    /// <returns>The canonical references.</returns>
    [SuppressMessage("Style", "SST1442", Justification = "The branching follows WPF's friendly-name tokenization rules.")]
    [SuppressMessage("Style", "SST1443", Justification = "The loops follow WPF's friendly-name tokenization rules.")]
    [SuppressMessage("Style", "RCS1239", Justification = "The parser advances the position according to the WPF token grammar.")]
    private static CanonicalReference[] Canonicalize(string source, Uri? baseUri)
    {
        List<CanonicalReference> references = [];
        var position = 0;
        while (position < source.Length && references.Count < MaximumFamilies)
        {
            while (position < source.Length && char.IsWhiteSpace(source[position]))
            {
                position++;
            }

            var start = position;
            while (position < source.Length && source[position] != '\0')
            {
                if (source[position] != ',')
                {
                    position++;
                }
                else if (position + 1 < source.Length && source[position + 1] == ',')
                {
                    position += EscapedCommaLength;
                }
                else
                {
                    break;
                }
            }

            var end = position;
            while (end > start && char.IsWhiteSpace(source[end - 1]))
            {
                end--;
            }

            if (end > start)
            {
                var token = source[start..end].Replace(",,", ",", StringComparison.Ordinal);
                references.Add(CanonicalReference.Create(token, baseUri));
            }

            position++;
        }

        return [.. references];
    }

    /// <summary>Returns whether a location denotes a file in the default font folder.</summary>
    /// <param name="location">The escaped location.</param>
    /// <returns>Whether it denotes the default font folder.</returns>
    [SuppressMessage("Style", "SST1442", Justification = "The checks preserve WPF's default-font location rules.")]
    [SuppressMessage("Style", "SST1443", Justification = "The checks preserve WPF's default-font location rules.")]
    [SuppressMessage("Style", "SST1202", Justification = "The location helpers follow the canonicalization routine that uses them.")]
    internal static bool IsDefaultFontLocation(string location)
    {
        if (location.Length == 0 || location[0] == '#')
        {
            return true;
        }

        var length = location.IndexOf('#');
        if (length < 0)
        {
            length = location.Length;
        }

        for (var i = 0; i < length; i++)
        {
            var character = location[i];
            if (character == '%')
            {
                character = Uri.HexUnescape(location, ref i);
                i--;
            }

            if (character < ' ' || "\"<>|:*?/\\".Contains(character, StringComparison.Ordinal))
            {
                return false;
            }
        }

        if (location[0] == '.')
        {
            var i = 1;
            while (i < length && location[i] == '.')
            {
                i++;
            }

            while (i < length && char.IsWhiteSpace(location[i]))
            {
                i++;
            }

            if (i == length)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks whether WPF permits enumeration relative to a base URI.</summary>
    /// <param name="baseUri">The base URI.</param>
    /// <returns>Whether the URI can be used for relative font references.</returns>
    internal static bool IsEnumerableBase(Uri baseUri)
    {
        if (baseUri.IsFile)
        {
            return true;
        }

        if (!string.Equals(baseUri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase)
            || !Uri.TryCreate(baseUri, "X", out var fileUri))
        {
            return false;
        }

        var packageUri = PackUriHelper.GetPackageUri(fileUri);
        return string.Equals(packageUri.GetComponents(UriComponents.AbsoluteUri, UriFormat.UriEscaped), "application:///", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Applies the WPF font-cache hash scrambling operation.</summary>
    /// <param name="hash">The hash to scramble.</param>
    /// <returns>The scrambled hash.</returns>
    private static int Scramble(int hash) => (int)(unchecked((uint)(HashScrambler * hash)) % HashPrime);

    /// <summary>A canonical family name and its optional font location.</summary>
    /// <param name="Location">The absolute location, if any.</param>
    /// <param name="FileName">The default-font folder filename, if any.</param>
    /// <param name="FamilyName">The unescaped, normalized family name.</param>
    private readonly record struct CanonicalReference(Uri? Location, string? FileName, string FamilyName)
    {
        /// <inheritdoc/>
        public override int GetHashCode()
        {
            if (Location is null && FileName is null)
            {
                return FamilyName.GetHashCode();
            }

            unchecked
            {
                var hash = Location?.GetHashCode() ?? FileName!.GetHashCode();
                return Scramble((hash * HashMultiplier) + FamilyName.GetHashCode());
            }
        }

        /// <summary>Creates a canonical reference from a friendly-name token.</summary>
        /// <param name="token">The friendly-name token.</param>
        /// <param name="baseUri">The base URI.</param>
        /// <returns>The canonical reference, or an unresolved reference.</returns>
        [SuppressMessage("Style", "SST1442", Justification = "The branches preserve WPF's URI resolution rules.")]
        internal static CanonicalReference Create(string token, Uri? baseUri)
        {
            var separator = token.IndexOf('#');
            var location = separator < 0 ? null : token[..separator];
            var family = separator < 0 ? token : token[(separator + 1)..];
            if (family.Length == 0)
            {
                return new(null, null, string.Empty);
            }

            family = family.ToUpperInvariant();
            if (string.IsNullOrEmpty(location))
            {
                return new(null, null, Uri.UnescapeDataString(family));
            }

            if (IsDefaultFontLocation(location))
            {
                return new(null, location, Uri.UnescapeDataString(family));
            }

            if (Uri.TryCreate(location, UriKind.RelativeOrAbsolute, out var absolute) && absolute.IsAbsoluteUri)
            {
                return absolute.IsFile ? new(absolute, null, Uri.UnescapeDataString(family)) : new(null, null, string.Empty);
            }

            return baseUri is not null && IsEnumerableBase(baseUri) && Uri.TryCreate(baseUri, location, out absolute)
                ? new(absolute, null, Uri.UnescapeDataString(family))
                : new(null, null, string.Empty);
        }
    }
}
