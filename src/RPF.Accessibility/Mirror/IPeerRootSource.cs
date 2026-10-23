// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace RPF.Accessibility.Mirror;

/// <summary>Supplies the peers at the top of the tree, which are the children of the application root.</summary>
internal interface IPeerRootSource
{
    /// <summary>Adds the top-level peers, in order, to a list. It runs on the UI thread.</summary>
    /// <param name="roots">The list to fill.</param>
    void CollectRoots(List<AutomationPeer> roots);
}
