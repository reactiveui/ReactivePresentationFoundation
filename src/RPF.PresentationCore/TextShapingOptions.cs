// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Describes how a run of text is shaped: its direction, its language, its OpenType features and its metrics mode.</summary>
/// <param name="IsRightToLeft">Whether the run is shaped from right to left, or null to let the backend choose from the text.</param>
/// <param name="Features">
/// The OpenType features to apply, as comma-separated HarfBuzz feature strings such as <c>dlig,ss01,salt=2</c>, or null for the defaults of the font.
/// </param>
public readonly record struct TextShapingOptions(bool? IsRightToLeft, string? Features)
{
    /// <summary>Gets the BCP 47 language tag of the run, which selects language specific glyph forms (OpenType <c>locl</c>) and fallback fonts, or null for the language of the text.</summary>
    public string? Language { get; init; }

    /// <summary>
    /// Gets the display scale of a run that is measured with <c>TextFormattingMode.Display</c> metrics: every advance is rounded to whole device pixels at this
    /// scale. Zero or less selects ideal metrics.
    /// </summary>
    public double DisplayPixelsPerDip { get; init; }

    /// <summary>Gets a value indicating whether the options leave the direction, the language, the features and the metrics mode to the backend.</summary>
    public bool IsDefault => !HasDirectionOrFeatures && Language is null && DisplayPixelsPerDip <= 0;

    /// <summary>Gets a value indicating whether the options force a direction or select features.</summary>
    internal bool HasDirectionOrFeatures => IsRightToLeft is not null || !string.IsNullOrEmpty(Features);
}
