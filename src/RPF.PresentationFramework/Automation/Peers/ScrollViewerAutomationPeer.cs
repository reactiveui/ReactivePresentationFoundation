// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="ScrollViewer"/> to automation clients.</summary>
public class ScrollViewerAutomationPeer : FrameworkElementAutomationPeer, IScrollProvider
{
    /// <summary>The largest scroll percentage.</summary>
    private const double FullPercent = 100;

    /// <summary>The tolerance within which a percentage is the no-scroll value.</summary>
    private const double NoScrollTolerance = 1e-9;

    /// <summary>The message reported when a scroll request cannot be honored.</summary>
    private const string CannotPerformOperation = "Cannot perform operation.";

    /// <summary>Initializes a new instance of the <see cref="ScrollViewerAutomationPeer"/> class.</summary>
    /// <param name="owner">The scroll viewer.</param>
    public ScrollViewerAutomationPeer(ScrollViewer owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    double IScrollProvider.HorizontalScrollPercent => Percent(Viewer.HorizontalOffset, Viewer.ExtentWidth, Viewer.ViewportWidth);

    /// <inheritdoc/>
    double IScrollProvider.VerticalScrollPercent => Percent(Viewer.VerticalOffset, Viewer.ExtentHeight, Viewer.ViewportHeight);

    /// <inheritdoc/>
    double IScrollProvider.HorizontalViewSize => ViewSize(Viewer.ExtentWidth, Viewer.ViewportWidth);

    /// <inheritdoc/>
    double IScrollProvider.VerticalViewSize => ViewSize(Viewer.ExtentHeight, Viewer.ViewportHeight);

    /// <inheritdoc/>
    bool IScrollProvider.HorizontallyScrollable => Viewer.ExtentWidth > Viewer.ViewportWidth;

    /// <inheritdoc/>
    bool IScrollProvider.VerticallyScrollable => Viewer.ExtentHeight > Viewer.ViewportHeight;

    /// <summary>Gets the scroll viewer this peer represents.</summary>
    private ScrollViewer Viewer => (ScrollViewer)Owner;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Scroll ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    void IScrollProvider.Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount)
    {
        var provider = (IScrollProvider)this;
        var viewer = Viewer;
        RequireScrollable(horizontalAmount != ScrollAmount.NoAmount, provider.HorizontallyScrollable, verticalAmount != ScrollAmount.NoAmount, provider.VerticallyScrollable);
        Action? horizontal = horizontalAmount switch
        {
            ScrollAmount.LargeDecrement => viewer.PageLeft,
            ScrollAmount.SmallDecrement => viewer.LineLeft,
            ScrollAmount.SmallIncrement => viewer.LineRight,
            ScrollAmount.LargeIncrement => viewer.PageRight,
            ScrollAmount.NoAmount => null,
            _ => throw new InvalidOperationException(CannotPerformOperation),
        };
        Action? vertical = verticalAmount switch
        {
            ScrollAmount.LargeDecrement => viewer.PageUp,
            ScrollAmount.SmallDecrement => viewer.LineUp,
            ScrollAmount.SmallIncrement => viewer.LineDown,
            ScrollAmount.LargeIncrement => viewer.PageDown,
            ScrollAmount.NoAmount => null,
            _ => throw new InvalidOperationException(CannotPerformOperation),
        };
        horizontal?.Invoke();
        vertical?.Invoke();
    }

    /// <inheritdoc/>
    void IScrollProvider.SetScrollPercent(double horizontalPercent, double verticalPercent)
    {
        var provider = (IScrollProvider)this;
        var viewer = Viewer;
        var scrollHorizontally = IsRequested(horizontalPercent);
        var scrollVertically = IsRequested(verticalPercent);
        RequireScrollable(scrollHorizontally, provider.HorizontallyScrollable, scrollVertically, provider.VerticallyScrollable);
        if (scrollHorizontally)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(horizontalPercent);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(horizontalPercent, FullPercent);
            viewer.ScrollToHorizontalOffset((viewer.ExtentWidth - viewer.ViewportWidth) * horizontalPercent / FullPercent);
        }

        if (!scrollVertically)
        {
            return;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(verticalPercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(verticalPercent, FullPercent);
        viewer.ScrollToVerticalOffset((viewer.ExtentHeight - viewer.ViewportHeight) * verticalPercent / FullPercent);
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ScrollViewer);

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => Viewer.TemplatedParent is null or ContentPresenter && base.IsControlElementCore();

    /// <summary>Determines whether a percentage requests scrolling rather than carrying the no-scroll value.</summary>
    /// <param name="percent">The requested percentage.</param>
    /// <returns><see langword="true"/> when scrolling is requested.</returns>
    private static bool IsRequested(double percent) => Math.Abs(percent - ScrollPatternIdentifiers.NoScroll) > NoScrollTolerance;

    /// <summary>Computes how far a direction is scrolled, as a percentage.</summary>
    /// <param name="offset">The scroll offset.</param>
    /// <param name="extent">The content extent.</param>
    /// <param name="viewport">The viewport size.</param>
    /// <returns>The percentage, or the no-scroll value when the direction cannot scroll.</returns>
    private static double Percent(double offset, double extent, double viewport) =>
        extent > viewport ? offset * FullPercent / (extent - viewport) : ScrollPatternIdentifiers.NoScroll;

    /// <summary>Computes the visible share of the content in a direction, as a percentage.</summary>
    /// <param name="extent">The content extent.</param>
    /// <param name="viewport">The viewport size.</param>
    /// <returns>The percentage of the content that is visible.</returns>
    private static double ViewSize(double extent, double viewport) =>
        extent <= 0 ? FullPercent : Math.Min(FullPercent, viewport * FullPercent / extent);

    /// <summary>Rejects a scroll request when the control is disabled or cannot scroll in a requested direction.</summary>
    /// <param name="horizontal">Whether horizontal scrolling is requested.</param>
    /// <param name="horizontallyScrollable">Whether the content scrolls horizontally.</param>
    /// <param name="vertical">Whether vertical scrolling is requested.</param>
    /// <param name="verticallyScrollable">Whether the content scrolls vertically.</param>
    private void RequireScrollable(bool horizontal, bool horizontallyScrollable, bool vertical, bool verticallyScrollable)
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        if ((!horizontal || horizontallyScrollable) && (!vertical || verticallyScrollable))
        {
            return;
        }

        throw new InvalidOperationException(CannotPerformOperation);
    }
}
