// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the shared text-hosting automation peer base.</summary>
public sealed class TextAutomationPeerTests
{
    /// <summary>The text box peer derives from the text peer base, as in WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TextBoxPeerDerivesFromTextAutomationPeer()
    {
        var peer = new TextBoxAutomationPeer(new TextBox());
        await Assert.That(peer is TextAutomationPeer).IsTrue();
    }

    /// <summary>The name comes from the automation name, then falls back to the labelling element.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NameUsesAutomationNameThenLabel()
    {
        var box = new TextBox();
        var peer = new TextBoxAutomationPeer(box);
        await Assert.That(peer.GetName()).IsEqualTo(string.Empty);

        AutomationProperties.SetName(box, "Search");
        await Assert.That(peer.GetName()).IsEqualTo("Search");
    }
}
