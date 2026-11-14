// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Ribbon.Tests;

/// <summary>Presents windows and popups without an operating system window, and records where each popup was placed.</summary>
internal sealed class TestWindowHostFactory : IPresentationHostFactory
{
    /// <summary>Guards the list of hosts, which tests on several threads add to.</summary>
    private readonly Lock _gate = new();

    /// <summary>The hosts that were created, in the order of their creation.</summary>
    private readonly List<TestWindowHost> _hosts = [];

    /// <inheritdoc/>
    public IWindowHost Create(Window window)
    {
        var host = new TestWindowHost(window);
        lock (_gate)
        {
            _hosts.Add(host);
        }

        return host;
    }

    /// <summary>Finds the host of a window.</summary>
    /// <param name="window">The window or the window of a popup.</param>
    /// <returns>The host; null when the window was never presented.</returns>
    internal TestWindowHost? Find(Window window)
    {
        lock (_gate)
        {
            return _hosts.FindLast(host => ReferenceEquals(host.Window, window));
        }
    }

    /// <summary>Finds the host of the newest window a window owns, which is how a popup is presented.</summary>
    /// <param name="owner">The owner.</param>
    /// <returns>The host; null when the owner owns no presented window.</returns>
    internal TestWindowHost? FindOwned(Window owner)
    {
        lock (_gate)
        {
            return _hosts.FindLast(host => ReferenceEquals(host.Window.Owner, owner));
        }
    }
}
