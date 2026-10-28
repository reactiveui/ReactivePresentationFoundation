// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Documents;

/// <summary>Defines border preferences for flow blocks.</summary>
public abstract partial class Block
{
    /// <summary>Identifies the thickness of each block border edge.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = DependencyProperty.Register(
        nameof(BorderThickness),
        typeof(Thickness),
        typeof(Block),
        new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsValidBorderThickness);

    /// <summary>Identifies the brush used for the block border.</summary>
#nullable disable annotations
    public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.Register(
        nameof(BorderBrush),
        typeof(Brush),
        typeof(Block),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
#nullable restore annotations

    /// <summary>The inclusive native limit for each block border edge.</summary>
    private const double MaximumBorderThickness = 1_000_000D;

    /// <summary>Gets or sets the thickness of each block border edge.</summary>
    public Thickness BorderThickness { get => (Thickness)GetValue(BorderThicknessProperty)!; set => SetValue(BorderThicknessProperty, value); }

    /// <summary>Gets or sets the brush used for the block border.</summary>
    public Brush? BorderBrush { get => (Brush?)GetValue(BorderBrushProperty); set => SetValue(BorderBrushProperty, value); }

    /// <summary>Checks each independent finite native border component.</summary>
    /// <param name="value">The requested border thickness.</param>
    /// <returns>Whether every edge is within the inclusive native range.</returns>
    private static bool IsValidBorderThickness(object? value) => value is Thickness border &&
        IsValidBorderComponent(border.Left) && IsValidBorderComponent(border.Top) &&
        IsValidBorderComponent(border.Right) && IsValidBorderComponent(border.Bottom);

    /// <summary>Checks the finite inclusive native range.</summary>
    /// <param name="value">The requested edge thickness.</param>
    /// <returns>Whether the edge is accepted.</returns>
    private static bool IsValidBorderComponent(double value) => value >= 0 && value <= MaximumBorderThickness;
}
