// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Defines a grid column.</summary>
public class ColumnDefinition : DefinitionBase
{
    /// <summary>Identifies the Width property.</summary>
    public static readonly DependencyProperty WidthProperty = DependencyProperty.Register(
        nameof(Width),
        typeof(GridLength),
        typeof(ColumnDefinition),
        new(new GridLength(1, GridUnitType.Star)),
        static value => ((GridLength)value!).Value >= 0);

    /// <summary>Identifies the MinWidth property.</summary>
    public static readonly DependencyProperty MinWidthProperty = DependencyProperty.Register(
        nameof(MinWidth),
        typeof(double),
        typeof(ColumnDefinition),
        new(0D),
        IsMinimum);

    /// <summary>Identifies the MaxWidth property.</summary>
    public static readonly DependencyProperty MaxWidthProperty = DependencyProperty.Register(
        nameof(MaxWidth),
        typeof(double),
        typeof(ColumnDefinition),
        new(double.PositiveInfinity),
        IsMaximum);

    /// <summary>Gets or sets the Width value.</summary>
    public GridLength Width { get => (GridLength)GetValue(WidthProperty)!; set => SetValue(WidthProperty, value); }

    /// <summary>Gets or sets the MinWidth value.</summary>
    public double MinWidth { get => (double)GetValue(MinWidthProperty)!; set => SetValue(MinWidthProperty, value); }

    /// <summary>Gets or sets the MaxWidth value.</summary>
    public double MaxWidth { get => (double)GetValue(MaxWidthProperty)!; set => SetValue(MaxWidthProperty, value); }

    /// <summary>Gets the arranged width.</summary>
    public double ActualWidth => ActualSize;

    /// <summary>Gets the arranged horizontal offset within the owning grid.</summary>
    public double Offset => Owner is not { } owner || (owner.ColumnDefinitions.Count != 0 && ReferenceEquals(owner.ColumnDefinitions[0], this)) ? 0 : FinalOffset;

    /// <inheritdoc/>
    internal override GridLength Length => Width;

    /// <inheritdoc/>
    internal override double Minimum => MinWidth;

    /// <inheritdoc/>
    internal override double Maximum => MaxWidth;
}
