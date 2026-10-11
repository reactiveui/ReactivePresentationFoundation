// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks queued root slots against native WPF bounded and content-sized axes.</summary>
[NotInParallel]
public sealed class UIElementRootLayoutSlotTests
{
    /// <summary>The expected callback count after both explicit and queued layout.</summary>
    private const int UpdatedCallbacks = 2;

    /// <summary>The explicitly accepted nonzero root slot.</summary>
    private static readonly Rect InitialSlot = new(7, 11, 90, 70);

    /// <summary>The explicit finite measurement constraint.</summary>
    private static readonly Size Constraint = new(100, 80);

    /// <summary>Checks native root origin reset and independently unbounded dimensions.</summary>
    /// <param name="unboundedWidth">Whether width is content-sized during queued arrangement.</param>
    /// <param name="unboundedHeight">Whether height is content-sized during queued arrangement.</param>
    /// <param name="measure">Whether both phases rather than arrangement alone are invalidated.</param>
    /// <returns>The accepted native root slot assertions.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, true, false)]
    [Arguments(true, true, true)]
    public async Task QueuedRootUsesZeroOriginAndContentSizedUnboundedAxes(bool unboundedWidth, bool unboundedHeight, bool measure)
    {
        var root = new Leaf();
        root.Measure(new(unboundedWidth ? double.PositiveInfinity : Constraint.Width, unboundedHeight ? double.PositiveInfinity : Constraint.Height));
        root.Arrange(InitialSlot);
        await Assert.That(root.Bounds).IsEqualTo(InitialSlot);
        if (measure)
        {
            root.InvalidateMeasure();
        }
        else
        {
            root.InvalidateArrange();
        }

        root.UpdateLayout();
        var expected = new Rect(0, 0, unboundedWidth ? root.DesiredSize.Width : InitialSlot.Width, unboundedHeight ? root.DesiredSize.Height : InitialSlot.Height);
        await Assert.That(root.Bounds).IsEqualTo(expected);
        await Assert.That(root.RenderSize).IsEqualTo(new(expected.Width, expected.Height));
        await Assert.That(root.Measures).IsEqualTo(measure ? UpdatedCallbacks : 1);
        await Assert.That(root.Arranges).IsEqualTo(UpdatedCallbacks);
    }

    /// <summary>Provides stable native natural geometry while counting accepted phases.</summary>
    private sealed class Leaf : FrameworkElement
    {
        /// <summary>The native natural content extent.</summary>
        private static readonly Size NaturalSize = new(20, 10);

        /// <summary>Gets accepted measurement callbacks.</summary>
        internal int Measures { get; private set; }

        /// <summary>Gets accepted arrangement callbacks.</summary>
        internal int Arranges { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            return NaturalSize;
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            Arranges++;
            return finalSize;
        }
    }
}
