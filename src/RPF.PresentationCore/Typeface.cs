// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Identifies a font family and face.</summary>
public sealed class Typeface
{
    /// <summary>Initializes a new instance of the <see cref = "Typeface"/> class.</summary>
    /// <param name = "typefaceName">The typefaceName value.</param>
    public Typeface(string typefaceName)
        : this(new FontFamily(typefaceName), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal)
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "Typeface"/> class.</summary>
    /// <param name = "fontFamily">The fontFamily value.</param>
    /// <param name = "style">The style value.</param>
    /// <param name = "weight">The weight value.</param>
    /// <param name = "stretch">The stretch value.</param>
    public Typeface(FontFamily fontFamily, FontStyle style, FontWeight weight, FontStretch stretch)
    {
        ArgumentNullException.ThrowIfNull(fontFamily);
        FontFamily = fontFamily;
        Style = style;
        Weight = weight;
        Stretch = stretch;
    }

    /// <summary>Gets the family.</summary>
    public FontFamily FontFamily { get; }

    /// <summary>Gets the style.</summary>
    public FontStyle Style { get; }

    /// <summary>Gets the weight.</summary>
    public FontWeight Weight { get; }

    /// <summary>Gets the stretch.</summary>
    public FontStretch Stretch { get; }
}
