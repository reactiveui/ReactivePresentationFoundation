// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Coordinates range constraints through the reactive dependency-property store.</summary>
internal static class RangeConstraints
{
    /// <summary>Validates finite numeric values.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the value is finite.</returns>
    internal static bool IsFinite(object? value) => value is double number && double.IsFinite(number);

    /// <summary>Validates nonnegative increments.</summary>
    /// <param name="value">The proposed increment.</param>
    /// <returns>Whether the increment is valid.</returns>
    internal static bool IsValidChange(object? value) => value is double number && double.IsFinite(number) && number >= 0;

    /// <summary>Keeps the maximum of a range control at least as large as its minimum; an added owner such as a track is not coerced.</summary>
    /// <param name="owner">The range control.</param>
    /// <param name="value">The requested maximum.</param>
    /// <returns>The effective maximum.</returns>
    internal static object? CoerceMaximum(DependencyObject owner, object? value)
        => owner is RangeBase range && (double?)value < range.Minimum ? range.Minimum : value;

    /// <summary>Constrains the requested value of a range control without discarding it; an added owner such as a track is not coerced.</summary>
    /// <param name="owner">The range control.</param>
    /// <param name="value">The requested value.</param>
    /// <returns>The effective value.</returns>
    internal static object ConstrainToRange(DependencyObject owner, object? value)
    {
        return owner is not RangeBase range ? value ?? 0D : Math.Clamp((double?)value ?? 0, range.Minimum, range.Maximum);
    }

    /// <summary>Raises the routed effective value change.</summary>
    /// <param name="range">The range control.</param>
    /// <param name="oldValue">The previous value.</param>
    /// <param name="newValue">The current value.</param>
    internal static void RaiseValueChanged(RangeBase range, double oldValue, double newValue)
        => range.RaiseEvent(new RoutedPropertyChangedEventArgs<double>(oldValue, newValue, RangeBase.ValueChangedEvent) { Source = range });

    /// <summary>Recomputes dependent boundaries and invokes the derived control hooks.</summary>
    /// <param name="range">The range control.</param>
    /// <param name="args">The effective property change.</param>
    internal static void OnPropertyChanged(RangeBase range, DependencyPropertyChangedEventArgs args)
    {
        if (args.Property == RangeBase.MinimumProperty)
        {
            range.CoerceValue(RangeBase.MaximumProperty);
            range.CoerceValue(RangeBase.ValueProperty);
            range.InvokeMinimumChanged((double?)args.OldValue ?? 0, (double?)args.NewValue ?? 0);
        }
        else if (args.Property == RangeBase.MaximumProperty)
        {
            range.CoerceValue(RangeBase.ValueProperty);
            range.InvokeMaximumChanged((double?)args.OldValue ?? 1, (double?)args.NewValue ?? 1);
        }
        else if (args.Property == RangeBase.ValueProperty)
        {
            range.InvokeValueChanged((double?)args.OldValue ?? 0, (double?)args.NewValue ?? 0);
        }
    }
}
