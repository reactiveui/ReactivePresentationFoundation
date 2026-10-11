// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 CultureMapper.cs, .NET Foundation MIT license.
using System.Globalization;

namespace System.Windows.Media.TextFormatting;

/// <summary>Maps formatter cultures to specific cultures, caching the last input by identity.</summary>
internal static class TextCultureMapper
{
    /// <summary>The canonical fallback used for null, invariant or unmappable cultures.</summary>
    private static readonly CultureInfo FallbackCulture = CultureInfo.InvariantCulture;

    /// <summary>The atomically published immutable last culture mapping.</summary>
    private static CultureMap? _cached;

    /// <summary>Returns a specific culture suitable for text formatting.</summary>
    /// <param name="culture">The caller's culture, which may be null.</param>
    /// <returns>The original specific culture, a mapped neutral culture or the invariant fallback.</returns>
    internal static CultureInfo GetSpecificCulture(CultureInfo? culture)
    {
        if (culture is null)
        {
            return FallbackCulture;
        }

        var cached = System.Threading.Volatile.Read(ref _cached);
        if (cached is not null && ReferenceEquals(cached.Original, culture))
        {
            return cached.Specific;
        }

        var specific = Map(culture);
        System.Threading.Volatile.Write(ref _cached, new(culture, specific));
        return specific;
    }

    /// <summary>Performs WPF's neutral-culture mapping with its invariant fallback.</summary>
    /// <param name="culture">The nonnull caller culture.</param>
    /// <returns>A specific culture.</returns>
    private static CultureInfo Map(CultureInfo culture)
    {
        if (ReferenceEquals(culture, CultureInfo.InvariantCulture))
        {
            return FallbackCulture;
        }

        if (!culture.IsNeutralCulture)
        {
            return culture;
        }

        if (!string.IsNullOrEmpty(culture.Name))
        {
            try
            {
                var specific = CultureInfo.CreateSpecificCulture(culture.Name);
                return CultureInfo.GetCultureInfoByIetfLanguageTag(specific.IetfLanguageTag);
            }
            catch (ArgumentException)
            {
                return FallbackCulture;
            }
        }

        return FallbackCulture;
    }

    /// <summary>Retains an immutable culture mapping for safe concurrent publication.</summary>
    /// <param name="original">The caller's original culture.</param>
    /// <param name="specific">The mapped specific culture.</param>
    private sealed class CultureMap(CultureInfo original, CultureInfo specific)
    {
        /// <summary>Gets the caller's original culture.</summary>
        internal CultureInfo Original { get; } = original;

        /// <summary>Gets the mapped specific culture.</summary>
        internal CultureInfo Specific { get; } = specific;
    }
}
