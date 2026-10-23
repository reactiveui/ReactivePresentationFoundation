// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Verifies transient input routing across native popup coordinate conventions.</summary>
public sealed class PopupCoordinateRoutingTests
{
    /// <summary>Uses framebuffer scale independently of absolute desktop geometry support.</summary>
    /// <param name="status">The native geometry status.</param>
    /// <param name="nativeScale">The reported native scale.</param>
    /// <param name="previousScale">The previous managed scale.</param>
    /// <param name="expectedScale">The expected current scale.</param>
    /// <param name="absolute">Whether absolute geometry is available.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 2.0, 1.0, 2.0, true)]
    [Arguments(1, 2.0, 1.0, 2.0, false)]
    [Arguments(1, 3.0, 2.0, 3.0, false)]
    [Arguments(1, 1.0, 3.0, 1.0, false)]
    [Arguments(-4, 0.0, 1.0, 1.0, false)]
    [Arguments(-1, 0.0, 2.0, 2.0, false)]
    public async Task NativeScaleDoesNotDependOnOwnerScale(int status, double nativeScale, double previousScale, double expectedScale, bool absolute)
    {
        var result = PlatformWpfWindow.ResolveClientScale(status, nativeScale, previousScale);

        await Assert.That(result.Scale).IsEqualTo(expectedScale);
        await Assert.That(result.HasScreenGeometry).IsEqualTo(absolute);
    }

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
        var actual = PlatformWpfWindow.SupportsTransientPointerRouting(hasScreenGeometry, coordinateSpace);

        await Assert.That(actual).IsEqualTo(expected);
    }
}
