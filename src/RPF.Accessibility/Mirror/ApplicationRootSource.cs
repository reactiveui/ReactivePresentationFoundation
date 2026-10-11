// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Automation.Peers;

namespace RPF.Accessibility.Mirror;

/// <summary>Takes the roots of the peer tree from the windows of an application.</summary>
internal sealed class ApplicationRootSource : IPeerRootSource
{
    /// <summary>The application whose windows are the roots.</summary>
    private readonly Application _application;

    /// <summary>Initializes a new instance of the <see cref="ApplicationRootSource"/> class.</summary>
    /// <param name="application">The application.</param>
    internal ApplicationRootSource(Application application) => _application = application;

    /// <inheritdoc/>
    public void CollectRoots(List<AutomationPeer> roots)
    {
        var windows = _application.Windows;
        for (var index = 0; index < windows.Count; index++)
        {
            if (UIElementAutomationPeer.CreatePeerForElement(windows[index]) is { } peer)
            {
                roots.Add(peer);
            }
        }
    }
}
