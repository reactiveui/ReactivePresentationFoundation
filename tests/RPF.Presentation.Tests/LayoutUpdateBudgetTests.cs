// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that one layout update settles any number of elements, as in WPF, and still returns when elements never settle.</summary>
public sealed class LayoutUpdateBudgetTests
{
    /// <summary>More elements than one batch of the layout loop.</summary>
    private const int ManyElements = 1000;

    /// <summary>The edge of the tree.</summary>
    private const double Edge = 200;

    /// <summary>The height of the scrolled content before the change.</summary>
    private const double FirstHeight = 400;

    /// <summary>The height of the scrolled content after the change.</summary>
    private const double SecondHeight = 900;

    /// <summary>The time in milliseconds that one phase may always use. An update that took longer, such as on a busy machine, may yield as WPF does.</summary>
    private const int PhaseTimeLimit = 306;

    /// <summary>Every invalidated element is measured and arranged when UpdateLayout returns.</summary>
    /// <param name="cancellationToken">Cancels the test when the machine stays too busy.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Timeout(60_000)]
    public async Task UpdateLayoutSettlesManyElements(CancellationToken cancellationToken)
    {
        var panel = CreatePanel();
        LayOut(panel);
        UpdateWithinTimeLimit(panel, () => InvalidateChildren(panel), cancellationToken);
        var pending = 0;
        for (var index = 0; index < panel.Children.Count; index++)
        {
            pending += panel.Children[index].IsMeasureValid && panel.Children[index].IsArrangeValid ? 0 : 1;
        }

        await Assert.That(pending).IsEqualTo(0);
    }

    /// <summary>A scroll viewer knows its new extent when UpdateLayout returns, although many other elements were laid out in the same update.</summary>
    /// <param name="cancellationToken">Cancels the test when the machine stays too busy.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Timeout(60_000)]
    public async Task ScrollViewerTakesItsExtentInTheSameUpdate(CancellationToken cancellationToken)
    {
        var content = new Border { Height = FirstHeight };
        var viewer = new ScrollViewer { Width = Edge, Height = Edge, Content = content };
        var panel = CreatePanel();
        _ = panel.Children.Add(viewer);
        LayOut(panel);
        UpdateWithinTimeLimit(panel, Change, cancellationToken);
        await Assert.That(viewer.ExtentHeight).IsEqualTo(SecondHeight);
        await Assert.That(viewer.ScrollableHeight).IsEqualTo(SecondHeight - viewer.ViewportHeight);

        void Change()
        {
            content.Height = FirstHeight;
            LayOut(panel);
            content.Height = SecondHeight;
            InvalidateChildren(panel);
        }
    }

    /// <summary>Two elements that invalidate each other for ever do not hold UpdateLayout.</summary>
    /// <param name="cancellationToken">Cancels the test when it takes too long.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Timeout(60_000)]
    public async Task UpdateLayoutReturnsFromElementsThatNeverSettle(CancellationToken cancellationToken)
    {
        var first = new RestlessElement();
        var second = new RestlessElement { Other = first };
        var panel = new Canvas();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        LayOut(panel);
        first.Other = second;
        first.InvalidateMeasure();
        panel.UpdateLayout();
        var unsettled = !first.IsMeasureValid || !second.IsMeasureValid;
        first.Other = null;
        second.Other = null;
        panel.UpdateLayout();
        await Assert.That(unsettled).IsTrue();
        await Assert.That(first.IsMeasureValid && second.IsMeasureValid).IsTrue();
        cancellationToken.ThrowIfCancellationRequested();
    }

    /// <summary>Creates a panel that lays each child out on its own.</summary>
    /// <returns>The panel.</returns>
    private static Canvas CreatePanel()
    {
        var panel = new Canvas();
        for (var index = 0; index < ManyElements; index++)
        {
            _ = panel.Children.Add(new Border { Width = 1, Height = 1 });
        }

        return panel;
    }

    /// <summary>Lays a tree out.</summary>
    /// <param name="root">The root.</param>
    private static void LayOut(Canvas root)
    {
        root.Measure(new(Edge, Edge));
        root.Arrange(new(0, 0, Edge, Edge));
        root.UpdateLayout();
    }

    /// <summary>Updates the layout once after a change, and starts over when that one update took longer than a phase may take.</summary>
    /// <param name="root">The root.</param>
    /// <param name="change">Invalidates the tree for a new attempt.</param>
    /// <param name="cancellationToken">Ends the attempts.</param>
    private static void UpdateWithinTimeLimit(Canvas root, Action change, CancellationToken cancellationToken)
    {
        TimeSpan elapsed;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            change();
            var start = System.Diagnostics.Stopwatch.GetTimestamp();
            root.UpdateLayout();
            elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(start);
        }
        while (elapsed.TotalMilliseconds > PhaseTimeLimit);
    }

    /// <summary>Asks for a measurement of every child.</summary>
    /// <param name="panel">The panel.</param>
    private static void InvalidateChildren(Canvas panel)
    {
        for (var index = 0; index < panel.Children.Count; index++)
        {
            panel.Children[index].InvalidateMeasure();
        }
    }

    /// <summary>Invalidates another element whenever it is measured.</summary>
    private sealed class RestlessElement : FrameworkElement
    {
        /// <summary>Gets or sets the element to invalidate.</summary>
        internal RestlessElement? Other { get; set; }

        /// <inheritdoc />
        protected override Size MeasureOverride(Size availableSize)
        {
            Other?.InvalidateMeasure();
            return default;
        }
    }
}
