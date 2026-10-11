// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>
/// Orders and compares compound file element names. Names keep their casing but compare case-insensitively,
/// matching the native compound file API. Ordering follows the directory rule: shorter names first, then by upper-cased characters.
/// </summary>
internal sealed class CompoundFileNameComparer : IComparer<string>, IEqualityComparer<string>
{
    /// <summary>The shared comparer instance.</summary>
    internal static readonly CompoundFileNameComparer Instance = new();

    /// <summary>The first character of the reserved name range.</summary>
    private const char FirstReservedCharacter = '\x0001';

    /// <summary>The last character of the reserved name range.</summary>
    private const char LastReservedCharacter = '\x001F';

    /// <inheritdoc />
    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        if (x is null)
        {
            return -1;
        }

        if (y is null)
        {
            return 1;
        }

        var lengthDifference = x.Length - y.Length;
        if (lengthDifference != 0)
        {
            return lengthDifference;
        }

        for (var i = 0; i < x.Length; i++)
        {
            var left = char.ToUpperInvariant(x[i]);
            var right = char.ToUpperInvariant(y[i]);
            if (left != right)
            {
                return left < right ? -1 : 1;
            }
        }

        return 0;
    }

    /// <inheritdoc />
    public bool Equals(string? x, string? y) => string.Equals(x, y, StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc />
    public int GetHashCode(string obj) => StringComparer.OrdinalIgnoreCase.GetHashCode(obj);

    /// <summary>Determines whether a name can be used for a new element.</summary>
    /// <param name="name">The candidate name, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the name has one to <see cref="CompoundFileConstants.MaxNameCharacters"/> characters and none of the forbidden characters.</returns>
    internal static bool IsValidElementName(string? name)
    {
        if (string.IsNullOrEmpty(name) || name.Length > CompoundFileConstants.MaxNameCharacters)
        {
            return false;
        }

        foreach (var character in name)
        {
            if (character is '/' or '\\' or ':' or '!' or '\0')
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether a name lies in the reserved range, which enumerations hide.</summary>
    /// <param name="name">The element name.</param>
    /// <returns><see langword="true"/> when the first character is in the range U+0001 to U+001F.</returns>
    internal static bool IsReservedName(string name) => name.Length > 0 && name[0] >= FirstReservedCharacter && name[0] <= LastReservedCharacter;
}
