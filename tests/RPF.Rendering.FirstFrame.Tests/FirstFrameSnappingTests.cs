// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wpf.Skia.Tests;

namespace RPF.Rendering.FirstFrame.Tests;

/// <summary>Checks stable pixel snapping on an element's first render.</summary>
public sealed class FirstFrameSnappingTests
{
    /// <summary>The fractional layout offset.</summary>
    private const double Offset = 10.5;

    /// <summary>The fractional element extent.</summary>
    private const double Extent = 10.3;

    /// <summary>A first recording and its retained replay use the same snapping guidelines.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FirstAndSecondFrameMatch()
    {
        var border = new System.Windows.Controls.Border
        {
            SnapsToDevicePixels = true,
            Background = Brushes.Black,
        };
        border.Measure(new(Extent, Extent));
        border.Arrange(new(Offset, Offset, Extent, Extent));
        using var first = RenderTestSurface.Render(border);
        using var second = RenderTestSurface.Render(border);
        var equal = RenderTestSurface.AreEqual(first, second);
        await Assert.That(equal).IsTrue();
    }

    /// <summary>The first snapped render invokes a custom drawing override once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FirstFrameRecordsCustomDrawingOnce()
    {
        var element = new CountingElement { SnapsToDevicePixels = true };
        element.Measure(new(Extent, Extent));
        element.Arrange(new(Offset, Offset, Extent, Extent));
        using var image = RenderTestSurface.Render(element);
        var calls = element.DrawingCalls;
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>A cached snapped element has the same first and retained frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CachedFirstAndSecondFrameMatch()
    {
        var border = new System.Windows.Controls.Border
        {
            SnapsToDevicePixels = true,
            Background = Brushes.Black,
            CacheMode = new BitmapCache(),
        };
        border.Measure(new(Extent, Extent));
        border.Arrange(new(Offset, Offset, Extent, Extent));
        using var first = RenderTestSurface.Render(border);
        using var second = RenderTestSurface.Render(border);
        await Assert.That(RenderTestSurface.AreEqual(first, second)).IsTrue();
    }

    /// <summary>An unchanged cached visual with no own drawing is not recorded again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyCachedOwnerDoesNotRecordOnCacheHit()
    {
        var owner = new CountingDecorator
        {
            SnapsToDevicePixels = true,
            CacheMode = new BitmapCache(),
            Child = new System.Windows.Controls.Border { Background = Brushes.Black },
        };
        owner.Measure(new(Extent, Extent));
        owner.Arrange(new(Offset, Offset, Extent, Extent));
        using var first = RenderTestSurface.Render(owner);
        var firstCount = owner.DrawingCalls;
        using var second = RenderTestSurface.Render(owner);
        var secondCount = owner.DrawingCalls;
        await Assert.That(firstCount).IsGreaterThan(0);
        await Assert.That(secondCount).IsEqualTo(firstCount);
    }

    /// <summary>Counts the public drawing entry point while producing a real retained rectangle.</summary>
    private sealed class CountingElement : FrameworkElement
    {
        /// <summary>Gets the number of public drawing calls.</summary>
        public int DrawingCalls { get; private set; }

        /// <inheritdoc />
        public override void RenderDrawing(DrawingContext context)
        {
            DrawingCalls++;
            base.RenderDrawing(context);
        }

        /// <inheritdoc />
        protected override void OnRender(DrawingContext drawingContext) => drawingContext.DrawRectangle(Brushes.Black, null, new(0, 0, Extent, Extent));
    }

    /// <summary>Counts drawing calls for an owner whose content is drawn by its child.</summary>
    private sealed class CountingDecorator : System.Windows.Controls.Decorator
    {
        /// <summary>Gets the number of public drawing calls.</summary>
        public int DrawingCalls { get; private set; }

        /// <inheritdoc />
        public override void RenderDrawing(DrawingContext context)
        {
            DrawingCalls++;
            base.RenderDrawing(context);
        }
    }
}
