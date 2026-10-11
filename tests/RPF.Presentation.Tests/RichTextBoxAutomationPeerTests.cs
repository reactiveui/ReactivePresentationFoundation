// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace RPF.Presentation.Tests;

/// <summary>Verifies <see cref="RichTextBoxAutomationPeer"/>.</summary>
public sealed class RichTextBoxAutomationPeerTests
{
    /// <summary>The peer reports a document control and is created by the control.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PeerDescribesTheRichTextBox()
    {
        var box = new RichTextBox();
        var peer = UIElementAutomationPeer.CreatePeerForElement(box);

        await Assert.That(peer).IsTypeOf<RichTextBoxAutomationPeer>();
        await Assert.That(peer!.GetAutomationControlType()).IsEqualTo(AutomationControlType.Document);
        await Assert.That(peer.GetClassName()).IsEqualTo("RichTextBox");
        await Assert.That(peer).IsAssignableTo<TextAutomationPeer>();
    }
}
