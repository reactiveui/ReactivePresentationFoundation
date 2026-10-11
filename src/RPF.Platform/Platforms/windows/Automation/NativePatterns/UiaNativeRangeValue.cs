// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="IRangeValueProvider"/> over a native <c>IRangeValueProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeRangeValue(UiaNativePattern pattern) : IRangeValueProvider
{
    /// <summary>The slot of <c>IRangeValueProvider::SetValue</c>.</summary>
    private const int SetSlot = 3;

    /// <summary>The slot of <c>IRangeValueProvider::get_Value</c>.</summary>
    private const int ValueSlot = 4;

    /// <summary>The slot of <c>IRangeValueProvider::get_IsReadOnly</c>.</summary>
    private const int ReadOnlySlot = 5;

    /// <summary>The slot of <c>IRangeValueProvider::get_Maximum</c>.</summary>
    private const int MaximumSlot = 6;

    /// <summary>The slot of <c>IRangeValueProvider::get_Minimum</c>.</summary>
    private const int MinimumSlot = 7;

    /// <summary>The slot of <c>IRangeValueProvider::get_LargeChange</c>.</summary>
    private const int LargeSlot = 8;

    /// <summary>The slot of <c>IRangeValueProvider::get_SmallChange</c>.</summary>
    private const int SmallSlot = 9;

    /// <inheritdoc/>
    public double Value => pattern.GetDouble(ValueSlot);

    /// <inheritdoc/>
    public bool IsReadOnly => pattern.GetBool(ReadOnlySlot);

    /// <inheritdoc/>
    public double Maximum => pattern.GetDouble(MaximumSlot);

    /// <inheritdoc/>
    public double Minimum => pattern.GetDouble(MinimumSlot);

    /// <inheritdoc/>
    public double LargeChange => pattern.GetDouble(LargeSlot);

    /// <inheritdoc/>
    public double SmallChange => pattern.GetDouble(SmallSlot);

    /// <inheritdoc/>
    public void SetValue(double value) => pattern.SetDouble(SetSlot, value);
}
