// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the make-visible command of the scroll viewer (dotnet/wpf v11.0.0 ScrollViewer.cs, ExecuteNextCommand) when the scrolling
/// component reports a visible rectangle that lies outside its own bounds.
/// </summary>
public sealed class ScrollViewerMakeVisibleOutsideTests
{
    /// <summary>The side of the viewer.</summary>
    private const double Viewport = 100;

    /// <summary>The side of the descendant.</summary>
    private const double ChildSide = 10;

    /// <summary>A visible rectangle outside the scrolling component leaves nothing to show and does not fail the layout pass.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisibleRectangleOutsideTheScrollingComponentIsNotMoved()
    {
        var child = new Border { Width = ChildSide, Height = ChildSide };
        var panel = new FarAwayPanel();
        _ = panel.Children.Add(child);
        var viewer = new ScrollViewer { CanContentScroll = true, Content = panel };
        viewer.Measure(new(Viewport, Viewport));
        viewer.Arrange(new(0, 0, Viewport, Viewport));
        viewer.UpdateLayout();

        child.BringIntoView();
        viewer.UpdateLayout();

        await Assert.That(ReferenceEquals(panel.ScrollOwner, viewer)).IsTrue();
        await Assert.That(panel.Requests).IsEqualTo(1);
    }

    /// <summary>A scrolling panel that answers every make-visible request with a rectangle far outside its bounds.</summary>
    private sealed class FarAwayPanel : StackPanel, IScrollInfo
    {
        /// <summary>A coordinate far outside the viewer.</summary>
        private const double FarAway = 1000;

        /// <summary>Gets the number of make-visible requests the panel received.</summary>
        public int Requests { get; private set; }

        /// <inheritdoc/>
        bool IScrollInfo.CanVerticallyScroll { get; set; }

        /// <inheritdoc/>
        bool IScrollInfo.CanHorizontallyScroll { get; set; }

        /// <inheritdoc/>
        double IScrollInfo.ExtentWidth => Viewport;

        /// <inheritdoc/>
        double IScrollInfo.ExtentHeight => Viewport;

        /// <inheritdoc/>
        double IScrollInfo.ViewportWidth => Viewport;

        /// <inheritdoc/>
        double IScrollInfo.ViewportHeight => Viewport;

        /// <inheritdoc/>
        double IScrollInfo.HorizontalOffset => 0;

        /// <inheritdoc/>
        double IScrollInfo.VerticalOffset => 0;

        /// <inheritdoc/>
        ScrollViewer IScrollInfo.ScrollOwner
        {
            get => ScrollOwner;
            set => ScrollOwner = value;
        }

        /// <inheritdoc/>
        void IScrollInfo.LineUp()
        {
        }

        /// <inheritdoc/>
        void IScrollInfo.LineDown()
        {
        }

        /// <inheritdoc/>
        void IScrollInfo.LineLeft()
        {
        }

        /// <inheritdoc/>
        void IScrollInfo.LineRight()
        {
        }

        /// <inheritdoc/>
        void IScrollInfo.PageUp()
        {
        }

        /// <inheritdoc/>
        void IScrollInfo.PageDown()
        {
        }

        /// <inheritdoc/>
        void IScrollInfo.PageLeft()
        {
        }

        /// <inheritdoc/>
        void IScrollInfo.PageRight()
        {
        }

        /// <inheritdoc/>
        void IScrollInfo.MouseWheelUp()
        {
        }

        /// <inheritdoc/>
        void IScrollInfo.MouseWheelDown()
        {
        }

        /// <inheritdoc/>
        void IScrollInfo.MouseWheelLeft()
        {
        }

        /// <inheritdoc/>
        void IScrollInfo.MouseWheelRight()
        {
        }

        /// <inheritdoc/>
        void IScrollInfo.SetHorizontalOffset(double offset)
        {
        }

        /// <inheritdoc/>
        void IScrollInfo.SetVerticalOffset(double offset)
        {
        }

        /// <inheritdoc/>
        Rect IScrollInfo.MakeVisible(Visual visual, Rect rectangle)
        {
            Requests++;
            return new(FarAway, FarAway, ChildSide, ChildSide);
        }
    }
}
