// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Defines a grid row.</summary>
public class RowDefinition : DefinitionBase
{
    /// <summary>Identifies the Height property.</summary>
    public static readonly DependencyProperty HeightProperty = DependencyProperty.Register(
        nameof(Height),
        typeof(GridLength),
        typeof(RowDefinition),
        new(new GridLength(1, GridUnitType.Star)),
        static value => ((GridLength)value!).Value >= 0);

    /// <summary>Identifies the MinHeight property.</summary>
    public static readonly DependencyProperty MinHeightProperty = DependencyProperty.Register(
        nameof(MinHeight),
        typeof(double),
        typeof(RowDefinition),
        new(0D),
        IsMinimum);

    /// <summary>Identifies the MaxHeight property.</summary>
    public static readonly DependencyProperty MaxHeightProperty = DependencyProperty.Register(
        nameof(MaxHeight),
        typeof(double),
        typeof(RowDefinition),
        new(double.PositiveInfinity),
        IsMaximum);

    /// <summary>Gets or sets the Height value.</summary>
    public GridLength Height { get => (GridLength)GetValue(HeightProperty)!; set => SetValue(HeightProperty, value); }

    /// <summary>Gets or sets the MinHeight value.</summary>
    public double MinHeight { get => (double)GetValue(MinHeightProperty)!; set => SetValue(MinHeightProperty, value); }

    /// <summary>Gets or sets the MaxHeight value.</summary>
    public double MaxHeight { get => (double)GetValue(MaxHeightProperty)!; set => SetValue(MaxHeightProperty, value); }

    /// <summary>Gets the arranged height.</summary>
    public double ActualHeight => ActualSize;

    /// <summary>Gets the arranged vertical offset within the owning grid.</summary>
    public double Offset => Owner is not { } owner || (owner.RowDefinitions.Count != 0 && ReferenceEquals(owner.RowDefinitions[0], this)) ? 0 : FinalOffset;

    /// <inheritdoc/>
    internal override GridLength Length => Height;

    /// <inheritdoc/>
    internal override double Minimum => MinHeight;

    /// <inheritdoc/>
    internal override double Maximum => MaxHeight;
}
