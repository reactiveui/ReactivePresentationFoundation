// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Value semantics adapted from dotnet/wpf v10.0.13 under the .NET Foundation MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Identifies a font family and face.</summary>
public class Typeface
{
    /// <summary>The multiplier used by the WPF font-cache hash.</summary>
    private const int HashMultiplier = 101;

    /// <summary>The scrambling multiplier used by the WPF font-cache hash.</summary>
    private const int HashScrambler = 314_159_269;

    /// <summary>The unsigned modulus used by the WPF font-cache hash.</summary>
    private const uint HashPrime = 1_000_000_007;

    /// <summary>The default fallback family used by the four-argument constructor.</summary>
    private static readonly FontFamily GlobalUiFamily = new("#GLOBAL USER INTERFACE");

    /// <summary>The optional fallback family participating in value equality.</summary>
    private readonly FontFamily _fallbackFontFamily;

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
        : this(fontFamily, style, weight, stretch, GlobalUiFamily)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Typeface"/> class.</summary>
    /// <param name="fontFamily">The requested family.</param>
    /// <param name="style">The requested style.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="stretch">The requested stretch.</param>
    /// <param name="fallbackFontFamily">The fallback family, or null to omit an explicit fallback.</param>
    public Typeface(FontFamily fontFamily, FontStyle style, FontWeight weight, FontStretch stretch, FontFamily fallbackFontFamily)
    {
        ArgumentNullException.ThrowIfNull(fontFamily);
        FontFamily = fontFamily;
        Style = style;
        Weight = weight;
        Stretch = stretch;
        _fallbackFontFamily = fallbackFontFamily;
    }

    /// <summary>Gets the family.</summary>
    public FontFamily FontFamily { get; }

    /// <summary>Gets the style.</summary>
    public FontStyle Style { get; }

    /// <summary>Gets the weight.</summary>
    public FontWeight Weight { get; }

    /// <summary>Gets the stretch.</summary>
    public FontStretch Stretch { get; }

    /// <inheritdoc/>
    /// <param name="o">The object to compare with this typeface.</param>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF names this public parameter o.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF names this public parameter o.")]
    public override bool Equals(object o) => o is Typeface other
        && Style == other.Style && Weight == other.Weight && Stretch == other.Stretch
        && FontFamily.Equals(other.FontFamily)
        && (_fallbackFontFamily is null || other._fallbackFontFamily is null
            ? ReferenceEquals(_fallbackFontFamily, other._fallbackFontFamily)
            : _fallbackFontFamily.Equals(other._fallbackFontFamily));

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = FontFamily.GetHashCode();
            if (_fallbackFontFamily is not null)
            {
                hash = (hash * HashMultiplier) + _fallbackFontFamily.GetHashCode();
            }

            hash = (hash * HashMultiplier) + Style.GetHashCode();
            hash = (hash * HashMultiplier) + Weight.GetHashCode();
            hash = (hash * HashMultiplier) + Stretch.GetHashCode();
            return (int)((uint)(HashScrambler * hash) % HashPrime);
        }
    }
}
