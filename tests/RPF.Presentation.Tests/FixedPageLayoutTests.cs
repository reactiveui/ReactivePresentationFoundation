// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies measure, visual and logical child exposure and attached property metadata of FixedPage.</summary>
public sealed class FixedPageLayoutTests
{
    /// <summary>The size of a measured child.</summary>
    private const double ChildSize = 25;

    /// <summary>The available width and height of a measurement.</summary>
    private const double AvailableSize = 10;

    /// <summary>The number of children added to a page.</summary>
    private const int ChildCount = 2;

    /// <summary>The first index beyond the children.</summary>
    private const int OutOfRangeIndex = 2;

    /// <summary>The expected desired size of a sized child.</summary>
    private static readonly Size ExpectedChildSize = new(ChildSize, ChildSize);

    /// <summary>Verifies that measuring gives children unlimited space and reports no desired size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MeasureGivesChildrenInfiniteSpaceAndReportsEmptyDesiredSize()
    {
        FixedPage page = new();
        Border child = new() { Width = ChildSize, Height = ChildSize };
        _ = page.Children.Add(child);
        page.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(page.DesiredSize).IsEqualTo(default(Size));
        await Assert.That(child.DesiredSize).IsEqualTo(ExpectedChildSize);
    }

    /// <summary>Verifies the visual and logical children and the bounds checks of the visual child accessor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VisualAndLogicalChildrenMirrorTheChildCollection()
    {
        FixedPage page = new();
        await Assert.That(VisualTreeHelper.GetChildrenCount(page)).IsEqualTo(0);
        Border first = new();
        Border second = new();
        _ = page.Children.Add(first);
        _ = page.Children.Add(second);
        await Assert.That(VisualTreeHelper.GetChildrenCount(page)).IsEqualTo(ChildCount);
        await Assert.That(VisualTreeHelper.GetChild(page, 1)).IsSameReferenceAs(second);
        await Assert.That(() => VisualTreeHelper.GetChild(page, OutOfRangeIndex)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => VisualTreeHelper.GetChild(page, -1)).Throws<ArgumentOutOfRangeException>();
        List<object> logical = [];
        foreach (var item in LogicalTreeHelper.GetChildren(page))
        {
            logical.Add(item);
        }

        await Assert.That(logical.Count).IsEqualTo(ChildCount);
        await Assert.That(logical[0]).IsSameReferenceAs(first);
    }

    /// <summary>Verifies the defaults and parent-arrange metadata of the attached offsets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedOffsetsDefaultToNaNAndAffectParentArrange()
    {
        foreach (var property in new DependencyProperty[] { FixedPage.LeftProperty, FixedPage.TopProperty, FixedPage.RightProperty, FixedPage.BottomProperty })
        {
            var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(FixedPage));
            await Assert.That(double.IsNaN((double)metadata.DefaultValue!)).IsTrue();
            await Assert.That(metadata.AffectsParentArrange).IsTrue();
        }

        await Assert.That(FixedPage.NavigateUriProperty.PropertyType).IsEqualTo(typeof(Uri));
        await Assert.That(FixedPage.PrintTicketProperty.PropertyType).IsEqualTo(typeof(object));
    }
}
