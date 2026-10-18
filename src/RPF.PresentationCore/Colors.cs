// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides colors behavior.</summary>
public sealed partial class Colors
{
    /// <summary>The opaque alpha and maximum RGB channel value.</summary>
    private const byte MaximumChannelValue = byte.MaxValue;

    /// <summary>Initializes a new instance of the <see cref="Colors"/> class.</summary>
    private Colors()
    {
    }

    /// <summary>Gets the transparent.</summary>
    public static Color Transparent => new(0, MaximumChannelValue, MaximumChannelValue, MaximumChannelValue);

    /// <summary>Gets the white.</summary>
    public static Color White => new(MaximumChannelValue, MaximumChannelValue, MaximumChannelValue, MaximumChannelValue);

    /// <summary>Gets the black.</summary>
    public static Color Black => new(MaximumChannelValue, 0, 0, 0);

    /// <summary>Gets the red.</summary>
    public static Color Red => new(MaximumChannelValue, MaximumChannelValue, 0, 0);
}
