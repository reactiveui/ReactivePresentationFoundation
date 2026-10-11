// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Identifies a retained font without formatting a temporary lookup string.</summary>
/// <param name="Family">The requested or logical fallback family.</param>
/// <param name="Weight">The requested OpenType weight or normalized fallback boldness.</param>
/// <param name="Style">The existing font-style name or normalized fallback slant.</param>
/// <param name="Stretch">The requested OpenType stretch or normalized fallback width.</param>
/// <param name="IsFallback">Whether this identity belongs to the bounded fallback groups.</param>
internal readonly record struct FontFaceKey(string Family, int Weight, string Style, int Stretch, bool IsFallback)
{
    /// <summary>Checks the same case-insensitive family and style identity as the former string key.</summary>
    /// <param name="other">The candidate identity.</param>
    /// <returns>Whether both keys select the same retained entry.</returns>
    public bool Equals(FontFaceKey other) => Weight == other.Weight
        && Stretch == other.Stretch && IsFallback == other.IsFallback
        && StringComparer.OrdinalIgnoreCase.Equals(Family, other.Family)
        && StringComparer.OrdinalIgnoreCase.Equals(Style, other.Style);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(
        StringComparer.OrdinalIgnoreCase.GetHashCode(Family),
        Weight,
        StringComparer.OrdinalIgnoreCase.GetHashCode(Style),
        Stretch,
        IsFallback);

    /// <summary>Captures the existing requested identity using shared font-style names.</summary>
    /// <param name="request">The requested font.</param>
    /// <returns>The exact requested cache identity.</returns>
    internal static FontFaceKey Requested(Typeface request) => new(
        request.FontFamily.Source,
        request.Weight.ToOpenTypeWeight(),
        request.Style.ToString(),
        request.Stretch.ToOpenTypeStretch(),
        false);

    /// <summary>Captures the existing family, boldness, and slant fallback group.</summary>
    /// <param name="logicalFamily">The existing logical family category.</param>
    /// <param name="bold">Whether the requested weight meets the bold threshold.</param>
    /// <param name="italic">Whether the requested style is nonupright.</param>
    /// <returns>The normalized fallback cache identity.</returns>
    internal static FontFaceKey Fallback(string logicalFamily, bool bold, bool italic) => new(
        logicalFamily,
        bold ? 1 : 0,
        italic ? "Italic" : "Normal",
        0,
        true);
}
