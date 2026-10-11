// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Ribbon.Primitives;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the description of an element that takes a share of the space left in a ribbon group.</summary>
public sealed class StarLayoutInfoTests
{
    /// <summary>A smallest width.</summary>
    private const double MinWidth = 50;

    /// <summary>A width below the smallest width.</summary>
    private const double Narrow = 20;

    /// <summary>A width above the smallest width.</summary>
    private const double Wide = 80;

    /// <summary>Verifies the starting values: no share, no width, no lower limit and no upper limit.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StartsWithoutShareAndLimits()
    {
        var info = new StarLayoutInfo();

        await Assert.That(info.RequestedStarWeight).IsEqualTo(0);
        await Assert.That(info.RequestedStarMinWidth).IsEqualTo(0);
        await Assert.That(info.RequestedStarMaxWidth).IsEqualTo(double.PositiveInfinity);
        await Assert.That(info.AllocatedStarWidth).IsEqualTo(0);
    }

    /// <summary>Verifies the largest and the allocated width never fall below the smallest width, also when that is raised later.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WidthsAreRaisedToTheSmallestWidth()
    {
        var info = new StarLayoutInfo { RequestedStarMaxWidth = Narrow, AllocatedStarWidth = Narrow };
        double[] before = [info.RequestedStarMaxWidth, info.AllocatedStarWidth];
        info.RequestedStarMinWidth = MinWidth;
        double[] raised = [info.RequestedStarMaxWidth, info.AllocatedStarWidth];
        info.RequestedStarMaxWidth = Wide;
        info.AllocatedStarWidth = Wide;
        double[] above = [info.RequestedStarMaxWidth, info.AllocatedStarWidth];
        info.RequestedStarMinWidth = 0;
        info.AllocatedStarWidth = Narrow;

        await Assert.That(before).IsEquivalentTo([Narrow, Narrow]);
        await Assert.That(raised).IsEquivalentTo([MinWidth, MinWidth]);
        await Assert.That(above).IsEquivalentTo([Wide, Wide]);
        await Assert.That(info.AllocatedStarWidth).IsEqualTo(Narrow);
    }

    /// <summary>Verifies shares and limits that make no sense are refused.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ValuesAreValidated()
    {
        var info = new StarLayoutInfo { RequestedStarWeight = 1, RequestedStarMaxWidth = double.PositiveInfinity };

        await Assert.That(() => info.RequestedStarWeight = -1).Throws<ArgumentException>();
        await Assert.That(() => info.RequestedStarWeight = double.NaN).Throws<ArgumentException>();
        await Assert.That(() => info.RequestedStarWeight = double.PositiveInfinity).Throws<ArgumentException>();
        await Assert.That(() => info.RequestedStarMinWidth = -1).Throws<ArgumentException>();
        await Assert.That(() => info.RequestedStarMinWidth = double.PositiveInfinity).Throws<ArgumentException>();
        await Assert.That(() => info.RequestedStarMaxWidth = 0).Throws<ArgumentException>();
        await Assert.That(() => info.RequestedStarMaxWidth = double.NaN).Throws<ArgumentException>();
        await Assert.That(info.RequestedStarWeight).IsEqualTo(1);
    }
}
