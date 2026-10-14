// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks actual completed render roots retire omitted viewport allocations and copied images.</summary>
public sealed partial class ViewportRetirementRenderingTests
{
    /// <summary>Defines hidden collapsed opacity retirements for the retained viewport.</summary>
    private const int HiddenCollapsedOpacityRetirements = 3;

    /// <summary>Defines independent roots for the retained viewport.</summary>
    private const int IndependentRoots = 2;

    /// <summary>Checks ancestor hide/show, collapsed layout and exact zero opacity retire real pinned images.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AncestorHideShowCollapseAndZeroOpacityRetirePaintedTargets()
    {
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        using var surface = SKSurface.Create(new SKImageInfo(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        var root = ViewportRasterFixture.Ancestor();
        renderer.Render(root, surface.Canvas);
        root.Visibility = Visibility.Hidden;
        renderer.Render(root, surface.Canvas);
        var hiddenReleased = provider.Released;
        root.Visibility = Visibility.Visible;
        renderer.Render(root, surface.Canvas);
        root.Opacity = 0;
        renderer.Render(root, surface.Canvas);
        root.Opacity = 1;
        renderer.Render(root, surface.Canvas);
        root.Visibility = Visibility.Collapsed;
        renderer.Render(root, surface.Canvas);
        await Assert.That(hiddenReleased).IsEqualTo(1);
        await Assert.That(provider.Released).IsEqualTo(HiddenCollapsedOpacityRetirements);
    }

    /// <summary>Checks rendering a different window root cannot retire the first root's active source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DistinctRenderRootsRetainTheirOwnSources()
    {
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        using var surface = SKSurface.Create(new SKImageInfo(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        var first = ViewportRasterFixture.Ancestor();
        var second = ViewportRasterFixture.Ancestor();
        renderer.Render(first, surface.Canvas);
        renderer.Render(second, surface.Canvas);
        var active = provider.Released;
        first.Visibility = Visibility.Hidden;
        renderer.Render(first, surface.Canvas);
        renderer.Render(second, surface.Canvas);
        var firstOnly = provider.Released;
        second.Opacity = 0;
        renderer.Render(second, surface.Canvas);
        await Assert.That(active).IsEqualTo(0);
        await Assert.That(firstOnly).IsEqualTo(1);
        await Assert.That(provider.Released).IsEqualTo(IndependentRoots);
    }

    /// <summary>Checks nested public rendering restores the parent scope and root-specific retirement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedOtherRootRenderRestoresParentLifetimeScope()
    {
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        using var surface = SKSurface.Create(new SKImageInfo(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        var outerVisual = ViewportRasterFixture.Visual();
        var inner = ViewportRasterFixture.Ancestor();
        var outer = new ViewportBorrowRoot(context =>
        {
            renderer.Render(inner, surface.Canvas);
            outerVisual.RenderDrawing(context);
        });
        renderer.Render(outer, surface.Canvas);
        outer.Visibility = Visibility.Hidden;
        renderer.Render(outer, surface.Canvas);
        var outerOnly = provider.Released;
        inner.Visibility = Visibility.Hidden;
        renderer.Render(inner, surface.Canvas);
        await Assert.That(outerOnly).IsEqualTo(1);
        await Assert.That(provider.Released).IsEqualTo(IndependentRoots);
    }

    /// <summary>Checks throwing owners still free every omitted source and preserve the first failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingRetirementOwnersCannotPreventOtherRootTargetsFromClosing()
    {
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        using var surface = SKSurface.Create(new SKImageInfo(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        var first = ViewportRasterFixture.Visual();
        var second = ViewportRasterFixture.Visual();
        var primary = new InvalidOperationException("first source retirement");
        ViewportRasterFixture.Source(first).TargetRetired += (_, _) => throw primary;
        ViewportRasterFixture.Source(second).TargetRetired += static (_, _) => throw new InvalidOperationException("secondary source retirement");
        var root = new ViewportBorrowRoot(context =>
        {
            first.RenderDrawing(context);
            second.RenderDrawing(context);
        });
        renderer.Render(root, surface.Canvas);
        root.Visibility = Visibility.Hidden;
        Exception? caught = null;
        try
        {
            renderer.Render(root, surface.Canvas);
        }
        catch (InvalidOperationException error)
        {
            caught = error;
        }

        await Assert.That(ReferenceEquals(caught, primary)).IsTrue();
        await Assert.That(provider.Released).IsEqualTo(IndependentRoots);
    }

    /// <summary>Checks copied image replacement and target retirement dispose the actual prior Skia image handles.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CopiedImageCacheDisposesReplacementAndRetiredHandles()
    {
        var visual = ViewportRasterFixture.Visual();
        var source = ViewportRasterFixture.Source(visual);
        using var cache = ViewportImageCache.Create(source);
        using var first = new ViewportTestLease(new(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension, static () => { }));
        using var second = new ViewportTestLease(new(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension, static () => { }));
        var old = cache.GetImage(first, source.TargetRevision);
        var current = cache.GetImage(second, source.TargetRevision);
        var replaced = old.Handle == IntPtr.Zero;
        ViewportRendering.RetireTarget(source);
        var retired = current.Handle == IntPtr.Zero;
        await Assert.That(replaced).IsTrue();
        await Assert.That(retired).IsTrue();
    }
}
