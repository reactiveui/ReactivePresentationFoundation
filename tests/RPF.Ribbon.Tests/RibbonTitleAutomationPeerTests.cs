// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace RPF.Ribbon.Tests;

/// <summary>Tests how the title of the ribbon is exposed to UI Automation.</summary>
public sealed class RibbonTitleAutomationPeerTests
{
    /// <summary>A title.</summary>
    private const string Title = "Document - Application";

    /// <summary>Verifies the peer is a header that is no content element and is named after the type of its owner.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerIsAHeaderThatIsNoContent()
    {
        var presenter = new ContentPresenter { Content = Title };
        var peer = new RibbonTitleAutomationPeer(presenter);

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Header);
        await Assert.That(peer.IsContentElement()).IsFalse();
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(ContentPresenter));
    }

    /// <summary>Verifies the name of the peer is the content of a presenter as text, and the name of an element that presents no content is its own.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task NameIsTheContentOfThePresenter()
    {
        var presenter = new ContentPresenter { Content = Title };
        var empty = new ContentPresenter();
        var named = new Border();
        AutomationProperties.SetName(named, Title);

        var presenterName = new RibbonTitleAutomationPeer(presenter).GetName();
        var emptyName = new RibbonTitleAutomationPeer(empty).GetName();
        var borderName = new RibbonTitleAutomationPeer(named).GetName();

        await Assert.That(presenterName).IsEqualTo(Title);
        await Assert.That(emptyName).IsEqualTo(string.Empty);
        await Assert.That(borderName).IsEqualTo(Title);
    }
}
