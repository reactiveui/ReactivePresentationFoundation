// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides solid color brush behavior.</summary>
/// <param name = "color">The color value.</param>
public sealed class SolidColorBrush(Color color) : Brush
{
    /// <summary>Gets or sets the color.</summary>
    public Color Color { get; set; } = color;
}
