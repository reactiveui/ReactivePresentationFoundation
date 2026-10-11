// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Guards the allocation of refreshing adorners when a visual of the decorated content invalidates.</summary>
[NotInParallel]
public sealed class AdornerRefreshAllocationTests
{
    /// <summary>The number of invalidations that warm the paths up.</summary>
    private const int WarmUp = 200;

    /// <summary>The number of measured invalidations.</summary>
    private const int Invalidations = 2_000;

    /// <summary>The size of the decorated content.</summary>
    private const double Extent = 100;

    /// <summary>The offset of the adorned element.</summary>
    private const double Offset = 20;

    /// <summary>The offset the adorned element moves to.</summary>
    private const double MovedOffset = 40;

    /// <summary>The size of the adorned element.</summary>
    private const double ElementSize = 30;

    /// <summary>The largest allocation per invalidation, in bytes, that still counts as allocation free; it absorbs rare runtime-internal allocations.</summary>
    private const double AllocationFreeBound = 8;

    /// <summary>Invalidating a decorated visual whose adorner keeps its place allocates neither a transform nor a copy of the adorner list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidatingADecoratedVisualWithAnUnmovedAdornerAllocatesNothing()
    {
        var (decorator, adorned, adorner) = CreateDecoratedContent();
        var placement = VisualTreeHelper.GetTransform(adorner);
        for (var index = 0; index < WarmUp; index++)
        {
            adorned.InvalidateVisual();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Invalidations; index++)
        {
            adorned.InvalidateVisual();
        }

        var bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Invalidations;
        await TestContext.Current!.OutputWriter.WriteLineAsync($"Adorner refresh: {bytes:F1} bytes per invalidation");
        await Assert.That(bytes).IsLessThanOrEqualTo(AllocationFreeBound);
        await Assert.That(VisualTreeHelper.GetTransform(adorner)).IsSameReferenceAs(placement);
        await Assert.That(decorator.AdornerLayer.GetAdorners(adorned)).IsNotNull();
    }

    /// <summary>Moving the adorned element still moves its adorner when a visual of the decorated content invalidates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MovingTheAdornedElementStillMovesTheAdorner()
    {
        var (decorator, adorned, adorner) = CreateDecoratedContent();
        await Assert.That(VisualTreeHelper.GetTransform(adorner).Value.OffsetX).IsEqualTo(Offset);

        Canvas.SetLeft(adorned, MovedOffset);
        decorator.UpdateLayout();
        adorned.InvalidateVisual();

        await Assert.That(VisualTreeHelper.GetTransform(adorner).Value.OffsetX).IsEqualTo(MovedOffset);
    }

    /// <summary>Creates laid-out decorated content with one adorner.</summary>
    /// <returns>The decorator, the adorned element and its adorner.</returns>
    private static (AdornerDecorator Decorator, Border Adorned, Adorner Adorner) CreateDecoratedContent()
    {
        var adorned = new Border { Width = ElementSize, Height = ElementSize, Background = Brushes.Red };
        Canvas.SetLeft(adorned, Offset);
        var canvas = new Canvas();
        _ = canvas.Children.Add(adorned);
        var decorator = new AdornerDecorator { Child = canvas };
        var adorner = new OutlineAdorner(adorned);
        decorator.AdornerLayer.Add(adorner);
        decorator.Measure(new(Extent, Extent));
        decorator.Arrange(new(0, 0, Extent, Extent));
        decorator.UpdateLayout();
        return (decorator, adorned, adorner);
    }

    /// <summary>An adorner without content of its own.</summary>
    /// <param name="element">The adorned element.</param>
    private sealed class OutlineAdorner(UIElement element) : Adorner(element);
}
