// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/StarLayoutInfo.cs.
using System.Collections;
using MS.Internal;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>
/// Describes an element that takes a share of the space left in a ribbon group: the share it asks for, the limits of its width, and the
/// width the layout gave it.
/// </summary>
public class StarLayoutInfo : DependencyObject
{
    /// <summary>Identifies the <see cref="RequestedStarWeight"/> dependency property.</summary>
    public static readonly DependencyProperty RequestedStarWeightProperty = DependencyProperty.Register(
        nameof(RequestedStarWeight),
        typeof(double),
        typeof(StarLayoutInfo),
        new UIPropertyMetadata(0.0),
        ValidateFiniteNotNegative);

    /// <summary>Identifies the <see cref="RequestedStarMinWidth"/> dependency property.</summary>
    public static readonly DependencyProperty RequestedStarMinWidthProperty = DependencyProperty.Register(
        nameof(RequestedStarMinWidth),
        typeof(double),
        typeof(StarLayoutInfo),
        new UIPropertyMetadata(0.0, OnRequestedStarMinWidthChanged),
        ValidateFiniteNotNegative);

    /// <summary>Identifies the <see cref="RequestedStarMaxWidth"/> dependency property.</summary>
    public static readonly DependencyProperty RequestedStarMaxWidthProperty = DependencyProperty.Register(
        nameof(RequestedStarMaxWidth),
        typeof(double),
        typeof(StarLayoutInfo),
        new UIPropertyMetadata(double.PositiveInfinity, null, RaiseToMinWidth),
        ValidateRequestedStarMaxWidth);

    /// <summary>Identifies the <see cref="AllocatedStarWidth"/> dependency property.</summary>
    public static readonly DependencyProperty AllocatedStarWidthProperty = DependencyProperty.Register(
        nameof(AllocatedStarWidth),
        typeof(double),
        typeof(StarLayoutInfo),
        new UIPropertyMetadata(0.0, null, RaiseToMinWidth));

    /// <summary>Gets or sets the share of the space the element asks for.</summary>
    /// <exception cref="ArgumentException">The share is negative, infinite or not a number.</exception>
    public double RequestedStarWeight
    {
        get => (double)GetValue(RequestedStarWeightProperty);
        set => SetValue(RequestedStarWeightProperty, value);
    }

    /// <summary>Gets or sets the smallest width of the element.</summary>
    /// <exception cref="ArgumentException">The width is negative, infinite or not a number.</exception>
    public double RequestedStarMinWidth
    {
        get => (double)GetValue(RequestedStarMinWidthProperty);
        set => SetValue(RequestedStarMinWidthProperty, value);
    }

    /// <summary>Gets or sets the largest width of the element, which is never less than <see cref="RequestedStarMinWidth"/>.</summary>
    /// <exception cref="ArgumentException">The width is zero, negative or not a number.</exception>
    public double RequestedStarMaxWidth
    {
        get => (double)GetValue(RequestedStarMaxWidthProperty);
        set => SetValue(RequestedStarMaxWidthProperty, value);
    }

    /// <summary>Gets or sets the width the layout gave the element, which is never less than <see cref="RequestedStarMinWidth"/>.</summary>
    public double AllocatedStarWidth
    {
        get => (double)GetValue(AllocatedStarWidthProperty);
        set => SetValue(AllocatedStarWidthProperty, value);
    }

    /// <summary>Gets a comparer that orders elements by the width they have for each unit of their share.</summary>
    internal static IComparer<StarLayoutInfo> PerStarValueComparer { get; } =
        Comparer<StarLayoutInfo>.Create(static (x, y) => CompareValues(x.AllocatedStarWidth / x.RequestedStarWeight, y.AllocatedStarWidth / y.RequestedStarWeight));

    /// <summary>Gets a comparer that orders elements by the width they can still take for each unit of their share.</summary>
    internal static IComparer<StarLayoutInfo> PotentialPerStarValueComparer { get; } = Comparer<StarLayoutInfo>.Create(static (x, y) => CompareValues(
        (x.RequestedStarMaxWidth - x.AllocatedStarWidth) / x.RequestedStarWeight,
        (y.RequestedStarMaxWidth - y.AllocatedStarWidth) / y.RequestedStarWeight));

    /// <summary>Compares two values the way the non-generic default comparer does, as WPF does.</summary>
    /// <param name="x">The first value.</param>
    /// <param name="y">The second value.</param>
    /// <returns>A negative number, zero or a positive number.</returns>
    private static int CompareValues(double x, double y) => Comparer.Default.Compare(x, y);

    /// <summary>Checks a share or a smallest width: a finite number that is not negative.</summary>
    /// <param name="value">The share or the width.</param>
    /// <returns>Whether the value can be set.</returns>
    private static bool ValidateFiniteNotNegative(object value) => double.IsFinite((double)value) && DoubleUtil.GreaterThanOrClose((double)value, 0.0);

    /// <summary>Checks a largest width: a number greater than zero; infinity stands for no limit.</summary>
    /// <param name="value">The width.</param>
    /// <returns>Whether the width can be set.</returns>
    private static bool ValidateRequestedStarMaxWidth(object value) => !double.IsNaN((double)value) && DoubleUtil.GreaterThan((double)value, 0.0);

    /// <summary>Raises the largest and the allocated width to a new smallest width.</summary>
    /// <param name="d">The layout info.</param>
    /// <param name="e">The change.</param>
    private static void OnRequestedStarMinWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(RequestedStarMaxWidthProperty);
        d.CoerceValue(AllocatedStarWidthProperty);
    }

    /// <summary>Keeps the largest width and the allocated width from falling below the smallest width.</summary>
    /// <param name="d">The layout info.</param>
    /// <param name="baseValue">The width that was set.</param>
    /// <returns>The width, or the smallest width when that is greater.</returns>
    private static object RaiseToMinWidth(DependencyObject d, object baseValue)
    {
        var minWidth = ((StarLayoutInfo)d).RequestedStarMinWidth;
        return DoubleUtil.LessThan((double)baseValue, minWidth) ? minWidth : baseValue;
    }
}
