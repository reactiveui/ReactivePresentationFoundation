// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>
/// Tests the layout of an element whose measure changes a property of a descendant: a measure that measures the descendant again stays
/// valid, as in WPF, and one that leaves the descendant invalid is measured again.
/// </summary>
public sealed class MeasureCallbackInvalidationTests
{
    /// <summary>The available size.</summary>
    private const double Available = 100;

    /// <summary>The width the measure gives the child after measuring it.</summary>
    private const double LateWidth = 30;

    /// <summary>The number of measures when the late change measures the element once more.</summary>
    private const int TwoMeasures = 2;

    /// <summary>Verifies a measure that changes a property of its child and measures the child again leaves itself and its ancestors measured.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MeasureThatRestoresAChildPropertyStaysValid()
    {
        var spreader = new Spreader(restore: true) { Child = new Border() };
        var root = new Border { Child = spreader };
        root.Measure(new(Available, Available));
        root.Arrange(new(0, 0, Available, Available));
        var validAfterMeasure = (root.IsMeasureValid, spreader.IsMeasureValid, spreader.Child.IsMeasureValid);
        root.UpdateLayout();

        await Assert.That(validAfterMeasure).IsEqualTo((true, true, true));
        await Assert.That(spreader.MeasureCount).IsEqualTo(1);
    }

    /// <summary>Verifies a child left invalid by the measure of its parent is measured again with its parent, and the layout settles.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ChildLeftInvalidByTheMeasureOfItsParentSettles()
    {
        var child = new Border();
        var spreader = new Spreader(restore: false) { Child = child };
        var root = new Border { Child = spreader };
        root.Measure(new(Available, Available));
        root.Arrange(new(0, 0, Available, Available));
        root.UpdateLayout();

        await Assert.That(child.DesiredSize.Width).IsEqualTo(LateWidth);
        await Assert.That(spreader.MeasureCount).IsEqualTo(TwoMeasures);
        await Assert.That(root.DesiredSize.Width).IsEqualTo(LateWidth);
        await Assert.That(root.IsMeasureValid).IsTrue();
    }

    /// <summary>A decorator whose measure changes the width of its child, as a label that spreads its text over its lines does.</summary>
    /// <param name="restore">Whether the measure restores the width and measures the child again; otherwise it sets the width after measuring.</param>
    private sealed class Spreader(bool restore) : Decorator
    {
        /// <summary>The width the measure gives the child for a while.</summary>
        private const double TransientWidth = 10;

        /// <summary>Gets the number of measures of this element.</summary>
        internal int MeasureCount { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            MeasureCount++;
            if (!restore)
            {
                var size = base.MeasureOverride(constraint);
                if (MeasureCount == 1)
                {
                    ((FrameworkElement)Child).Width = LateWidth;
                }

                return size;
            }

            var child = (FrameworkElement)Child;
            child.Width = TransientWidth;
            child.Measure(constraint);
            child.ClearValue(WidthProperty);
            return base.MeasureOverride(constraint);
        }
    }
}
