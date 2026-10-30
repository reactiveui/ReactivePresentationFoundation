// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that ActualWidth and ActualHeight track arranged sizes and notify changes as WPF does.</summary>
public sealed partial class FrameworkElementLayoutPropertyParityTests
{
    /// <summary>The first arranged width.</summary>
    private const double FirstWidth = 120D;

    /// <summary>The first arranged height.</summary>
    private const double FirstHeight = 40D;

    /// <summary>The widened arrangement.</summary>
    private const double WiderWidth = 150D;

    /// <summary>The taller arrangement.</summary>
    private const double TallerHeight = 60D;

    /// <summary>A width offset smaller than WPF's relative size tolerance for a 120-unit dimension.</summary>
    private const double JitterOffset = 1e-14;

    /// <summary>A width that differs from the first arrangement only by sub-tolerance jitter.</summary>
    private const double JitterWidth = FirstWidth + JitterOffset;

    /// <summary>The square extent offered to each measurement.</summary>
    private const double MeasureExtent = 400D;

    /// <summary>The available space offered to each measurement.</summary>
    private static readonly Size AvailableSize = new(MeasureExtent, MeasureExtent);

    /// <summary>The arranged size reads from the CLR properties and their identifiers after an arrangement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActualSizeReadsArrangedSizeThroughCLRAndIdentifiers()
    {
        var element = new SizeProbe();
        element.Measure(AvailableSize);
        element.Arrange(new(0, 0, FirstWidth, FirstHeight));

        await Assert.That(element.ActualWidth).IsEqualTo(FirstWidth);
        await Assert.That(element.ActualHeight).IsEqualTo(FirstHeight);
        await Assert.That(element.GetValue(FrameworkElement.ActualWidthProperty)).IsEqualTo(FirstWidth);
        await Assert.That(element.GetValue(FrameworkElement.ActualHeightProperty)).IsEqualTo(FirstHeight);
    }

    /// <summary>Arranging notifies each changed dimension once with its previous and new value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrangeNotifiesOnlyChangedDimensionsWithPreviousAndNewValues()
    {
        var element = new SizeProbe();
        element.Measure(AvailableSize);
        element.Arrange(new(0, 0, FirstWidth, FirstHeight));
        await Assert.That(element.WidthChanges).IsEquivalentTo([new SizeChange(0, FirstWidth)], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(element.HeightChanges).IsEquivalentTo([new SizeChange(0, FirstHeight)], TUnit.Assertions.Enums.CollectionOrdering.Matching);

        element.Arrange(new(0, 0, WiderWidth, FirstHeight));
        await Assert.That(element.WidthChanges).IsEquivalentTo([new SizeChange(0, FirstWidth), new SizeChange(FirstWidth, WiderWidth)], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(element.HeightChanges).IsEquivalentTo([new SizeChange(0, FirstHeight)], TUnit.Assertions.Enums.CollectionOrdering.Matching);

        element.Arrange(new(0, 0, WiderWidth, TallerHeight));
        await Assert.That(element.HeightChanges).IsEquivalentTo([new SizeChange(0, FirstHeight), new SizeChange(FirstHeight, TallerHeight)], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(element.ActualWidth).IsEqualTo(WiderWidth);
        await Assert.That(element.ActualHeight).IsEqualTo(TallerHeight);
    }

    /// <summary>Repeating an arrangement, or changing a size below WPF's tolerance, raises no notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnchangedOrJitteredArrangementRaisesNoNotification()
    {
        var element = new SizeProbe();
        element.Measure(AvailableSize);
        element.Arrange(new(0, 0, FirstWidth, FirstHeight));
        var notifications = element.WidthChanges.Count + element.HeightChanges.Count;

        element.Arrange(new(0, 0, FirstWidth, FirstHeight));
        element.Arrange(new(0, 0, JitterWidth, FirstHeight));

        await Assert.That(element.WidthChanges.Count + element.HeightChanges.Count).IsEqualTo(notifications);
        await Assert.That(element.GetValue(FrameworkElement.ActualWidthProperty)).IsEqualTo(FirstWidth);
    }

    /// <summary>Collapsing reports a zero actual size and restoring reports the retained arranged size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollapseAndRestoreUpdateActualSizeWithoutRearranging()
    {
        var element = new SizeProbe();
        element.Measure(AvailableSize);
        element.Arrange(new(0, 0, FirstWidth, FirstHeight));

        element.Visibility = Visibility.Collapsed;
        await Assert.That(element.ActualWidth).IsEqualTo(0D);
        await Assert.That(element.ActualHeight).IsEqualTo(0D);
        await Assert.That(element.GetValue(FrameworkElement.ActualWidthProperty)).IsEqualTo(0D);
        await Assert.That(element.GetValue(FrameworkElement.ActualHeightProperty)).IsEqualTo(0D);
        await Assert.That(element.WidthChanges).IsEquivalentTo([new SizeChange(0, FirstWidth), new SizeChange(FirstWidth, 0)], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(element.HeightChanges).IsEquivalentTo([new SizeChange(0, FirstHeight), new SizeChange(FirstHeight, 0)], TUnit.Assertions.Enums.CollectionOrdering.Matching);

        element.Visibility = Visibility.Visible;
        await Assert.That(element.ActualWidth).IsEqualTo(FirstWidth);
        await Assert.That(element.GetValue(FrameworkElement.ActualWidthProperty)).IsEqualTo(FirstWidth);
        SizeChange[] expectedWidths = [new SizeChange(0, FirstWidth), new SizeChange(FirstWidth, 0), new SizeChange(0, FirstWidth)];
        await Assert.That(element.WidthChanges).IsEquivalentTo(expectedWidths, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Publishing a size change does not invalidate the element's measurement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActualSizePublicationDoesNotInvalidateMeasure()
    {
        var element = new SizeProbe();
        element.Measure(AvailableSize);
        await Assert.That(element.IsMeasureValid).IsTrue();

        element.Arrange(new(0, 0, FirstWidth, FirstHeight));
        await Assert.That(element.IsMeasureValid).IsTrue();
    }

    /// <summary>A recorded size change describes the previous and new published value.</summary>
    /// <param name="Previous">The value before the change.</param>
    /// <param name="Current">The value after the change.</param>
    private readonly record struct SizeChange(double Previous, double Current);

    /// <summary>Records each published ActualWidth and ActualHeight change.</summary>
    private sealed class SizeProbe : FrameworkElement
    {
        /// <summary>Gets the width changes in publication order.</summary>
        public List<SizeChange> WidthChanges { get; } = [];

        /// <summary>Gets the height changes in publication order.</summary>
        public List<SizeChange> HeightChanges { get; } = [];

        /// <summary>Records actual size publications.</summary>
        /// <param name="e">The property change.</param>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (ReferenceEquals(e.Property, ActualWidthProperty))
            {
                WidthChanges.Add(new((double)e.OldValue!, (double)e.NewValue!));
            }
            else if (ReferenceEquals(e.Property, ActualHeightProperty))
            {
                HeightChanges.Add(new((double)e.OldValue!, (double)e.NewValue!));
            }
        }
    }
}
