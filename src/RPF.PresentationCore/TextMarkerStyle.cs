// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Defines the TextMarkerStyle text and font values.</summary>
public enum TextMarkerStyle
{
    /// <summary>Identifies None.</summary>
    None = 0,

    /// <summary>Identifies Disc.</summary>
    Disc = 1,

    /// <summary>Identifies Circle.</summary>
    Circle = 2,

    /// <summary>Identifies Square.</summary>
    Square = 3,

    /// <summary>Identifies Box.</summary>
    Box = 4,

    /// <summary>Identifies LowerRoman.</summary>
    LowerRoman = 5,

    /// <summary>Identifies UpperRoman.</summary>
    UpperRoman = 6,

    /// <summary>Identifies LowerLatin.</summary>
    LowerLatin = 7,

    /// <summary>Identifies UpperLatin.</summary>
    UpperLatin = 8,

    /// <summary>Identifies Decimal.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720", Justification = "Preserve the canonical WPF Decimal text marker name.")]
    Decimal = 9,
}
