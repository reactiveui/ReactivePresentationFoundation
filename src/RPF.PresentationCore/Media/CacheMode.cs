// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media.Animation;
using System.Windows.Media.Converters;

namespace System.Windows.Media;

/// <summary>Describes a visual bitmap cache policy.</summary>
/// <remarks>This managed description does not create a native compositor cache.</remarks>
[TypeConverter(typeof(CacheModeConverter))]
[ValueSerializer(typeof(CacheModeValueSerializer))]
public abstract class CacheMode : Animatable
{
    /// <summary>Initializes a new instance of the <see cref="CacheMode"/> class.</summary>
    internal CacheMode()
    {
    }

    /// <summary>Copies the base values to a mutable cache mode.</summary>
    /// <returns>The independent copy.</returns>
    public new CacheMode Clone() => (CacheMode)base.Clone();

    /// <summary>Copies current effective values to a mutable cache mode.</summary>
    /// <returns>The independent copy.</returns>
    public new CacheMode CloneCurrentValue() => (CacheMode)base.CloneCurrentValue();

    /// <summary>Parses the exact WPF cache-mode token.</summary>
    /// <param name="value">The token.</param>
    /// <returns>A new cache description.</returns>
    internal static CacheMode Parse(string value) => value == "BitmapCache"
        ? new BitmapCache()
        : throw new FormatException("Invalid cache mode token.");

    /// <summary>Reports whether a scalar representation preserves the cache description.</summary>
    /// <returns>False, matching WPF cache-mode serialization.</returns>
    internal virtual bool CanSerializeToString() => false;

    /// <summary>Formats the cache description using WPF's default object representation.</summary>
    /// <param name="format">The optional format.</param>
    /// <param name="provider">The optional culture.</param>
    /// <returns>The object representation.</returns>
    internal virtual string ConvertToString(string? format, IFormatProvider? provider) => ToString()!;
}
