// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Defines inherited line-box sizing for text blocks.</summary>
public partial class TextBlock
{
    /// <summary>Identifies the height of each generated line box.</summary>
#nullable disable annotations
    public static readonly DependencyProperty LineHeightProperty = Documents.Block.LineHeightProperty.AddOwner(typeof(TextBlock));

    /// <summary>Identifies how generated line boxes are stacked.</summary>
    public static readonly DependencyProperty LineStackingStrategyProperty = Documents.Block.LineStackingStrategyProperty.AddOwner(typeof(TextBlock));
#nullable restore annotations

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
}
