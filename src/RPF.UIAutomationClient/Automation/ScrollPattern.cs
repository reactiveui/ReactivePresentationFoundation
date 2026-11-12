// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the scroll pattern.</summary>
[SuppressMessage("Design", "SST2311", Justification = "WPF declares these values as public constants.")]
public class ScrollPattern : BasePattern
{
    /// <summary>The no scroll value.</summary>
    public const double NoScroll = -1D;

    /// <summary>The horizontally scrollable property value.</summary>
    public static readonly AutomationProperty HorizontallyScrollableProperty;

    /// <summary>The horizontal scroll percent property value.</summary>
    public static readonly AutomationProperty HorizontalScrollPercentProperty;

    /// <summary>The horizontal view size property value.</summary>
    public static readonly AutomationProperty HorizontalViewSizeProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>The vertically scrollable property value.</summary>
    public static readonly AutomationProperty VerticallyScrollableProperty;

    /// <summary>The vertical scroll percent property value.</summary>
    public static readonly AutomationProperty VerticalScrollPercentProperty;

    /// <summary>The vertical view size property value.</summary>
    public static readonly AutomationProperty VerticalViewSizeProperty;

    /// <summary>Gets the cached.</summary>
    public ScrollPatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public ScrollPatternInformation Current { get; }

    /// <summary>Performs the scroll operation.</summary>
    /// <param name="horizontalAmount">The horizontal amount.</param>
    /// <param name="verticalAmount">The vertical amount.</param>
    public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount) => throw new NotSupportedException("ScrollPattern.Scroll is not implemented by RPF yet.");

    /// <summary>Performs the scroll horizontal operation.</summary>
    /// <param name="amount">The amount.</param>
    public void ScrollHorizontal(ScrollAmount amount) => throw new NotSupportedException("ScrollPattern.ScrollHorizontal is not implemented by RPF yet.");

    /// <summary>Performs the scroll vertical operation.</summary>
    /// <param name="amount">The amount.</param>
    public void ScrollVertical(ScrollAmount amount) => throw new NotSupportedException("ScrollPattern.ScrollVertical is not implemented by RPF yet.");

    /// <summary>Sets the scroll percent.</summary>
    /// <param name="horizontalPercent">The horizontal percent.</param>
    /// <param name="verticalPercent">The vertical percent.</param>
    public void SetScrollPercent(double horizontalPercent, double verticalPercent) =>
        throw new NotSupportedException("ScrollPattern.SetScrollPercent is not implemented by RPF yet.");

    /// <summary>Represents the scroll pattern information.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct ScrollPatternInformation
    {
        /// <summary>Gets a value indicating whether horizontally scrollable applies.</summary>
        public bool HorizontallyScrollable { get; }

        /// <summary>Gets the horizontal scroll percent.</summary>
        public double HorizontalScrollPercent { get; }

        /// <summary>Gets the horizontal view size.</summary>
        public double HorizontalViewSize { get; }

        /// <summary>Gets a value indicating whether vertically scrollable applies.</summary>
        public bool VerticallyScrollable { get; }

        /// <summary>Gets the vertical scroll percent.</summary>
        public double VerticalScrollPercent { get; }

        /// <summary>Gets the vertical view size.</summary>
        public double VerticalViewSize { get; }
    }
}
