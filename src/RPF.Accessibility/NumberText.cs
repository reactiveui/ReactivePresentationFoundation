// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Accessibility;

/// <summary>Turns small non-negative numbers into strings without allocating, by building each string once on first use.</summary>
internal static class NumberText
{
    /// <summary>The count of numbers kept; heading levels and set positions almost never exceed it.</summary>
    private const int CachedCount = 256;

    /// <summary>The strings built so far, indexed by number.</summary>
    private static readonly string?[] Cache = new string?[CachedCount];

    /// <summary>Gets the invariant text of a number.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The text, which is shared for numbers below the cache size.</returns>
    internal static string Of(int value)
    {
        return (uint)value >= CachedCount ? value.ToString(CultureInfo.InvariantCulture) : Cache[value] ??= value.ToString(CultureInfo.InvariantCulture);
    }
}
