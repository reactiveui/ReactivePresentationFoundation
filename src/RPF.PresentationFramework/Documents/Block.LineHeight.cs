// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Documents;

/// <summary>Defines inherited line-box sizing for flow content and text controls.</summary>
public abstract partial class Block
{
    /// <summary>Identifies the height of each generated line box.</summary>
#nullable disable annotations
    public static readonly DependencyProperty LineHeightProperty = DependencyProperty.RegisterAttached(
        nameof(LineHeight),
        typeof(double),
        typeof(Block),
        new FrameworkPropertyMetadata(
            double.NaN,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits),
        IsValidLineHeight);

    /// <summary>Identifies how generated line boxes are stacked.</summary>
    public static readonly DependencyProperty LineStackingStrategyProperty = DependencyProperty.RegisterAttached(
        nameof(LineStackingStrategy),
        typeof(LineStackingStrategy),
        typeof(Block),
        new FrameworkPropertyMetadata(
            LineStackingStrategy.MaxHeight,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits),
        IsValidLineStackingStrategy);
#nullable restore annotations

    /// <summary>Defines the number of WPF text ideal units in a device-independent pixel.</summary>
    private const int LineHeightIdealUnitsPerDip = 300;

    /// <summary>Defines the exact WPF PTS maximum font size used to validate line height.</summary>
    private const int MaximumLineHeight = 160_000;

    /// <summary>Gets or sets the height of each generated line box.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double LineHeight { get => (double)GetValue(LineHeightProperty)!; set => SetValue(LineHeightProperty, value); }

    /// <summary>Gets or sets how generated line boxes are stacked.</summary>
    public LineStackingStrategy LineStackingStrategy { get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty)!; set => SetValue(LineStackingStrategyProperty, value); }

    /// <summary>Writes an element's attached line height.</summary>
    /// <param name="element">The element whose line height is set.</param>
    /// <param name="value">The line height, or NaN to use automatic line height.</param>
#nullable disable annotations
    public static void SetLineHeight(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(LineHeightProperty, value);
    }

    /// <summary>Reads an element's attached line height.</summary>
    /// <param name="element">The element whose line height is read.</param>
    /// <returns>The effective line height.</returns>
    [TypeConverter(typeof(LengthConverter))]
    public static double GetLineHeight(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(LineHeightProperty)!;
    }

    /// <summary>Writes an element's attached line stacking strategy.</summary>
    /// <param name="element">The element whose line stacking strategy is set.</param>
    /// <param name="value">The line stacking strategy.</param>
    public static void SetLineStackingStrategy(DependencyObject element, LineStackingStrategy value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(LineStackingStrategyProperty, value);
    }

    /// <summary>Reads an element's attached line stacking strategy.</summary>
    /// <param name="element">The element whose line stacking strategy is read.</param>
    /// <returns>The effective line stacking strategy.</returns>
    public static LineStackingStrategy GetLineStackingStrategy(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (LineStackingStrategy)element.GetValue(LineStackingStrategyProperty)!;
    }
#nullable restore annotations

    /// <summary>Checks the exact WPF TextDpi and PTS limits for line height.</summary>
    /// <param name="value">The proposed line height.</param>
    /// <returns>Whether the height is automatic or within the permitted inclusive limits.</returns>
    private static bool IsValidLineHeight(object value) => value is double height &&
        (double.IsNaN(height) || (height >= 1D / LineHeightIdealUnitsPerDip && height <= MaximumLineHeight));

    /// <summary>Checks that a line stacking strategy names one of the WPF strategies.</summary>
    /// <param name="value">The proposed strategy.</param>
    /// <returns>Whether the strategy is defined.</returns>
    private static bool IsValidLineStackingStrategy(object value) => value is LineStackingStrategy.MaxHeight or LineStackingStrategy.BlockLineHeight;
}
