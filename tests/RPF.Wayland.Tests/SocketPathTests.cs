// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Tests;

/// <summary>Checks compositor socket discovery follows libwayland's rules.</summary>
public class SocketPathTests
{
    /// <summary>A relative display name resolves under the runtime directory.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RelativeNameUsesRuntimeDirectory()
    {
        await Assert.That(WaylandConnection.ResolveSocketPath("wayland-1", "/run/user/1000")).IsEqualTo("/run/user/1000/wayland-1");
    }

    /// <summary>An unset name falls back to wayland-0.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task MissingNameDefaultsToWayland0()
    {
        await Assert.That(WaylandConnection.ResolveSocketPath(null, "/run/user/1000")).IsEqualTo("/run/user/1000/wayland-0");
    }

    /// <summary>An absolute name is used as it stands and needs no runtime directory.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AbsoluteNameIsUsedDirectly()
    {
        await Assert.That(WaylandConnection.ResolveSocketPath("/tmp/custom.sock", null)).IsEqualTo("/tmp/custom.sock");
    }

    /// <summary>A relative name without an absolute runtime directory is an error.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RelativeNameNeedsAbsoluteRuntimeDirectory()
    {
        var failed = false;
        try
        {
            _ = WaylandConnection.ResolveSocketPath("wayland-0", "relative");
        }
        catch (WaylandProtocolException)
        {
            failed = true;
        }

        await Assert.That(failed).IsTrue();
    }
}
