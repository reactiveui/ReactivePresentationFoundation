// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes the slant of a font.</summary>
[System.ComponentModel.TypeConverter("System.Windows.FontStyleConverter")]
public readonly record struct FontStyle
{
    /// <summary>Defines the oblique style code.</summary>
    internal const byte ObliqueStyle = 2;

    /// <summary>Stores style.</summary>
    private readonly byte _style;

    /// <summary>Initializes a new instance of the <see cref = "FontStyle"/> struct.</summary>
    /// <param name = "style">The style value.</param>
    internal FontStyle(byte style) => _style = style;

    /// <inheritdoc/>
    public override string ToString() => _style switch
    {
        1 => "Italic",
        ObliqueStyle => "Oblique",
        _ => "Normal"
    };
}
