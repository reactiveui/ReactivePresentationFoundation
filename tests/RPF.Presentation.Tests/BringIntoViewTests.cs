// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF-compatible bring-into-view requests and focus scrolling.</summary>
[NotInParallel]
public sealed class BringIntoViewTests
{
    /// <summary>The test viewport width.</summary>
    private const double ViewportWidth = 120;

    /// <summary>The test viewport height.</summary>
    private const double ViewportHeight = 80;

    /// <summary>The off-screen spacer height.</summary>
    private const double SpacerHeight = 180;

    /// <summary>The focused target height.</summary>
    private const double TargetHeight = 30;

    /// <summary>The explicit local request offset.</summary>
    private const double RequestOffset = 3;

    /// <summary>BringIntoView raises the canonical bubbling event with its exact payload.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitRequestBubblesWithExactPayload()
    {
        var parent = new StackPanel();
        var child = new Button();
        var rectangle = new Rect(RequestOffset, RequestOffset, TargetHeight, TargetHeight);
        RequestBringIntoViewEventArgs? observed = null;
        _ = parent.Children.Add(child);
        parent.RequestBringIntoView += (_, args) => observed = args;

        child.BringIntoView(rectangle);

        await Assert.That(observed!.RoutedEvent).IsSameReferenceAs(FrameworkElement.RequestBringIntoViewEvent);
        await Assert.That(observed.TargetObject).IsSameReferenceAs(child);
        await Assert.That(observed.TargetRect).IsEqualTo(rectangle);
    }

    /// <summary>Keyboard focus reveals an off-screen descendant using the smallest scroll change.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task KeyboardFocusRevealsOffscreenDescendant()
    {
        var viewer = new ScrollViewer
        {
            Width = ViewportWidth,
            Height = ViewportHeight,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        };
        var content = new StackPanel();
        var spacer = new Border { Height = SpacerHeight };
        var target = new Button { Height = TargetHeight };
        viewer.Content = content;
        _ = content.Children.Add(spacer);
        _ = content.Children.Add(target);
        viewer.Measure(new(ViewportWidth, ViewportHeight));
        viewer.Arrange(new(0, 0, ViewportWidth, ViewportHeight));
        viewer.UpdateLayout();

        try
        {
            var accepted = target.Focus();
            viewer.UpdateLayout();

            await Assert.That(accepted).IsTrue();
            await Assert.That(viewer.VerticalOffset).IsGreaterThan(0);
            await Assert.That(viewer.VerticalOffset).IsLessThanOrEqualTo(viewer.ScrollableHeight);
        }
        finally
        {
            _ = System.Windows.Input.Keyboard.Focus(null!);
        }
    }

    /// <summary>Nested viewers forward the visible region so every enclosing viewport reveals the target.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NestedViewersRevealFocusedDescendant()
    {
        var outer = new ScrollViewer { Width = ViewportWidth, Height = ViewportHeight };
        var outerContent = new StackPanel();
        var inner = new ScrollViewer { Width = ViewportWidth, Height = ViewportHeight };
        var innerContent = new StackPanel();
        var target = new Button { Height = TargetHeight };
        outer.Content = outerContent;
        inner.Content = innerContent;
        _ = outerContent.Children.Add(new Border { Height = SpacerHeight });
        _ = outerContent.Children.Add(inner);
        _ = innerContent.Children.Add(new Border { Height = SpacerHeight });
        _ = innerContent.Children.Add(target);
        outer.Measure(new(ViewportWidth, ViewportHeight));
        outer.Arrange(new(0, 0, ViewportWidth, ViewportHeight));
        outer.UpdateLayout();

        try
        {
            var accepted = target.Focus();
            outer.UpdateLayout();

            await Assert.That(accepted).IsTrue();
            await Assert.That(inner.VerticalOffset).IsGreaterThan(0);
            await Assert.That(outer.VerticalOffset).IsGreaterThan(0);
        }
        finally
        {
            _ = System.Windows.Input.Keyboard.Focus(null!);
        }
    }

    /// <summary>A target spanning the viewport remains stationary when BringIntoView is repeated.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task OversizedTargetDoesNotOscillate()
    {
        var viewer = new ScrollViewer { Width = ViewportWidth, Height = ViewportHeight };
        var content = new StackPanel();
        var target = new Button { Height = SpacerHeight };
        viewer.Content = content;
        _ = content.Children.Add(new Border { Height = TargetHeight });
        _ = content.Children.Add(target);
        viewer.Measure(new(ViewportWidth, ViewportHeight));
        viewer.Arrange(new(0, 0, ViewportWidth, ViewportHeight));
        viewer.UpdateLayout();

        target.BringIntoView();
        viewer.UpdateLayout();
        var firstOffset = viewer.VerticalOffset;
        target.BringIntoView();
        viewer.UpdateLayout();

        await Assert.That(firstOffset).IsGreaterThan(0);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(firstOffset);
    }
}
