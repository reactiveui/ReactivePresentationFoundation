// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies fixed-page automation identity and the page's peer factory.</summary>
public sealed class FixedPageAutomationPeerTests
{
    /// <summary>Verifies the canonical pane role, class name and owner association.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectPeerUsesFixedPageIdentity()
    {
        var page = new FixedPage();
        var peer = new FixedPageAutomationPeer(page);
        await Assert.That(peer.Owner).IsSameReferenceAs(page);
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(FixedPage));
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Pane);
        await Assert.That(static () => new FixedPageAutomationPeer(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the page creates and caches its canonical peer and inherits framework metadata behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PageFactoryCreatesCanonicalPeerWithFrameworkMetadata()
    {
        const string pageName = "FixedPageName";
        const string accessibleName = "Printed page";
        var page = new FixedPage { Name = pageName };
        AutomationProperties.SetName(page, accessibleName);
        var peer = UIElementAutomationPeer.CreatePeerForElement(page);
        await Assert.That(peer).IsTypeOf<FixedPageAutomationPeer>();
        await Assert.That(UIElementAutomationPeer.FromElement(page)).IsSameReferenceAs(peer);
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(page)).IsSameReferenceAs(peer);
        await Assert.That(peer!.GetAutomationId()).IsEqualTo(pageName);
        await Assert.That(peer.GetName()).IsEqualTo(accessibleName);
    }
}
