// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 GenericTextProperties.cs, .NET Foundation MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Retains a symbol marker's formatting snapshot.</summary>
internal sealed class MarkerRunProperties : TextRunProperties
{
    /// <summary>The bit shift assigned to baseline alignment in the canonical hash.</summary>
    private const int BaselineShift = 3;

    /// <summary>The bit shift assigned to culture in the canonical hash.</summary>
    private const int CultureShift = 6;

    /// <summary>Initializes a new instance of the <see cref="MarkerRunProperties"/> class.</summary>
    /// <param name="defaults">The paragraph properties to snapshot.</param>
    /// <param name="pixelsPerDip">The initial pixel scale.</param>
    internal MarkerRunProperties(TextRunProperties defaults, double pixelsPerDip)
    {
        var face = defaults.Typeface;
        Typeface = new(new FontFamily("Wingdings"), face.Style, face.Weight, face.Stretch);
        FontRenderingEmSize = defaults.FontRenderingEmSize;
        FontHintingEmSize = defaults.FontHintingEmSize;
        TextDecorations = defaults.TextDecorations;
        ForegroundBrush = defaults.ForegroundBrush;
        BackgroundBrush = defaults.BackgroundBrush;
        BaselineAlignment = defaults.BaselineAlignment;
        CultureInfo = TextCultureMapper.GetSpecificCulture(defaults.CultureInfo);
        PixelsPerDip = pixelsPerDip;
    }

    /// <inheritdoc/>
    public override Typeface Typeface { get; }

    /// <inheritdoc/>
    public override double FontRenderingEmSize { get; }

    /// <inheritdoc/>
    public override double FontHintingEmSize { get; }

    /// <inheritdoc/>
    public override TextDecorationCollection TextDecorations { get; }

    /// <inheritdoc/>
    public override Brush ForegroundBrush { get; }

    /// <inheritdoc/>
    public override Brush BackgroundBrush { get; }

    /// <inheritdoc/>
    public override CultureInfo CultureInfo { get; }

    /// <inheritdoc/>
    [SuppressMessage("Design", "SST2306", Justification = "WPF symbol marker formatting exposes null text effects.")]
    public override TextEffectCollection TextEffects => null;

    /// <inheritdoc/>
    public override BaselineAlignment BaselineAlignment { get; }

    /// <inheritdoc/>
    public override TextRunTypographyProperties TypographyProperties => null;

    /// <inheritdoc/>
    public override NumberSubstitution NumberSubstitution => null;

    /// <inheritdoc/>
    [SuppressMessage("Correctness", "SST1473", Justification = "WPF marker properties use exact double equality, including nonreflexive NaN behavior.")]
    public override bool Equals(object obj) => obj is TextRunProperties other
        && FontRenderingEmSize == other.FontRenderingEmSize && FontHintingEmSize == other.FontHintingEmSize
        && ReferenceEquals(CultureInfo, other.CultureInfo) && Typeface.Equals(other.Typeface)
        && EqualDecorations(other.TextDecorations)
        && BaselineAlignment == other.BaselineAlignment && EqualObject(ForegroundBrush, other.ForegroundBrush)
        && EqualObject(BackgroundBrush, other.BackgroundBrush) && EqualObject(NumberSubstitution, other.NumberSubstitution);

    /// <inheritdoc/>
    public override int GetHashCode() => Typeface.GetHashCode() ^ FontRenderingEmSize.GetHashCode() ^ FontHintingEmSize.GetHashCode()
        ^ (ForegroundBrush?.GetHashCode() ?? 0) ^ (BackgroundBrush?.GetHashCode() ?? 0) ^ (TextDecorations?.GetHashCode() ?? 0)
        ^ ((int)BaselineAlignment << BaselineShift) ^ (CultureInfo.GetHashCode() << CultureShift) ^ (NumberSubstitution?.GetHashCode() ?? 0);

    /// <summary>Compares optional formatting objects without bypassing virtual equality.</summary>
    /// <param name="value">The retained snapshot value.</param>
    /// <param name="other">The comparison value.</param>
    /// <returns>Whether both values are null or the retained value considers the other equal.</returns>
    private static bool EqualObject(object value, object other) => value is null ? other is null : value.Equals(other);

    /// <summary>Compares optional decoration collections by their canonical ordered values.</summary>
    /// <param name="other">The comparison decorations.</param>
    /// <returns>Whether decorations match.</returns>
    private bool EqualDecorations(TextDecorationCollection other) => TextDecorations is null ? other is null : TextDecorations.ValueEquals(other);
}
