// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks how the host converts backend geometry into managed client layout.</summary>
[NotInParallel]
public sealed class NativeClientGeometryScaleTests
{
    /// <summary>The logical client width used to check layout updates.</summary>
    private const double ClientWidth = 100.0;

    /// <summary>The logical client height used to check layout updates.</summary>
    private const double ClientHeight = 50.0;

    /// <summary>Local geometry changes scale without advertising desktop coordinates; unknown statuses retain scale.</summary>
    /// <param name="status">The native geometry result.</param>
    /// <param name="nativeScale">The returned scale.</param>
    /// <param name="previousScale">The previously accepted scale.</param>
    /// <param name="expectedScale">The required scale.</param>
    /// <param name="screenGeometry">Whether desktop coordinates are supported.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 2.0, 1.0, 2.0, true)]
    [Arguments(1, 2.0, 1.0, 2.0, false)]
    [Arguments(1, 3.0, 2.0, 3.0, false)]
    [Arguments(1, 1.0, 3.0, 1.0, false)]
    [Arguments(-4, 0.0, 2.0, 2.0, false)]
    [Arguments(-1, 0.0, 3.0, 3.0, false)]
    [Arguments(2, 9.0, 3.0, 3.0, false)]
    public async Task GeometryStatusControlsScaleAndCoordinateCapability(int status, double nativeScale, double previousScale, double expectedScale, bool screenGeometry)
    {
        var result = PlatformWpfWindow.ResolveClientScale(status, nativeScale, previousScale);
        await Assert.That(result.Scale).IsEqualTo(expectedScale);
        await Assert.That(result.HasScreenGeometry).IsEqualTo(screenGeometry);
    }

    /// <summary>Stable native dimensions do not force another managed layout pass.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StableClientGeometrySkipsLayout()
    {
        var window = new CountingWindow { Width = ClientWidth, Height = ClientHeight };

        var changed = PlatformWpfWindow.ApplyClientSize(window, new(ClientWidth, ClientHeight));

        await Assert.That(changed).IsFalse();
        await Assert.That(window.LayoutCount).IsEqualTo(0);
    }

    /// <summary>Changed native dimensions update managed layout once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangedClientGeometryUpdatesLayoutOnce()
    {
        var window = new CountingWindow { Width = ClientWidth, Height = ClientHeight };

        var changed = PlatformWpfWindow.ApplyClientSize(window, new(ClientWidth + 1, ClientHeight));

        await Assert.That(changed).IsTrue();
        await Assert.That(window.LayoutCount).IsEqualTo(1);
        await Assert.That(window.Width).IsEqualTo(ClientWidth + 1);
    }

    /// <summary>Counts explicit client-layout updates.</summary>
    private sealed class CountingWindow : Window
    {
        /// <summary>Gets the number of requested layout passes.</summary>
        internal int LayoutCount { get; private set; }

        /// <inheritdoc/>
        public override void UpdateLayout() => LayoutCount++;
    }
}
