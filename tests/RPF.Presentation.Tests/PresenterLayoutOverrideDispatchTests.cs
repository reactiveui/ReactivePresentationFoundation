// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies an element derived from a presenter is asked to measure and arrange through the WPF overrides.</summary>
[NotInParallel]
public sealed class PresenterLayoutOverrideDispatchTests
{
    /// <summary>The size available to a layout pass.</summary>
    private const double Available = 200;

    /// <summary>Verifies an element derived from ItemsPresenter lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsPresenterDispatchesTheOverrides()
    {
        var element = new ProbeItemsPresenter();
        element.Measure(new(Available, Available));
        element.Arrange(new(0, 0, Available, Available));

        await Assert.That((element.Measured, element.Arranged)).IsEqualTo((true, true));
    }

    /// <summary>Verifies the presenter reports the size it was given.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsPresenterArrangeReturnsTheGivenSize()
    {
        var element = new ProbeItemsPresenter();
        var given = new Size(Available, Available - 1);
        var arranged = element.ArrangeBase(given);

        await Assert.That(arranged).IsEqualTo(given);
    }

    /// <summary>An element derived from ItemsPresenter.</summary>
    private sealed class ProbeItemsPresenter : ItemsPresenter
    {
        /// <summary>Gets a value indicating whether the measure override ran.</summary>
        internal bool Measured { get; private set; }

        /// <summary>Gets a value indicating whether the arrange override ran.</summary>
        internal bool Arranged { get; private set; }

        /// <summary>Calls the arrange override of the base presenter.</summary>
        /// <param name="size">The allocated size.</param>
        /// <returns>The size the base reports.</returns>
        internal Size ArrangeBase(Size size) => base.ArrangeOverride(size);

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Measured = true;
            return base.MeasureOverride(availableSize);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            Arranged = true;
            return base.ArrangeOverride(finalSize);
        }
    }
}
