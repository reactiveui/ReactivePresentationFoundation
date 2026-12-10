// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="IScrollProvider"/> over a native <c>IScrollProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeScroll(UiaNativePattern pattern) : IScrollProvider
{
    /// <summary>The slot of <c>IScrollProvider::Scroll</c>.</summary>
    private const int ScrollSlot = 3;

    /// <summary>The slot of <c>IScrollProvider::SetScrollPercent</c>.</summary>
    private const int PercentSlot = 4;

    /// <summary>The slot of <c>IScrollProvider::get_HorizontalScrollPercent</c>.</summary>
    private const int HorizontalPercentSlot = 5;

    /// <summary>The slot of <c>IScrollProvider::get_VerticalScrollPercent</c>.</summary>
    private const int VerticalPercentSlot = 6;

    /// <summary>The slot of <c>IScrollProvider::get_HorizontalViewSize</c>.</summary>
    private const int HorizontalViewSlot = 7;

    /// <summary>The slot of <c>IScrollProvider::get_VerticalViewSize</c>.</summary>
    private const int VerticalViewSlot = 8;

    /// <summary>The slot of <c>IScrollProvider::get_HorizontallyScrollable</c>.</summary>
    private const int HorizontallyScrollableSlot = 9;

    /// <summary>The slot of <c>IScrollProvider::get_VerticallyScrollable</c>.</summary>
    private const int VerticallyScrollableSlot = 10;

    /// <inheritdoc/>
    public double HorizontalScrollPercent => pattern.GetDouble(HorizontalPercentSlot);

    /// <inheritdoc/>
    public double VerticalScrollPercent => pattern.GetDouble(VerticalPercentSlot);

    /// <inheritdoc/>
    public double HorizontalViewSize => pattern.GetDouble(HorizontalViewSlot);

    /// <inheritdoc/>
    public double VerticalViewSize => pattern.GetDouble(VerticalViewSlot);

    /// <inheritdoc/>
    public bool HorizontallyScrollable => pattern.GetBool(HorizontallyScrollableSlot);

    /// <inheritdoc/>
    public bool VerticallyScrollable => pattern.GetBool(VerticallyScrollableSlot);

    /// <inheritdoc/>
    public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount) => pattern.CallInts(ScrollSlot, (int)horizontalAmount, (int)verticalAmount);

    /// <inheritdoc/>
    public void SetScrollPercent(double horizontalPercent, double verticalPercent) => pattern.CallDoubles(PercentSlot, horizontalPercent, verticalPercent);
}
