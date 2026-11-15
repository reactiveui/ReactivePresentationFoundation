// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

#nullable disable annotations
namespace System.Windows.Controls;

/// <summary>Defines a grid row.</summary>
public class RowDefinition : DefinitionBase
{
    /// <summary>Identifies the Height property.</summary>
    public static readonly DependencyProperty HeightProperty = DependencyProperty.Register(
        nameof(Height),
        typeof(GridLength),
        typeof(RowDefinition),
        new(new GridLength(1, GridUnitType.Star), OnUserSizePropertyChanged),
        static value => ((GridLength)value).Value >= 0);

    /// <summary>Identifies the MinHeight property.</summary>
    [TypeConverter("System.Windows.LengthConverter, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null")]
    public static readonly DependencyProperty MinHeightProperty = DependencyProperty.Register(
        nameof(MinHeight),
        typeof(double),
        typeof(RowDefinition),
        new(0D, OnTrackSizePropertyChanged),
        IsMinimum);

    /// <summary>Identifies the MaxHeight property.</summary>
    [TypeConverter("System.Windows.LengthConverter, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null")]
    public static readonly DependencyProperty MaxHeightProperty = DependencyProperty.Register(
        nameof(MaxHeight),
        typeof(double),
        typeof(RowDefinition),
        new(double.PositiveInfinity, OnTrackSizePropertyChanged),
        IsMaximum);

    /// <summary>Gets or sets the Height value.</summary>
    public GridLength Height { get => (GridLength)GetValue(HeightProperty); set => SetValue(HeightProperty, value); }

    /// <summary>Gets or sets the MinHeight value.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double MinHeight { get => (double)GetValue(MinHeightProperty); set => SetValue(MinHeightProperty, value); }

    /// <summary>Gets or sets the MaxHeight value.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double MaxHeight { get => (double)GetValue(MaxHeightProperty); set => SetValue(MaxHeightProperty, value); }

    /// <summary>Gets the arranged height.</summary>
    public double ActualHeight => Owner is null ? 0 : Owner.GetFinalRowDefinitionHeight(Owner.RowDefinitions.IndexOf(this));

    /// <summary>Gets the arranged vertical offset within the owning grid.</summary>
    public double Offset => Owner is null || IsFirstRow() ? 0 : FinalOffset;

    /// <inheritdoc/>
    internal override double ActualSize => ActualHeight;

    /// <inheritdoc/>
    internal override GridLength Length => Height;

    /// <inheritdoc/>
    internal override double Minimum => MinHeight;

    /// <inheritdoc/>
    internal override double Maximum => MaxHeight;

    /// <summary>Checks whether this definition is the first row of its owning grid.</summary>
    /// <returns>Whether the definition is at index zero.</returns>
    private bool IsFirstRow()
    {
        var rows = Owner.RowDefinitions;
        return rows.Count != 0 && ReferenceEquals(rows[0], this);
    }
}
#nullable restore annotations
