// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies dimension bounds are not cached across reentrant property reads.</summary>
public sealed class ReentrantDimensionReadTests
{
    /// <summary>The initial explicit width.</summary>
    private const double InitialWidth = 20;

    /// <summary>The explicit height returned during the reentrant property read.</summary>
    private const double ExplicitHeight = 30;

    /// <summary>The width assigned while the height is being read.</summary>
    private const double ReentrantWidth = 90;

    /// <summary>The size used for each layout pass.</summary>
    private static readonly Size Available = new(100, 100);

    /// <summary>Verifies a nested width change remains visible after dimension bounds are read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureDoesNotPublishDimensionBoundsAfterReentrantRead()
    {
        var element = new ReentrantDimensionElement
        {
            Width = InitialWidth,
            Height = ExplicitHeight,
        };
        element.ArmReentrantRead();

        Layout(element);

        await Assert.That(element.DesiredSize.Width).IsEqualTo(ReentrantWidth);
        await Assert.That(element.DesiredSize.Height).IsEqualTo(ExplicitHeight);
        await Assert.That(element.ActualWidth).IsEqualTo(ReentrantWidth);
        await Assert.That(element.ActualHeight).IsEqualTo(ExplicitHeight);

        element.InvalidateMeasure();
        Layout(element);

        await Assert.That(element.DesiredSize.Width).IsEqualTo(ReentrantWidth);
        await Assert.That(element.DesiredSize.Height).IsEqualTo(ExplicitHeight);
        await Assert.That(element.ActualWidth).IsEqualTo(ReentrantWidth);
        await Assert.That(element.ActualHeight).IsEqualTo(ExplicitHeight);
    }

    /// <summary>Measures and arranges an element in the shared available size.</summary>
    /// <param name="element">The element under test.</param>
    private static void Layout(ReentrantDimensionElement element)
    {
        element.Measure(Available);
        element.Arrange(new(0, 0, Available.Width, Available.Height));
    }

    /// <summary>Changes the explicit width once while layout reads the explicit height.</summary>
    private sealed class ReentrantDimensionElement : FrameworkElement
    {
        /// <summary>Tracks whether the next height read should change the width.</summary>
        private bool _reentrantReadArmed;

        /// <summary>Arms a single width change during the next explicit height read.</summary>
        public void ArmReentrantRead() => _reentrantReadArmed = true;

        /// <inheritdoc/>
        public override object? GetValue(DependencyProperty dependencyProperty)
        {
            var value = base.GetValue(dependencyProperty);
            if (_reentrantReadArmed && ReferenceEquals(dependencyProperty, HeightProperty))
            {
                _reentrantReadArmed = false;
                Width = ReentrantWidth;
            }

            return value;
        }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => new(InitialWidth, ExplicitHeight);
    }
}
