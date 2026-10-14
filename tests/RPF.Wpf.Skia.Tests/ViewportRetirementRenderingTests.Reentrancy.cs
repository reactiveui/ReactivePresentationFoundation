// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks root-generation fences and weak retirement of collected borrowed render roots.</summary>
public sealed partial class ViewportRetirementRenderingTests
{
    /// <summary>Checks stale outer completion retains observations from a newer reentrant rendering of the same root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantSameRootObservationsAreRetiredOnTheNextCompletedRoot()
    {
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        using var surface = SKSurface.Create(new SKImageInfo(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        var outer = ViewportRasterFixture.Visual();
        var inner = ViewportRasterFixture.Visual();
        ViewportBorrowRoot? root = null;
        var nested = false;
        var firstPass = true;
        root = new(context =>
        {
            if (nested || !firstPass)
            {
                inner.RenderDrawing(context);
                return;
            }

            nested = true;
            renderer.Render(root!, surface.Canvas);
            nested = false;
            outer.RenderDrawing(context);
        });
        renderer.Render(root, surface.Canvas);
        firstPass = false;
        renderer.Render(root, surface.Canvas);
        var outerRetired = provider.Released;
        root.Visibility = Visibility.Hidden;
        renderer.Render(root, surface.Canvas);
        await Assert.That(outerRetired).IsEqualTo(1);
        await Assert.That(provider.Released).IsEqualTo(IndependentRoots);
    }

    /// <summary>Checks retirement callbacks may render a newer target without losing the remaining omitted source cleanup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantRetirementKeepsNewestTargetAndClosesRemainingOmittedTarget()
    {
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        using var surface = SKSurface.Create(new SKImageInfo(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        var first = ViewportRasterFixture.Visual();
        var second = ViewportRasterFixture.Visual();
        var showFirst = true;
        var showSecond = true;
        var root = new ViewportBorrowRoot(context =>
        {
            if (showFirst)
            {
                first.RenderDrawing(context);
            }

            if (!showSecond)
            {
                return;
            }

            second.RenderDrawing(context);
        });
        renderer.Render(root, surface.Canvas);
        var reentered = false;
        ViewportRasterFixture.Source(first).TargetRetired += (_, _) =>
        {
            if (reentered)
            {
                return;
            }

            reentered = true;
            showFirst = true;
            renderer.Render(root, surface.Canvas);
        };
        showFirst = false;
        showSecond = false;
        renderer.Render(root, surface.Canvas);
        var oldTargetsFreed = provider.Released;
        root.Opacity = 0;
        renderer.Render(root, surface.Canvas);
        await Assert.That(reentered).IsTrue();
        await Assert.That(oldTargetsFreed).IsEqualTo(IndependentRoots);
        await Assert.That(provider.Released).IsEqualTo(HiddenCollapsedOpacityRetirements);
    }

    /// <summary>Checks a drawing failure survives a later retirement failure while the actual copied image and provider allocation retire.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DrawingFailureSurvivesThrowingRetirementAndReleasesActualImage()
    {
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        using var surface = SKSurface.Create(new SKImageInfo(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        var borrowed = ViewportRasterFixture.Visual();
        var source = ViewportRasterFixture.Source(borrowed);
        var primary = new InvalidOperationException("original drawing failure");
        source.TargetRetired += static (_, _) => throw new InvalidOperationException("later target retirement failure");
        var failDrawing = false;
        var root = new ViewportBorrowRoot(context =>
        {
            if (failDrawing)
            {
                throw primary;
            }

            borrowed.RenderDrawing(context);
        });
        renderer.Render(root, surface.Canvas);
        failDrawing = true;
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
        await Assert.That(provider.Released).IsEqualTo(1);
        await Assert.That(provider.Retired).IsEqualTo(1);
    }

    /// <summary>Checks a dropped root is not retained and its surviving borrowed source retires on the original dispatcher.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectedRootQueuesOnlyWeakOwnerThreadSourceRetirement()
    {
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        using var surface = SKSurface.Create(new SKImageInfo(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        var borrowed = ViewportRasterFixture.Visual();
        var abandoned = DrawAbandonedRoot(renderer, borrowed, surface.Canvas);
        CollectRenderRoots();
        var collected = !abandoned.TryGetTarget(out _);
        Dispatcher.CurrentDispatcher.Pump();
        var released = provider.Released;
        GC.KeepAlive(borrowed);
        GC.KeepAlive(renderer);
        await Assert.That(collected).IsTrue();
        await Assert.That(released).IsEqualTo(1);
    }

    /// <summary>Checks shared weak-reference wrappers retain neither discarded scene trees nor their independently pinned pixels.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharedWeakSourceWrappersDoNotRetainDiscardedViewportTrees()
    {
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        using var surface = SKSurface.Create(new SKImageInfo(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        var abandoned = DrawAbandonedSource(renderer, surface.Canvas);
        CollectRenderRoots();
        var visualCollected = !abandoned.Visual.TryGetTarget(out _);
        var sourceCollected = !abandoned.Source.TryGetTarget(out _);
        Dispatcher.CurrentDispatcher.Pump();
        var released = provider.Released;
        GC.KeepAlive(renderer);
        GC.KeepAlive(provider);
        await Assert.That(visualCollected).IsTrue();
        await Assert.That(sourceCollected).IsTrue();
        await Assert.That(released).IsEqualTo(1);
    }

    /// <summary>Renders a borrowed source without retaining its root.</summary>
    /// <param name="renderer">The renderer.</param>
    /// <param name="borrowed">The borrowed.</param>
    /// <param name="canvas">The canvas.</param>
    /// <returns>The operation result.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<ViewportBorrowRoot> DrawAbandonedRoot(SkiaVisualRenderer renderer, Viewport3DVisual borrowed, SKCanvas canvas)
    {
        var root = new ViewportBorrowRoot(borrowed.RenderDrawing);
        renderer.Render(root, canvas);
        return new(root);
    }

    /// <summary>Paints an actual scene and returns no strong visual, source or root reference.</summary>
    /// <param name="renderer">The renderer kept alive by the calling fixture.</param>
    /// <param name="canvas">The actual Skia canvas.</param>
    /// <returns>The weak actual viewport and prepared source identities.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference<Viewport3DVisual> Visual, WeakReference<ViewportSceneSource> Source) DrawAbandonedSource(
        SkiaVisualRenderer renderer,
        SKCanvas canvas)
    {
        var visual = ViewportRasterFixture.Visual();
        var source = ViewportRasterFixture.Source(visual);
        var borrowedRoot = new ViewportBorrowRoot(visual.RenderDrawing);
        renderer.Render(borrowedRoot, canvas);
        return (new(visual), new(source));
    }

    /// <summary>Forces collection to verify weak root and dispatcher-queue ownership.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [SuppressMessage("Performance", "PSH1021", Justification = "Forced collection proves per-root render tracking and queued callbacks retain no render root.")]
    private static void CollectRenderRoots()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);

        // Complete this collection's finalizers before the owner dispatcher pumps their queued retirement.
        GC.WaitForPendingFinalizers();
    }
}
