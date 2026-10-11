// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Verifies the answer to the window request, the host provider and the events that the bridge raises into a replaced UI Automation core.</summary>
public sealed class UiaBridgeTests
{
    /// <summary>The window handle that the tests use.</summary>
    private const nint Window = 0x4321;

    /// <summary>The number of answers after the window was disconnected twice.</summary>
    private const int DisconnectAnswers = 2;

    /// <summary>The first message parameter of the window request.</summary>
    private const nuint FirstParameter = 7;

    /// <summary>The object identifier of the client area, which is not a request for the root provider.</summary>
    private const nint ClientObjectId = -4;

    /// <summary>The number of values in the runtime identifier of the test.</summary>
    private const int RuntimeIdLength = 2;

    /// <summary>The percentage that the content loaded.</summary>
    private const double Percent = 50;

    /// <summary>The index of <c>get_ProviderOptions</c> in <c>IRawElementProviderSimple</c>.</summary>
    private const int OptionsMethod = 0;

    /// <summary>The index of <c>GetPropertyValue</c> in <c>IRawElementProviderSimple</c>.</summary>
    private const int PropertyMethod = 2;

    /// <summary>The index of <c>get_HostRawElementProvider</c> in <c>IRawElementProviderSimple</c>.</summary>
    private const int HostMethod = 3;

    /// <summary>The value of a property of the host provider.</summary>
    private const int HostValue = 42;

    /// <summary>Verifies that the request for the root provider hands the provider of the window to the core with the parameters of the message, and keeps it usable.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ReturnRawElementProviderGivesTheCoreTheProvider()
    {
        var (bridge, services) = Create();
        FakeUiaElement provider = new() { ProviderOptions = ProviderOptions.ServerSideProvider | ProviderOptions.OverrideProvider };
        var result = bridge.ReturnRawElementProvider(Window, (nint)FirstParameter, (nint)UiaConstants.RootObjectId, provider);
        var (window, word, longValue, pointer) = services.Answers[0];
        await Assert.That(result).IsEqualTo(Window + 1);
        await Assert.That((window, word, longValue)).IsEqualTo((Window, FirstParameter, (nint)UiaConstants.RootObjectId));
        await Assert.That(UiaCalls.Get(pointer, OptionsMethod, out int options)).IsEqualTo(OleConstants.Ok);
        await Assert.That(options).IsEqualTo((int)(ProviderOptions.ServerSideProvider | ProviderOptions.OverrideProvider));
        await Assert.That(ComClient.Release(pointer)).IsEqualTo(0U);
    }

    /// <summary>Verifies that the element of a window gets the provider that the core keeps for the window as its host, and that an element inside a window has none.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TheElementOfAWindowHasTheHostProviderOfTheCore()
    {
        var (bridge, services) = Create();
        FakeUiaElement host = new();
        FakeUiaElement root = new();
        FakeUiaElement inner = new();
        services.Host = bridge.Wrap(host).Acquire(UiaElementVtables.SimpleIid);
        _ = bridge.ReturnRawElementProvider(Window, 0, (nint)UiaConstants.RootObjectId, root);
        var rootElement = bridge.Wrap(root).Acquire(UiaElementVtables.SimpleIid);
        var innerElement = bridge.Wrap(inner).Acquire(UiaElementVtables.SimpleIid);
        await Assert.That(UiaCalls.Get(rootElement, HostMethod, out nint rootHost)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(innerElement, HostMethod, out nint innerHost)).IsEqualTo(OleConstants.Ok);
        await Assert.That(rootHost).IsEqualTo(services.Host);
        await Assert.That(innerHost).IsEqualTo((nint)0);
    }

    /// <summary>Verifies which window requests are answered: only the one for the root provider, and only when a top-level window of the process has a provider.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task OnlyTheRootRequestOfAKnownWindowIsAnswered()
    {
        var (bridge, services) = Create();
        FakeUiaElement root = new();
        bridge.ResolveRoot = static _ => null;
        await Assert.That(bridge.TryAnswer(Window, FirstParameter, (nint)UiaConstants.RootObjectId, out _)).IsFalse();
        bridge.ResolveRoot = _ => root;
        await Assert.That(bridge.TryAnswer(Window, FirstParameter, ClientObjectId, out _)).IsFalse();
        await Assert.That(bridge.TryAnswer(Window, FirstParameter, (nint)UiaConstants.RootObjectId, out var result)).IsTrue();
        await Assert.That(result).IsEqualTo(Window + 1);
        await Assert.That(services.Answers.Count).IsEqualTo(1);
        services.Host = bridge.Wrap(new FakeUiaElement()).Acquire(UiaElementVtables.SimpleIid);
        bridge.ResolveRoot = _ => bridge.HostProviderFromHandle(Window);
        await Assert.That(bridge.TryAnswer(Window, FirstParameter, (nint)UiaConstants.RootObjectId, out _)).IsFalse();
    }

    /// <summary>Verifies that the host provider of a window is a managed view of the native provider of the core.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task HostProviderFromHandleWrapsTheNativeProvider()
    {
        var (bridge, services) = Create();
        FakeUiaElement host = new() { ProviderOptions = ProviderOptions.NonClientAreaProvider };
        host.Properties[AutomationElementIdentifiers.NativeWindowHandleProperty.Id] = HostValue;
        await Assert.That(bridge.HostProviderFromHandle(Window)).IsNull();
        services.Host = bridge.Wrap(host).Acquire(UiaElementVtables.SimpleIid);
        using var native = (UiaNativeProvider)bridge.HostProviderFromHandle(Window)!;
        await Assert.That(native.ProviderOptions).IsEqualTo(ProviderOptions.NonClientAreaProvider);
        await Assert.That(native.GetPropertyValue(AutomationElementIdentifiers.NativeWindowHandleProperty.Id)).IsEqualTo(HostValue);
        await Assert.That(native.GetPropertyValue(AutomationElementIdentifiers.NameProperty.Id)).IsNull();
        await Assert.That(native.GetPatternProvider(InvokePatternIdentifiers.Pattern.Id)).IsNull();
        await Assert.That(native.HostRawElementProvider).IsNull();
        await Assert.That(services.LiveStrings).IsEqualTo(0);
        await Assert.That(UiaCalls.Get(services.Host, OptionsMethod, out int _)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.GetWith(services.Host, PropertyMethod, 0, out UiaVariant _)).IsEqualTo(OleConstants.Ok);
    }

    /// <summary>Verifies that a destroyed window gets its provider removed from the core and disconnected.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DisconnectRemovesTheProviderOfADestroyedWindow()
    {
        var (bridge, services) = Create();
        FakeUiaElement root = new();
        _ = bridge.ReturnRawElementProvider(Window, 0, (nint)UiaConstants.RootObjectId, root);
        bridge.Disconnect(Window);
        bridge.Disconnect(Window);
        await Assert.That(services.Answers.Count).IsEqualTo(DisconnectAnswers);
        await Assert.That(services.Answers[1]).IsEqualTo((Window, (nuint)0, (nint)0, (nint)0));
        await Assert.That(services.Calls).IsEquivalentTo(["disconnect"]);
    }

    /// <summary>Verifies that plain events, the loaded event and notifications reach the core with the native object of the provider, and that nothing stays allocated.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EventsReachTheCore()
    {
        var (bridge, services) = Create();
        FakeUiaElement provider = new();
        var pointer = bridge.Wrap(provider).Acquire(UiaElementVtables.SimpleIid);
        bridge.RaiseAutomationEvent(InvokePatternIdentifiers.InvokedEvent, provider, new(InvokePatternIdentifiers.InvokedEvent));
        bridge.RaiseAutomationEvent(AutomationElementIdentifiers.AsyncContentLoadedEvent, provider, new AsyncContentLoadedEventArgs(AsyncContentLoadedState.Progress, Percent));
        NotificationEventArgs notice = new(AutomationNotificationKind.ActionCompleted, AutomationNotificationProcessing.All, "done", "id");
        bridge.RaiseAutomationEvent(AutomationElementIdentifiers.NotificationEvent, provider, notice);
        await Assert.That(services.Calls).IsEquivalentTo(
        [
            $"event {InvokePatternIdentifiers.InvokedEvent.Id}",
            $"loaded {(int)AsyncContentLoadedState.Progress} {Percent}",
            $"notification {(int)AutomationNotificationKind.ActionCompleted} {(int)AutomationNotificationProcessing.All} done id",
        ]);
        await Assert.That(services.Providers).IsEquivalentTo([pointer, pointer, pointer]);
        await Assert.That(services.LiveStrings).IsEqualTo(0);
        await Assert.That(bridge.Wrap(provider).References).IsEqualTo(1);
    }

    /// <summary>Verifies that a changed property reaches the core with the converted old and new values, and that the variants are freed.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PropertyChangesReachTheCore()
    {
        var (bridge, services) = Create();
        FakeUiaElement provider = new();
        var pointer = bridge.Wrap(provider).Acquire(UiaElementVtables.SimpleIid);
        bridge.RaiseAutomationPropertyChangedEvent(provider, new(AutomationElementIdentifiers.NameProperty, "before", "after"));
        bridge.RaiseAutomationPropertyChangedEvent(provider, new(AutomationElementIdentifiers.IsEnabledProperty, true, false));
        bridge.RaiseAutomationPropertyChangedEvent(provider, new(AutomationElementIdentifiers.ControlTypeProperty, ControlType.Button, ControlType.CheckBox));
        bridge.RaiseAutomationPropertyChangedEvent(provider, new(AutomationElementIdentifiers.OrientationProperty, OrientationType.None, OrientationType.Horizontal));
        await Assert.That(services.Properties).IsEquivalentTo(
        [
            (AutomationElementIdentifiers.NameProperty.Id, (object?)"before", (object?)"after"),
            (AutomationElementIdentifiers.IsEnabledProperty.Id, (object?)true, (object?)false),
            (AutomationElementIdentifiers.ControlTypeProperty.Id, (object?)ControlType.Button.Id, (object?)ControlType.CheckBox.Id),
            (AutomationElementIdentifiers.OrientationProperty.Id, (object?)(int)OrientationType.None, (object?)(int)OrientationType.Horizontal),
        ]);
        await Assert.That(services.Providers.TrueForAll(candidate => candidate == pointer)).IsTrue();
        await Assert.That(services.LiveStrings).IsEqualTo(0);
        await Assert.That(services.LiveArrays).IsEqualTo(0);
    }

    /// <summary>Verifies that a structure change reaches the core with its kind and the runtime identifier.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task StructureChangesReachTheCore()
    {
        var (bridge, services) = Create();
        FakeUiaElement provider = new();
        int[] runtimeId = [AutomationInteropProvider.AppendRuntimeId, RuntimeIdLength];
        bridge.RaiseStructureChangedEvent(provider, new(StructureChangeType.ChildrenInvalidated, runtimeId));
        await Assert.That(services.Calls).IsEquivalentTo([$"structure {(int)StructureChangeType.ChildrenInvalidated}"]);
        await Assert.That(services.RuntimeIds[0]).IsEquivalentTo(runtimeId);
    }

    /// <summary>Verifies that the bridge reports listening clients as the core does.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ClientsAreListeningFollowsTheCore()
    {
        var (bridge, services) = Create();
        services.Listening = false;
        await Assert.That(bridge.ClientsAreListening).IsFalse();
        services.Listening = true;
        await Assert.That(bridge.ClientsAreListening).IsTrue();
    }

    /// <summary>Verifies that installing the bridge makes it the core of <see cref="AutomationInteropProvider"/>, so that the public calls reach it.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [NotInParallel]
    public async Task InstalledBridgeAnswersTheInteropProvider()
    {
        FakeUiaServices services = new();
        var bridge = WindowsAutomation.Install(services, new InlineUiaThread());
        try
        {
            FakeUiaElement provider = new();
            var result = AutomationInteropProvider.ReturnRawElementProvider(Window, (nint)FirstParameter, (nint)UiaConstants.RootObjectId, provider);
            AutomationInteropProvider.RaiseAutomationEvent(InvokePatternIdentifiers.InvokedEvent, provider, new(InvokePatternIdentifiers.InvokedEvent));
            await Assert.That(result).IsEqualTo(Window + 1);
            await Assert.That(WindowsAutomation.Bridge).IsSameReferenceAs(bridge);
            await Assert.That(AutomationInteropProvider.ClientsAreListening).IsTrue();
            await Assert.That(services.Calls).IsEquivalentTo([$"event {InvokePatternIdentifiers.InvokedEvent.Id}"]);
            await Assert.That(services.Answers.Count).IsEqualTo(1);
        }
        finally
        {
            WindowsAutomation.Uninstall();
        }
    }

    /// <summary>Verifies that the active text position event reaches the core with the native range, and that the range is released afterwards.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ActiveTextPositionChangesReachTheCore()
    {
        var (bridge, services) = Create();
        FakeUiaElement provider = new();
        var pointer = bridge.Wrap(provider).Acquire(UiaElementVtables.SimpleIid);
        List<string> log = [];
        FakeUiaText range = new("range", log);
        bridge.RaiseAutomationEvent(AutomationElementIdentifiers.ActiveTextPositionChangedEvent, provider, new ActiveTextPositionChangedEventArgs(range));
        await Assert.That(services.Calls).IsEquivalentTo(["active text position"]);
        await Assert.That(services.Providers).IsEquivalentTo([pointer]);
        var native = services.ActiveRanges[0];
        await Assert.That(native).IsNotEqualTo((nint)0);
        await Assert.That(UiaTextCalls.GetFromPointer(native, 1, native, out int same)).IsEqualTo(OleConstants.Ok);
        await Assert.That(same).IsEqualTo(1);
        await Assert.That(log).IsEquivalentTo(["range compare range"]);
    }

    /// <summary>Verifies that every window answers on the thread that the thread source names, and that its elements keep that thread.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EveryWindowKeepsTheThreadThatAnsweredItsRequest()
    {
        FakeUiaServices services = new();
        InlineUiaThread first = new();
        InlineUiaThread second = new();
        var current = first;
        var bridge = new UiaBridge(services, first) { ThreadSource = () => current };
        FakeUiaElement child = new();
        FakeUiaElement firstRoot = new();
        FakeUiaElement secondRoot = new();
        firstRoot.Neighbours[NavigateDirection.FirstChild] = child;
        secondRoot.Neighbours[NavigateDirection.FirstChild] = new FakeUiaElement();
        _ = bridge.ReturnRawElementProvider(Window, 0, (nint)UiaConstants.RootObjectId, firstRoot);
        current = second;
        _ = bridge.ReturnRawElementProvider(Window + 1, 0, (nint)UiaConstants.RootObjectId, secondRoot);
        var firstElement = services.Answers[0].Provider;
        var secondElement = services.Answers[1].Provider;
        var (firstBefore, secondBefore) = (first.Calls, second.Calls);
        await Assert.That(UiaCalls.Get(firstElement, OptionsMethod, out int _)).IsEqualTo(OleConstants.Ok);
        await Assert.That((first.Calls, second.Calls)).IsEqualTo((firstBefore + 1, secondBefore));
        await Assert.That(UiaCalls.Get(secondElement, OptionsMethod, out int _)).IsEqualTo(OleConstants.Ok);
        await Assert.That((first.Calls, second.Calls)).IsEqualTo((firstBefore + 1, secondBefore + 1));
        var firstFragment = UiaCalls.Query(firstElement, UiaElementVtables.FragmentIid);
        await Assert.That(UiaCalls.GetWith(firstFragment, 0, (int)NavigateDirection.FirstChild, out nint childFragment)).IsEqualTo(OleConstants.Ok);
        var childElement = UiaCalls.Query(childFragment, UiaElementVtables.SimpleIid);
        (firstBefore, secondBefore) = (first.Calls, second.Calls);
        await Assert.That(UiaCalls.Get(childElement, OptionsMethod, out int _)).IsEqualTo(OleConstants.Ok);
        await Assert.That((first.Calls - firstBefore, second.Calls - secondBefore)).IsEqualTo((1, 0));
    }

    /// <summary>Verifies that an event raised on another window thread wraps the provider for that thread.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EventsWrapProvidersForTheThreadThatRaisesThem()
    {
        FakeUiaServices services = new();
        InlineUiaThread first = new();
        InlineUiaThread second = new();
        var current = second;
        var bridge = new UiaBridge(services, first) { ThreadSource = () => current };
        FakeUiaElement provider = new();
        var held = bridge.ViewOf(second).Wrap(provider).Acquire(UiaElementVtables.SimpleIid);
        bridge.RaiseAutomationEvent(InvokePatternIdentifiers.InvokedEvent, provider, new(InvokePatternIdentifiers.InvokedEvent));
        var element = services.Providers[0];
        await Assert.That(element).IsEqualTo(held);
        var (firstBefore, secondBefore) = (first.Calls, second.Calls);
        await Assert.That(UiaCalls.Get(element, OptionsMethod, out int _)).IsEqualTo(OleConstants.Ok);
        await Assert.That((first.Calls - firstBefore, second.Calls - secondBefore)).IsEqualTo((0, 1));
        await Assert.That(services.Calls).IsEquivalentTo([$"event {InvokePatternIdentifiers.InvokedEvent.Id}"]);
    }

    /// <summary>Creates a bridge over fake services.</summary>
    /// <returns>The bridge and the services.</returns>
    private static (UiaBridge Bridge, FakeUiaServices Services) Create()
    {
        FakeUiaServices services = new();
        return (new UiaBridge(services, new InlineUiaThread()), services);
    }
}
