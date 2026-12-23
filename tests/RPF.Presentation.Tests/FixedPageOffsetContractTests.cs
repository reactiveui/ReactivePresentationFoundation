// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks fixed page offset precedence and repeated arrangement.</summary>
public sealed class FixedPageOffsetContractTests
{
    /// <summary>Explicit leading offsets win; clearing them restores trailing positioning.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ClearingLeadingOffsetsRestoresTrailingPosition()
    {
        const int negativeRight = -5;
        const int outsideY = 73;
        const int pageHeight = 80;
        const int trailingX = 69;
        const int childHeight = 10;
        const int negativeBottom = -3;
        const int right = 11;
        const int left = 7;
        const int trailingY = 57;
        const int top = 9;
        const int bottom = 13;
        const int outsideX = 85;
        const int pageWidth = 100;
        const int childWidth = 20;
        var page = new FixedPage { Width = pageWidth, Height = pageHeight };
        var child = new Border { Width = childWidth, Height = childHeight };
        _ = page.Children.Add(child);
        FixedPage.SetLeft(child, left);
        FixedPage.SetTop(child, top);
        FixedPage.SetRight(child, right);
        FixedPage.SetBottom(child, bottom);
        page.Measure(new(pageWidth, pageHeight));
        page.Arrange(new(0, 0, pageWidth, pageHeight));
        await Assert.That(VisualTreeHelper.GetOffset(child)).IsEqualTo(new(left, top));
        child.ClearValue(FixedPage.LeftProperty);
        child.ClearValue(FixedPage.TopProperty);
        page.Arrange(new(0, 0, pageWidth, pageHeight));
        await Assert.That(VisualTreeHelper.GetOffset(child)).IsEqualTo(new(trailingX, trailingY));
        FixedPage.SetRight(child, negativeRight);
        FixedPage.SetBottom(child, negativeBottom);
        page.Arrange(new(0, 0, pageWidth, pageHeight));
        await Assert.That(VisualTreeHelper.GetOffset(child)).IsEqualTo(new(outsideX, outsideY));
    }
}
