// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Tests visual coordinate-space conversion.</summary>
public class VisualTransformTests
{
    /// <summary>The child horizontal offset.</summary>
    private const double OffsetX = 10;

    /// <summary>The child vertical offset.</summary>
    private const double OffsetY = 20;

    /// <summary>The local point's horizontal coordinate.</summary>
    private const double LocalX = 1;

    /// <summary>The local point's vertical coordinate.</summary>
    private const double LocalY = 2;

    /// <summary>Verifies ancestor and descendant transforms accumulate offsets and invert.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task TransformToAncestorAndDescendantRoundTrip()
    {
        ContainerVisual root = new();
        ContainerVisual child = new() { Offset = new(OffsetX, OffsetY) };
        _ = root.Children.Add(child);
        Point local = new(LocalX, LocalY);
        Point expected = new(LocalX + OffsetX, LocalY + OffsetY);

        var toRoot = child.TransformToAncestor(root).Transform(local);
        var back = root.TransformToDescendant(child).Transform(toRoot);

        await Assert.That(toRoot).IsEqualTo(expected);
        await Assert.That(back).IsEqualTo(local);
        await Assert.That(child.PointToScreen(local)).IsEqualTo(expected);
    }
}
