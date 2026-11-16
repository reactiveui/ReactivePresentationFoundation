// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Describes how a run of text is shaped: its direction and its OpenType features.</summary>
/// <param name="IsRightToLeft">Whether the run is shaped from right to left, or null to let the backend choose from the text.</param>
/// <param name="Features">
/// The OpenType features to apply, as comma-separated HarfBuzz feature strings such as <c>dlig,ss01,salt=2</c>, or null for the defaults of the font.
/// </param>
public readonly record struct TextShapingOptions(bool? IsRightToLeft, string? Features)
{
    /// <summary>Gets a value indicating whether the options leave both the direction and the features to the backend.</summary>
    public bool IsDefault => IsRightToLeft is null && string.IsNullOrEmpty(Features);
}
