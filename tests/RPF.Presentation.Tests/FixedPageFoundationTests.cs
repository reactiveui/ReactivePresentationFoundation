// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the independently usable fixed page foundation.</summary>
public sealed class FixedPageFoundationTests
{
    /// <summary>Verifies page defaults and property storage.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsAndPageMetadataMatchFixedPageContract()
    {
        const double contentX = 1;
        const double contentY = 2;
        const double contentWidth = 30;
        const double contentHeight = 40;
        const double bleedX = -1;
        const double bleedY = -2;
        const double bleedWidth = 50;
        const double bleedHeight = 60;
        var page = new FixedPage();
        await Assert.That(page.Background).IsSameReferenceAs(Brushes.White);
        await Assert.That(page.ContentBox).IsEqualTo(Rect.Empty);
        await Assert.That(page.BleedBox).IsEqualTo(Rect.Empty);
        await Assert.That(page.PrintTicket).IsNull();
        var ticket = new object();
        page.PrintTicket = ticket;
        page.ContentBox = new(contentX, contentY, contentWidth, contentHeight);
        page.BleedBox = new(bleedX, bleedY, bleedWidth, bleedHeight);
        await Assert.That(page.PrintTicket).IsSameReferenceAs(ticket);
        await Assert.That(page.ContentBox).IsEqualTo(new(contentX, contentY, contentWidth, contentHeight));
        await Assert.That(page.BleedBox).IsEqualTo(new(bleedX, bleedY, bleedWidth, bleedHeight));
    }

    /// <summary>Verifies that pages own both visual and logical children.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupChildrenHaveLogicalAndVisualOwnership()
    {
        var page = new FixedPage();
        var child = new Border();
        ((IAddChild)page).AddChild(child);
        await Assert.That(page.Children.Count).IsEqualTo(1);
        await Assert.That(child.Parent).IsSameReferenceAs(page);
        await Assert.That(VisualTreeHelper.GetParent(child)).IsSameReferenceAs(page);
        await Assert.That(() => ((IAddChild)page).AddChild(new())).Throws<ArgumentException>();
        await Assert.That(() => ((IAddChild)page).AddText("content")).Throws<ArgumentException>();
        ((IAddChild)page).AddText(" \r\n\t");
        page.Children.Remove(child);
        await Assert.That(child.Parent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(child)).IsNull();
    }

    /// <summary>Verifies independent attached offsets and precedence during layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LayoutUsesFixedPageOffsetsAndInvalidatesOnChange()
    {
        const double pageWidth = 100;
        const double pageHeight = 80;
        const double childWidth = 20;
        const double childHeight = 10;
        const double rightOffset = 7;
        const double bottomOffset = 8;
        const double canvasLeft = 99;
        const double expectedRightAlignedX = 73;
        const double expectedBottomAlignedY = 62;
        const double leftOffset = 5;
        const double topOffset = 6;
        var page = new FixedPage { Width = pageWidth, Height = pageHeight };
        var child = new Border { Width = childWidth, Height = childHeight };
        _ = page.Children.Add(child);
        FixedPage.SetRight(child, rightOffset);
        FixedPage.SetBottom(child, bottomOffset);
        Canvas.SetLeft(child, canvasLeft);
        page.Measure(new(pageWidth, pageHeight));
        page.Arrange(new(0, 0, pageWidth, pageHeight));
        await Assert.That(child.Bounds).IsEqualTo(new(expectedRightAlignedX, expectedBottomAlignedY, childWidth, childHeight));
        FixedPage.SetLeft(child, leftOffset);
        FixedPage.SetTop(child, topOffset);
        await Assert.That(page.IsArrangeValid).IsFalse();
        page.Arrange(new(0, 0, pageWidth, pageHeight));
        await Assert.That(child.Bounds).IsEqualTo(new(leftOffset, topOffset, childWidth, childHeight));
    }

    /// <summary>Verifies URI context and the fixed page coordinate direction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UriContextAndForcedLeftToRightAreRetained()
    {
        var page = new FixedPage { FlowDirection = FlowDirection.RightToLeft };
        var uri = new Uri("https://example.com/page.xaml");
        ((IUriContext)page).BaseUri = uri;
        await Assert.That(((IUriContext)page).BaseUri).IsEqualTo(uri);
        await Assert.That(page.GetValue(System.Windows.Navigation.BaseUriHelper.BaseUriProperty)).IsEqualTo(uri);
        await Assert.That(page.FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        var child = new Border();
        FixedPage.SetLeft(child, double.PositiveInfinity);
        await Assert.That(FixedPage.GetLeft(child)).IsEqualTo(double.PositiveInfinity);
        await Assert.That(double.IsNaN(FixedPage.GetTop(child))).IsTrue();
        await Assert.That(static () => FixedPage.GetLeft(null!)).Throws<ArgumentNullException>();
    }
}
