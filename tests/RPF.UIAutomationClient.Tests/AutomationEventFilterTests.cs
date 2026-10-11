// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using RPF.UiaCore;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Verifies that peers raise only the events that a client of the platform asked for, as WPF's event map does.</summary>
[NotInParallel]
public sealed class AutomationEventFilterTests
{
    /// <summary>The number of events that reach the core once the property event is advised.</summary>
    private const int EventsAfterAdvice = 2;

    /// <summary>With no client, no event has a listener.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WithoutClientsNoEventHasAListener()
    {
        AutomationInteropCore.Install(null);
        await Assert.That(AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked)).IsFalse();
        await Assert.That(AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)).IsFalse();
    }

    /// <summary>A listener exists only for the events that the clients asked for.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ListenerExistsOnlyForAdvisedEvents()
    {
        AdvisingCore core = new();
        _ = core.Advised.Add(InvokePatternIdentifiers.InvokedEvent.Id);
        _ = core.Advised.Add(AutomationElementIdentifiers.AutomationPropertyChangedEvent.Id);
        AutomationInteropCore.Install(core);
        try
        {
            await Assert.That(AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked)).IsTrue();
            await Assert.That(AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)).IsTrue();
            await Assert.That(AutomationPeer.ListenerExists(AutomationEvents.MenuOpened)).IsFalse();
            await Assert.That(AutomationPeer.ListenerExists(AutomationEvents.StructureChanged)).IsFalse();
            await Assert.That(AutomationPeer.ListenerExists(AutomationEvents.Notification)).IsFalse();
        }
        finally
        {
            AutomationInteropCore.Install(null);
        }
    }

    /// <summary>A peer raises an event into the core only when a client asked for it, and a property change only when property changes were asked for.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeersRaiseOnlyAdvisedEvents()
    {
        AdvisingCore core = new();
        _ = core.Advised.Add(InvokePatternIdentifiers.InvokedEvent.Id);
        AutomationInteropCore.Install(core);
        try
        {
            var peer = UIElementAutomationPeer.CreatePeerForElement(new Button())!;
            peer.RaiseAutomationEvent(AutomationEvents.InvokePatternOnInvoked);
            peer.RaiseAutomationEvent(AutomationEvents.MenuOpened);
            peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, "old", "new");
            var beforeProperties = core.Events.Count;
            _ = core.Advised.Add(AutomationElementIdentifiers.AutomationPropertyChangedEvent.Id);
            peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, "new", "newer");
            await Assert.That(beforeProperties).IsEqualTo(1);
            await Assert.That(core.Events[0]).IsEqualTo($"event {InvokePatternIdentifiers.InvokedEvent.Id}");
            await Assert.That(core.Events.Count).IsEqualTo(EventsAfterAdvice);
            await Assert.That(core.Events[1]).IsEqualTo($"property {AutomationElementIdentifiers.NameProperty.Id}");
        }
        finally
        {
            AutomationInteropCore.Install(null);
        }
    }

    /// <summary>A core that listens for the events that it was told about.</summary>
    private sealed class AdvisingCore : IAutomationInteropCore
    {
        /// <inheritdoc/>
        public bool ClientsAreListening => true;

        /// <summary>Gets the identifiers of the events that clients asked for.</summary>
        internal HashSet<int> Advised { get; } = [];

        /// <summary>Gets the events that reached the core, as readable text.</summary>
        internal List<string> Events { get; } = [];

        /// <inheritdoc/>
        public bool IsEventAdvised(int eventId) => Advised.Contains(eventId);

        /// <inheritdoc/>
        public IntPtr ReturnRawElementProvider(IntPtr hwnd, IntPtr wordParameter, IntPtr longParameter, IRawElementProviderSimple el) => IntPtr.Zero;

        /// <inheritdoc/>
        public IRawElementProviderSimple? HostProviderFromHandle(IntPtr hwnd) => null;

        /// <inheritdoc/>
        public void RaiseAutomationEvent(AutomationEvent eventId, IRawElementProviderSimple provider, AutomationEventArgs e) => Events.Add($"event {eventId.Id}");

        /// <inheritdoc/>
        public void RaiseAutomationPropertyChangedEvent(IRawElementProviderSimple element, AutomationPropertyChangedEventArgs e) => Events.Add($"property {e.Property.Id}");

        /// <inheritdoc/>
        public void RaiseStructureChangedEvent(IRawElementProviderSimple provider, StructureChangedEventArgs e) => Events.Add("structure");
    }
}
