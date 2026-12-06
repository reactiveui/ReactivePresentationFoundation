// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the provider of a peer leaves the native window handle to the host provider, as WPF does.</summary>
public sealed class AutomationPeerNativeWindowHandleTests
{
    /// <summary>The UI Automation identifier of the native window handle property.</summary>
    private const int NativeWindowHandlePropertyId = 30_020;

    /// <summary>The UI Automation identifier of the process id property.</summary>
    private const int ProcessIdPropertyId = 30_002;

    /// <summary>Covers AutomationPeerProvider.GetPropertyValue: a peer answers null for the native window handle, as WPF does, and still answers the process id.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PeerProviderDoesNotReportANativeWindowHandle()
    {
        var provider = new ExposedPeer(new Button()).Provider;

        await Assert.That(provider).IsNotNull();
        await Assert.That(provider!.GetPropertyValue(NativeWindowHandlePropertyId)).IsNull();
        await Assert.That(provider.GetPropertyValue(ProcessIdPropertyId)).IsEqualTo(Environment.ProcessId);
    }

    /// <summary>A peer that gives its own provider.</summary>
    /// <param name="owner">The element.</param>
    private sealed class ExposedPeer(Button owner) : ButtonAutomationPeer(owner)
    {
        /// <summary>Gets the provider of the peer.</summary>
        public IRawElementProviderSimple? Provider => ProviderFromPeer(this);
    }
}
