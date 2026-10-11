// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using RPF.UiaCore;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Verifies that <see cref="AutomationInteropProvider"/> hands the native requests and the events to the installed accessibility core, as WPF hands them to UI Automation.</summary>
[NotInParallel]
public sealed class AutomationInteropCoreTests
{
    /// <summary>The window handle of the tests.</summary>
    private static readonly IntPtr Window = new(0x1234);

    /// <summary>The first message parameter of the tests.</summary>
    private static readonly IntPtr FirstParameter = new(7);

    /// <summary>The second message parameter of the tests.</summary>
    private static readonly IntPtr SecondParameter = new(-25);

    /// <summary>The value that the core answers a window request with.</summary>
    private static readonly IntPtr Answer = new(0x5678);

    /// <summary>Verifies that without a core a request for a window gets no answer and no client listens.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WithoutACoreTheCallsDoNothing()
    {
        AutomationInteropCore.Install(null);
        FakeProvider provider = new();
        await Assert.That(AutomationInteropProvider.ReturnRawElementProvider(Window, FirstParameter, SecondParameter, provider)).IsEqualTo(IntPtr.Zero);
        await Assert.That(AutomationInteropProvider.HostProviderFromHandle(Window)).IsNull();
        await Assert.That(AutomationInteropProvider.ClientsAreListening).IsFalse();
        AutomationInteropProvider.RaiseAutomationEvent(InvokePatternIdentifiers.InvokedEvent, provider, new(InvokePatternIdentifiers.InvokedEvent));
    }

    /// <summary>Verifies that a window request is answered by the core with the provider and the parameters of the caller.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReturnRawElementProviderCallsTheCore()
    {
        FakeCore core = new();
        AutomationInteropCore.Install(core);
        try
        {
            FakeProvider provider = new();
            var result = AutomationInteropProvider.ReturnRawElementProvider(Window, FirstParameter, SecondParameter, provider);
            await Assert.That(result).IsEqualTo(Answer);
            await Assert.That(core.Requests).IsEquivalentTo([(Window, FirstParameter, SecondParameter, (IRawElementProviderSimple)provider)]);
        }
        finally
        {
            AutomationInteropCore.Install(null);
        }
    }

    /// <summary>Verifies that the host provider of a window that no top-level window of the process owns comes from the core, and that a missing handle or provider is refused.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HostProviderFromHandleAsksTheCoreForUnknownWindows()
    {
        FakeProvider host = new();
        FakeCore core = new() { Host = host };
        AutomationInteropCore.Install(core);
        try
        {
            await Assert.That(AutomationInteropProvider.HostProviderFromHandle(Window)).IsSameReferenceAs(host);
            await Assert.That(static () => AutomationInteropProvider.HostProviderFromHandle(IntPtr.Zero)).Throws<ArgumentException>();
            await Assert.That(() => AutomationInteropProvider.ReturnRawElementProvider(IntPtr.Zero, FirstParameter, SecondParameter, host)).Throws<ArgumentException>();
            await Assert.That(static () => AutomationInteropProvider.ReturnRawElementProvider(Window, FirstParameter, SecondParameter, null!)).Throws<ArgumentNullException>();
        }
        finally
        {
            AutomationInteropCore.Install(null);
        }
    }

    /// <summary>Verifies that clients are listening while the core says so.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ClientsAreListeningFollowsTheCore()
    {
        FakeCore core = new();
        AutomationInteropCore.Install(core);
        try
        {
            await Assert.That(AutomationInteropProvider.ClientsAreListening).IsFalse();
            core.Listening = true;
            await Assert.That(AutomationInteropProvider.ClientsAreListening).IsTrue();
        }
        finally
        {
            AutomationInteropCore.Install(null);
        }
    }

    /// <summary>Verifies that the three kinds of events reach the core with the provider and the event data.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EventsReachTheCore()
    {
        FakeCore core = new() { Listening = true };
        AutomationInteropCore.Install(core);
        try
        {
            FakeProvider provider = new();
            AutomationInteropProvider.RaiseAutomationEvent(InvokePatternIdentifiers.InvokedEvent, provider, new(InvokePatternIdentifiers.InvokedEvent));
            AutomationInteropProvider.RaiseAutomationPropertyChangedEvent(provider, new(AutomationElementIdentifiers.NameProperty, "old", "new"));
            AutomationInteropProvider.RaiseStructureChangedEvent(provider, new(StructureChangeType.ChildAdded, [AutomationInteropProvider.AppendRuntimeId, 1]));
            await Assert.That(core.Events).IsEquivalentTo(
            [
                $"event {InvokePatternIdentifiers.InvokedEvent.Id}",
                $"property {AutomationElementIdentifiers.NameProperty.Id} old new",
                $"structure {StructureChangeType.ChildAdded}",
            ]);
        }
        finally
        {
            AutomationInteropCore.Install(null);
        }
    }

    /// <summary>A provider that has no members of interest.</summary>
    private sealed class FakeProvider : IRawElementProviderSimple
    {
        /// <inheritdoc/>
        public ProviderOptions ProviderOptions => ProviderOptions.ServerSideProvider;

        /// <inheritdoc/>
        public IRawElementProviderSimple HostRawElementProvider => null!;

        /// <inheritdoc/>
        public object GetPatternProvider(int patternId) => null!;

        /// <inheritdoc/>
        public object GetPropertyValue(int propertyId) => GetPatternProvider(propertyId);
    }

    /// <summary>An accessibility core that records what it is asked.</summary>
    private sealed class FakeCore : IAutomationInteropCore
    {
        /// <inheritdoc/>
        public bool ClientsAreListening => Listening;

        /// <summary>Gets the window requests.</summary>
        internal List<(IntPtr Window, IntPtr First, IntPtr Second, IRawElementProviderSimple Provider)> Requests { get; } = [];

        /// <summary>Gets the events, as readable text.</summary>
        internal List<string> Events { get; } = [];

        /// <summary>Gets or sets the host provider that the core answers with.</summary>
        internal IRawElementProviderSimple? Host { get; set; }

        /// <summary>Gets or sets a value indicating whether a client listens.</summary>
        internal bool Listening { get; set; }

        /// <inheritdoc/>
        public IntPtr ReturnRawElementProvider(IntPtr hwnd, IntPtr wordParameter, IntPtr longParameter, IRawElementProviderSimple el)
        {
            Requests.Add((hwnd, wordParameter, longParameter, el));
            return Answer;
        }

        /// <inheritdoc/>
        public IRawElementProviderSimple? HostProviderFromHandle(IntPtr hwnd) => Host;

        /// <inheritdoc/>
        public void RaiseAutomationEvent(AutomationEvent eventId, IRawElementProviderSimple provider, AutomationEventArgs e) => Events.Add($"event {eventId.Id}");

        /// <inheritdoc/>
        public void RaiseAutomationPropertyChangedEvent(IRawElementProviderSimple element, AutomationPropertyChangedEventArgs e) =>
            Events.Add($"property {e.Property.Id} {e.OldValue} {e.NewValue}");

        /// <inheritdoc/>
        public void RaiseStructureChangedEvent(IRawElementProviderSimple provider, StructureChangedEventArgs e) => Events.Add($"structure {e.StructureChangeType}");
    }
}
