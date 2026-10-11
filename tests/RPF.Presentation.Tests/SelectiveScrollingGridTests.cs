// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the selective scrolling grid defaults and orientation property.</summary>
public sealed class SelectiveScrollingGridTests
{
    /// <summary>The selective scrolling grid is a grid that defaults to scrolling along both axes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsGridAndDefaultsToBothOrientations()
    {
        var grid = new SelectiveScrollingGrid();
        await Assert.That(grid is Grid).IsTrue();
        await Assert.That(grid.GetValue(SelectiveScrollingGrid.SelectiveScrollingOrientationProperty)).IsEqualTo(SelectiveScrollingOrientation.Both);
    }

    /// <summary>The orientation property stores the value assigned to it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StoresAssignedOrientation()
    {
        var grid = new SelectiveScrollingGrid();
        grid.SetValue(SelectiveScrollingGrid.SelectiveScrollingOrientationProperty, SelectiveScrollingOrientation.Horizontal);
        await Assert.That(grid.GetValue(SelectiveScrollingGrid.SelectiveScrollingOrientationProperty)).IsEqualTo(SelectiveScrollingOrientation.Horizontal);
    }
}
