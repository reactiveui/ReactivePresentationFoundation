// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/ScrollPattern.cs.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the scroll pattern.</summary>
[SuppressMessage("Design", "SST2311", Justification = "WPF declares these values as public constants.")]
public class ScrollPattern : BasePattern
{
    /// <summary>The no scroll value.</summary>
    public const double NoScroll = -1D;

    /// <summary>The horizontally scrollable property value.</summary>
    public static readonly AutomationProperty HorizontallyScrollableProperty = ScrollPatternIdentifiers.HorizontallyScrollableProperty;

    /// <summary>The horizontal scroll percent property value.</summary>
    public static readonly AutomationProperty HorizontalScrollPercentProperty = ScrollPatternIdentifiers.HorizontalScrollPercentProperty;

    /// <summary>The horizontal view size property value.</summary>
    public static readonly AutomationProperty HorizontalViewSizeProperty = ScrollPatternIdentifiers.HorizontalViewSizeProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = ScrollPatternIdentifiers.Pattern;

    /// <summary>The vertically scrollable property value.</summary>
    public static readonly AutomationProperty VerticallyScrollableProperty = ScrollPatternIdentifiers.VerticallyScrollableProperty;

    /// <summary>The vertical scroll percent property value.</summary>
    public static readonly AutomationProperty VerticalScrollPercentProperty = ScrollPatternIdentifiers.VerticalScrollPercentProperty;

    /// <summary>The vertical view size property value.</summary>
    public static readonly AutomationProperty VerticalViewSizeProperty = ScrollPatternIdentifiers.VerticalViewSizeProperty;

    /// <summary>The largest percentage.</summary>
    private const double MaximumPercent = 100D;

    /// <summary>The provider that does the work.</summary>
    private readonly IScrollProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="ScrollPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal ScrollPattern(AutomationElement element, IScrollProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Gets the information the cache request stored.</summary>
    public ScrollPatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public ScrollPatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>Scrolls by amounts in both directions.</summary>
    /// <param name="horizontalAmount">The horizontal amount.</param>
    /// <param name="verticalAmount">The vertical amount.</param>
    public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount)
    {
        RequireCurrent();
        _provider.Scroll(horizontalAmount, verticalAmount);
    }

    /// <summary>Scrolls horizontally.</summary>
    /// <param name="amount">The amount.</param>
    public void ScrollHorizontal(ScrollAmount amount) => Scroll(amount, ScrollAmount.NoAmount);

    /// <summary>Scrolls vertically.</summary>
    /// <param name="amount">The amount.</param>
    public void ScrollVertical(ScrollAmount amount) => Scroll(ScrollAmount.NoAmount, amount);

    /// <summary>Scrolls to percentages of the scrollable range.</summary>
    /// <param name="horizontalPercent">The horizontal percentage, or <see cref="NoScroll"/>.</param>
    /// <param name="verticalPercent">The vertical percentage, or <see cref="NoScroll"/>.</param>
    public void SetScrollPercent(double horizontalPercent, double verticalPercent)
    {
        ValidatePercent(horizontalPercent, nameof(horizontalPercent));
        ValidatePercent(verticalPercent, nameof(verticalPercent));
        RequireCurrent();
        _provider.SetScrollPercent(horizontalPercent, verticalPercent);
    }

    /// <summary>Throws when a percentage is neither in the range nor <see cref="NoScroll"/>.</summary>
    /// <param name="percent">The percentage.</param>
    /// <param name="name">The name of the argument.</param>
    private static void ValidatePercent(double percent, string name)
    {
        if (percent is >= 0 and <= MaximumPercent or NoScroll)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(name, percent, "The percentage must be between 0 and 100, or NoScroll.");
    }

    /// <summary>The properties of the scroll pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct ScrollPatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="ScrollPatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal ScrollPatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets a value indicating whether the element scrolls horizontally.</summary>
        public bool HorizontallyScrollable => (bool)_element.GetPatternValue(HorizontallyScrollableProperty, _cached);

        /// <summary>Gets the horizontal scroll position as a percentage.</summary>
        public double HorizontalScrollPercent => (double)_element.GetPatternValue(HorizontalScrollPercentProperty, _cached);

        /// <summary>Gets the horizontal size of the view as a percentage of the content.</summary>
        public double HorizontalViewSize => (double)_element.GetPatternValue(HorizontalViewSizeProperty, _cached);

        /// <summary>Gets a value indicating whether the element scrolls vertically.</summary>
        public bool VerticallyScrollable => (bool)_element.GetPatternValue(VerticallyScrollableProperty, _cached);

        /// <summary>Gets the vertical scroll position as a percentage.</summary>
        public double VerticalScrollPercent => (double)_element.GetPatternValue(VerticalScrollPercentProperty, _cached);

        /// <summary>Gets the vertical size of the view as a percentage of the content.</summary>
        public double VerticalViewSize => (double)_element.GetPatternValue(VerticalViewSizeProperty, _cached);
    }
}
