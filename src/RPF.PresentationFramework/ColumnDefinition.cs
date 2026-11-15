// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

#nullable disable annotations
namespace System.Windows.Controls;

/// <summary>Defines a grid column.</summary>
public class ColumnDefinition : DefinitionBase
{
    /// <summary>Identifies the Width property.</summary>
    public static readonly DependencyProperty WidthProperty = DependencyProperty.Register(
        nameof(Width),
        typeof(GridLength),
        typeof(ColumnDefinition),
        new(new GridLength(1, GridUnitType.Star), OnUserSizePropertyChanged),
        static value => ((GridLength)value).Value >= 0);

    /// <summary>Identifies the MinWidth property.</summary>
    [TypeConverter("System.Windows.LengthConverter, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null")]
    public static readonly DependencyProperty MinWidthProperty = DependencyProperty.Register(
        nameof(MinWidth),
        typeof(double),
        typeof(ColumnDefinition),
        new(0D, OnTrackSizePropertyChanged),
        IsMinimum);

    /// <summary>Identifies the MaxWidth property.</summary>
    [TypeConverter("System.Windows.LengthConverter, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null")]
    public static readonly DependencyProperty MaxWidthProperty = DependencyProperty.Register(
        nameof(MaxWidth),
        typeof(double),
        typeof(ColumnDefinition),
        new(double.PositiveInfinity, OnTrackSizePropertyChanged),
        IsMaximum);

    /// <summary>Gets or sets the Width value.</summary>
    public GridLength Width { get => (GridLength)GetValue(WidthProperty); set => SetValue(WidthProperty, value); }

    /// <summary>Gets or sets the MinWidth value.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double MinWidth { get => (double)GetValue(MinWidthProperty); set => SetValue(MinWidthProperty, value); }

    /// <summary>Gets or sets the MaxWidth value.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double MaxWidth { get => (double)GetValue(MaxWidthProperty); set => SetValue(MaxWidthProperty, value); }

    /// <summary>Gets the arranged width.</summary>
    public double ActualWidth => Owner is null ? 0 : Owner.GetFinalColumnDefinitionWidth(Owner.ColumnDefinitions.IndexOf(this));

    /// <summary>Gets the arranged horizontal offset within the owning grid.</summary>
    public double Offset => Owner is null || IsFirstColumn() ? 0 : FinalOffset;

    /// <inheritdoc/>
    internal override double ActualSize => ActualWidth;

    /// <inheritdoc/>
    internal override GridLength Length => Width;

    /// <inheritdoc/>
    internal override double Minimum => MinWidth;

    /// <inheritdoc/>
    internal override double Maximum => MaxWidth;

    /// <summary>Checks whether this definition is the first column of its owning grid.</summary>
    /// <returns>Whether the definition is at index zero.</returns>
    private bool IsFirstColumn()
    {
        var columns = Owner.ColumnDefinitions;
        return columns.Count != 0 && ReferenceEquals(columns[0], this);
    }
}
#nullable restore annotations
