// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes an OpenType font width.</summary>
[System.ComponentModel.TypeConverter("System.Windows.FontStretchConverter")]
public readonly record struct FontStretch
{
    /// <summary>Defines the regular OpenType width.</summary>
    private const int NormalWidth = 5;

    /// <summary>Defines the largest OpenType width.</summary>
    private const int MaximumWidth = 9;

    /// <summary>Stores stretch.</summary>
    private readonly int _stretch;

    /// <summary>Initializes a new instance of the <see cref = "FontStretch"/> struct.</summary>
    /// <param name = "stretch">The stretch value.</param>
    private FontStretch(int stretch) => _stretch = stretch - NormalWidth;

    /// <summary>Creates a font width.</summary>
    /// <param name = "stretchValue">The width between 1 and 9.</param>
    /// <returns>The font stretch.</returns>
    public static FontStretch FromOpenTypeStretch(int stretchValue)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stretchValue, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(stretchValue, MaximumWidth);
        return new(stretchValue);
    }

    /// <summary>Returns the OpenType font width.</summary>
    /// <returns>The width value.</returns>
    public int ToOpenTypeStretch() => _stretch + NormalWidth;
}
