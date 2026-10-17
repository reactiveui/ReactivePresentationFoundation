// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies transient input routing across native popup coordinate conventions.</summary>
public sealed class PopupCoordinateRoutingTests
{
    /// <summary>Routes pointer notifications whenever the host exposes one coherent comparison space.</summary>
    /// <param name="hasScreenGeometry">Whether absolute desktop geometry is available.</param>
    /// <param name="coordinateSpace">The host popup coordinate convention.</param>
    /// <param name="expected">The expected routing decision.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(true, PopupCoordinateSpace.Screen, true)]
    [Arguments(true, PopupCoordinateSpace.OwnerClient, true)]
    [Arguments(false, PopupCoordinateSpace.OwnerClient, true)]
    [Arguments(false, PopupCoordinateSpace.Screen, false)]
    public async Task TransientPointerRoutingRequiresAComparableCoordinateSpace(
        bool hasScreenGeometry,
        PopupCoordinateSpace coordinateSpace,
        bool expected)
    {
        var actual = RustWpfWindow.SupportsTransientPointerRouting(hasScreenGeometry, coordinateSpace);

        await Assert.That(actual).IsEqualTo(expected);
    }
}
