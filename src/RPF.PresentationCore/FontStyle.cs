// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable

namespace System.Windows;

/// <summary>Describes the slant of a font.</summary>
[System.ComponentModel.TypeConverter(typeof(FontStyleConverter))]
[Localizability(LocalizationCategory.None)]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1066", Justification = "The canonical WPF FontStyle implements only IFormattable.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve the canonical mutable integer storage field.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the canonical mutable integer storage field.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "Preserve canonical non-readonly member metadata.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1482", Justification = "The canonical hash is the private style code; callers cannot mutate the field.")]
public struct FontStyle : IFormattable
{
    /// <summary>Stores style.</summary>
    private int _style;

    /// <summary>Initializes a new instance of the <see cref = "FontStyle"/> struct.</summary>
    /// <param name = "style">The style value.</param>
    internal FontStyle(int style) => _style = style;

    /// <summary>Determines whether two styles are equal.</summary>
    /// <param name="left">The first style.</param>
    /// <param name="right">The second style.</param>
    /// <returns>Whether the styles are equal.</returns>
    public static bool operator ==(FontStyle left, FontStyle right) => left._style == right._style;

    /// <summary>Determines whether two styles differ.</summary>
    /// <param name="left">The first style.</param>
    /// <param name="right">The second style.</param>
    /// <returns>Whether the styles differ.</returns>
    public static bool operator !=(FontStyle left, FontStyle right) => left._style != right._style;

    /// <summary>Determines whether this style equals another style.</summary>
    /// <param name="obj">The style to compare.</param>
    /// <returns>Whether the styles are equal.</returns>
    public bool Equals(FontStyle obj) => this == obj;

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is FontStyle style && this == style;

    /// <inheritdoc/>
    public override int GetHashCode() => _style;

    /// <inheritdoc/>
    public override string ToString() => ConvertToString();

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical explicit implementation parameter name provider.")]
    string IFormattable.ToString(string format, IFormatProvider provider) => ConvertToString();

    /// <summary>Returns the standard style name.</summary>
    /// <returns>The name of the style.</returns>
    private string ConvertToString() => _style switch
    {
        0 => "Normal",
        1 => "Oblique",
        _ => "Italic"
    };
}
