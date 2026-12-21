// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;

namespace RPF.Presentation.Tests;

/// <summary>Checks explicit automation set metadata after a peer has already been created.</summary>
public sealed class GroupPeerSetMetadataTests
{
    /// <summary>Verifies that changing and clearing explicit set metadata updates the existing peer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingPeerReadsChangedAndClearedSetMetadata()
    {
        const int position = 2;
        const int size = 4;
        var owner = new GroupItem();
        var peer = new GroupItemAutomationPeer(owner);
        await Assert.That(peer.GetPositionInSet()).IsEqualTo(-1);
        await Assert.That(peer.GetSizeOfSet()).IsEqualTo(-1);
        AutomationProperties.SetPositionInSet(owner, position);
        AutomationProperties.SetSizeOfSet(owner, size);
        await Assert.That(peer.GetPositionInSet()).IsEqualTo(position);
        await Assert.That(peer.GetSizeOfSet()).IsEqualTo(size);
        owner.ClearValue(AutomationProperties.PositionInSetProperty);
        owner.ClearValue(AutomationProperties.SizeOfSetProperty);
        await Assert.That(peer.GetPositionInSet()).IsEqualTo(-1);
        await Assert.That(peer.GetSizeOfSet()).IsEqualTo(-1);
    }
}
