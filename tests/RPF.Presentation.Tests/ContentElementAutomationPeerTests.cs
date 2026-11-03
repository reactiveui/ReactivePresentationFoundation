// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the automation peers for content elements, text elements and hyperlinks.</summary>
public sealed class ContentElementAutomationPeerTests
{
    /// <summary>A content element peer reports the custom identity of its owner.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ContentElementPeerReportsCustomIdentity()
    {
        var peer = new ContentElementAutomationPeer(new Span());

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Custom);
        await Assert.That(peer.GetClassName()).IsEqualTo("Span");
    }

    /// <summary>A content element peer reflects the enabled state of its owner.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ContentElementPeerReflectsIsEnabled()
    {
        var peer = new ContentElementAutomationPeer(new Span { IsEnabled = false });

        await Assert.That(peer.IsEnabled()).IsFalse();
    }

    /// <summary>A content element peer exposes no children.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ContentElementPeerHasNoChildren()
    {
        var peer = new ContentElementAutomationPeer(new Span());

        await Assert.That(peer.GetChildren().Count).IsEqualTo(0);
    }

    /// <summary>A framework content element peer exposes the automation id of its owner.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkContentElementPeerReportsTheAutomationId()
    {
        var span = new Span();
        AutomationProperties.SetAutomationId(span, "span-id");
        var peer = new FrameworkContentElementAutomationPeer(span);

        await Assert.That(peer.GetAutomationId()).IsEqualTo("span-id");
    }

    /// <summary>A text element with no layout bounds is reported as offscreen.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TextElementPeerIsOffscreenWithoutBounds()
    {
        var peer = new TextElementAutomationPeer(new Run("text"));

        await Assert.That(peer.IsOffscreen()).IsTrue();
        await Assert.That(peer.GetChildren().Count).IsEqualTo(0);
    }

    /// <summary>A hyperlink peer exposes the invoke pattern and the hyperlink identity.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HyperlinkPeerExposesTheInvokePattern()
    {
        var peer = new HyperlinkAutomationPeer(new Hyperlink());

        await Assert.That(peer.GetPattern(PatternInterface.Invoke)).IsSameReferenceAs(peer);
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Hyperlink);
        await Assert.That(peer.GetClassName()).IsEqualTo("Hyperlink");
    }

    /// <summary>Invoking a hyperlink raises its navigation request.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HyperlinkInvokeRaisesTheNavigationRequest()
    {
        var hyperlink = new Hyperlink { NavigateUri = new("https://example.com/") };
        var raised = false;
        hyperlink.RequestNavigate += (_, _) => raised = true;
        var provider = (IInvokeProvider)new HyperlinkAutomationPeer(hyperlink);

        provider.Invoke();

        await Assert.That(raised).IsTrue();
    }

    /// <summary>A disabled hyperlink rejects invoke requests.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HyperlinkInvokeRejectsADisabledHyperlink()
    {
        var hyperlink = new Hyperlink { NavigateUri = new("https://example.com/"), IsEnabled = false };
        var provider = (IInvokeProvider)new HyperlinkAutomationPeer(hyperlink);

        await Assert.That(() => provider.Invoke()).Throws<ElementNotEnabledException>();
    }
}
