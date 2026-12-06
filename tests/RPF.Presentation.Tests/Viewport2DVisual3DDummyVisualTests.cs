// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using static RPF.Presentation.Tests.KeyboardNavigationFixtures;
using static RPF.Presentation.Tests.UIElement3DSceneFixtures;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the visual that a Viewport2DVisual3D with a bitmap cache keeps between the surface and the hosted visual, as WPF does for its bitmap cache brush.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class Viewport2DVisual3DDummyVisualTests
{
    /// <summary>The side of a button that a surface hosts.</summary>
    private const double HostedSize = 20;

    /// <summary>The middle of a viewport, where a surface at the middle of the plane is shown.</summary>
    private const double Center = 100;

    /// <summary>Clears keyboard focus before a test.</summary>
    [Before(Test)]
    public void BeforeTest() => _ = Keyboard.Focus(null);

    /// <summary>Clears keyboard focus after a test.</summary>
    [After(Test)]
    public void AfterTest() => BeforeTest();

    /// <summary>Without a bitmap cache the surface is the parent of the hosted visual and its only child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutBitmapCacheTheHostedVisualHangsDirectlyBelowTheSurface()
    {
        var hosted = new Button { Width = HostedSize, Height = HostedSize };
        var surface = CreateSurface(hosted, 0, 0);

        await Assert.That(VisualTreeHelper.GetParent(hosted)).IsSameReferenceAs(surface);
        await Assert.That(VisualTreeHelper.GetChildrenCount(surface)).IsEqualTo(1);
        await Assert.That(VisualTreeHelper.GetChild(surface, 0)).IsSameReferenceAs(hosted);
    }

    /// <summary>With a bitmap cache a container visual is the parent of the hosted visual and hangs below the surface, while the surface still names the hosted visual as its child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapCacheKeepsAWrappingVisualBetweenTheSurfaceAndTheHostedVisual()
    {
        var hosted = new Button { Width = HostedSize, Height = HostedSize };
        var surface = CreateSurface(hosted, 0, 0);

        surface.CacheMode = new BitmapCache();
        var wrapper = VisualTreeHelper.GetParent(hosted);

        await Assert.That(wrapper).IsTypeOf<ContainerVisual>();
        await Assert.That(VisualTreeHelper.GetParent(wrapper!)).IsSameReferenceAs(surface);
        await Assert.That(VisualTreeHelper.GetChildrenCount(wrapper!)).IsEqualTo(1);
        await Assert.That(VisualTreeHelper.GetChild(wrapper!, 0)).IsSameReferenceAs(hosted);
        await Assert.That(VisualTreeHelper.GetChild(surface, 0)).IsSameReferenceAs(hosted);
    }

    /// <summary>Removing the bitmap cache takes the wrapping visual out again and the surface is the parent of the hosted visual once more.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovingTheBitmapCacheRemovesTheWrappingVisual()
    {
        var hosted = new Button { Width = HostedSize, Height = HostedSize };
        var surface = CreateSurface(hosted, 0, 0);
        surface.CacheMode = new BitmapCache();
        var wrapper = VisualTreeHelper.GetParent(hosted);

        surface.CacheMode = null;

        await Assert.That(VisualTreeHelper.GetParent(hosted)).IsSameReferenceAs(surface);
        await Assert.That(VisualTreeHelper.GetParent(wrapper!)).IsNull();
        await Assert.That(VisualTreeHelper.GetChildrenCount(wrapper!)).IsEqualTo(0);
    }

    /// <summary>A visual hosted after the bitmap cache was set goes below the wrapping visual, and the visual that it replaces is released.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisualHostedAfterTheBitmapCacheGoesBelowTheWrappingVisual()
    {
        var first = new Button { Width = HostedSize, Height = HostedSize };
        var second = new Button { Width = HostedSize, Height = HostedSize };
        var surface = CreateSurface(first, 0, 0);
        surface.CacheMode = new BitmapCache();
        var wrapper = VisualTreeHelper.GetParent(first);

        surface.Visual = second;

        await Assert.That(VisualTreeHelper.GetParent(first)).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(second)).IsSameReferenceAs(wrapper);
        await Assert.That(VisualTreeHelper.GetChildrenCount(wrapper!)).IsEqualTo(1);
    }

    /// <summary>The hosted visual is laid out and follows the enabled state of the viewport while the wrapping visual is in place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedElementIsLaidOutAndFollowsTheViewportWithTheWrappingVisual()
    {
        var hosted = new Button { Width = HostedSize, Height = HostedSize };
        var surface = CreateSurface(hosted, 0, 0);
        surface.CacheMode = new BitmapCache();
        var (_, _, viewport, _) = CreateRow(surface);

        viewport.IsEnabled = false;
        var disabled = hosted.IsEnabled;
        viewport.IsEnabled = true;

        await Assert.That(hosted.ActualWidth).IsEqualTo(HostedSize);
        await Assert.That(disabled).IsFalse();
        await Assert.That(hosted.IsEnabled).IsTrue();
    }

    /// <summary>Tab walks into the hosted element and on to the control behind the viewport while the wrapping visual is in place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabReachesTheHostedElementThroughTheWrappingVisual()
    {
        var hosted = new Button { Width = HostedSize, Height = HostedSize };
        var surface = CreateSurface(hosted, 0, 0);
        surface.CacheMode = new BitmapCache();
        var (_, before, _, after) = CreateRow(surface);
        _ = before.Focus();

        _ = Press(Key.Tab);
        var entered = Keyboard.FocusedElement;
        _ = Press(Key.Tab);

        await Assert.That(entered).IsSameReferenceAs(hosted);
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(after);
    }

    /// <summary>A point of the viewport over the surface reaches the hosted visual through the wrapping visual.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InputHitTestOfTheViewportReachesTheHostedElementThroughTheWrappingVisual()
    {
        var hosted = new Button { Width = HostedSize, Height = HostedSize };
        var surface = CreateSurface(hosted, 0, 0);
        surface.CacheMode = new BitmapCache();
        var (_, _, viewport, _) = CreateRow(surface);

        var hit = viewport.InputHitTest(new(Center, Center));

        await Assert.That(hit).IsNotNull();
        await Assert.That(ReferenceEquals(hit, hosted) || (hit is DependencyObject node && IsBelow(node, hosted))).IsTrue();
    }

    /// <summary>Tells whether a visual is the top or below the top of a hosted tree.</summary>
    /// <param name="node">The visual.</param>
    /// <param name="root">The top of the hosted tree.</param>
    /// <returns>Whether the node is the root or one of its descendants.</returns>
    private static bool IsBelow(DependencyObject node, DependencyObject root)
    {
        for (var current = node; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, root))
            {
                return true;
            }
        }

        return false;
    }
}
