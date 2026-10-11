// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Interop;
using RPF.UiaCore;
using static RPF.Presentation.Tests.HwndHostFixtures;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the hosted window of an <see cref="HwndHost"/> answers a request of an automation client with a provider that puts it under the peer of the host.</summary>
[NotInParallel]
public sealed class HwndHostAutomationInteropTests
{
    /// <summary>The message WM_GETOBJECT.</summary>
    private const int GetObject = 0x003D;

    /// <summary>The first parameter of the request.</summary>
    private const int WordParameter = 5;

    /// <summary>The result that the fake core returns.</summary>
    private const int CoreResult = 77;

    /// <summary>The size of the window of the test.</summary>
    private const double WindowSize = 300;

    /// <summary>The size of the host.</summary>
    private const double HostSize = 40;

    /// <summary>The identifier of the class name property.</summary>
    private const int ClassNameProperty = 30_012;

    /// <summary>The class name of the peer of a host.</summary>
    private const string HostClassName = "HwndHost";

    /// <summary>Verifies that WM_GETOBJECT is answered with the provider of the hosted window: it overrides the window provider, hosts the window and has the peer of the host as parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheHostedWindowAnswersWithTheProviderUnderThePeerOfTheHost()
    {
        var result = await OnUiThread(static _ =>
        {
            RecordingCore core = new();
            var previous = AutomationInteropCore.Current;
            AutomationInteropCore.Install(core);
            try
            {
                var host = new FakeHwndHost { Width = HostSize, Height = HostSize };
                var window = Open(host);
                var answer = host.CallWndProc(GetObject, WordParameter, AutomationInteropProvider.RootObjectId, out var handled);
                var element = core.Element as IRawElementProviderFragmentRoot;
                var parent = element?.Navigate(NavigateDirection.Parent);
                var again = (parent as IRawElementProviderFragment)?.Navigate(NavigateDirection.FirstChild);
                var found = (
                    answer,
                    handled,
                    core.Window,
                    core.ReceivedWordParameter,
                    core.ReceivedLongParameter,
                    Options: element?.ProviderOptions,
                    HostIsCore: element is not null && ReferenceEquals(element.HostRawElementProvider, core.Host),
                    core.HostHandle,
                    ParentClass: parent?.GetPropertyValue(ClassNameProperty),
                    SameChild: ReferenceEquals(again, element));
                window.Close();
                return found;
            }
            finally
            {
                AutomationInteropCore.Install(previous);
            }
        });

        await Assert.That(result.handled).IsTrue();
        await Assert.That(result.answer).IsEqualTo((IntPtr)CoreResult);
        await Assert.That(result.Window).IsEqualTo((IntPtr)FakeHwndHost.ChildHandle);
        await Assert.That(result.ReceivedWordParameter).IsEqualTo((IntPtr)WordParameter);
        await Assert.That(result.ReceivedLongParameter).IsEqualTo((IntPtr)AutomationInteropProvider.RootObjectId);
        await Assert.That(result.Options).IsEqualTo(ProviderOptions.ServerSideProvider | ProviderOptions.OverrideProvider);
        await Assert.That(result.HostIsCore).IsTrue();
        await Assert.That(result.HostHandle).IsEqualTo((IntPtr)FakeHwndHost.ChildHandle);
        await Assert.That(result.ParentClass).IsEqualTo(HostClassName);
        await Assert.That(result.SameChild).IsTrue();
    }

    /// <summary>Verifies that a host without a window handles the request and gives the system nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AHostWithoutAWindowAnswersWithNothing()
    {
        var result = await OnUiThread(static () =>
        {
            RecordingCore core = new();
            var previous = AutomationInteropCore.Current;
            AutomationInteropCore.Install(core);
            try
            {
                using var host = new FakeHwndHost();
                var answer = host.CallWndProc(GetObject, WordParameter, AutomationInteropProvider.RootObjectId, out var handled);
                return (answer, handled, core.Element);
            }
            finally
            {
                AutomationInteropCore.Install(previous);
            }
        });

        await Assert.That(result.handled).IsTrue();
        await Assert.That(result.answer).IsEqualTo(IntPtr.Zero);
        await Assert.That(result.Element).IsNull();
    }

    /// <summary>Shows a window with the host in a canvas and runs its layout, which builds the hosted window.</summary>
    /// <param name="host">The host.</param>
    /// <returns>The open window.</returns>
    private static Window Open(FakeHwndHost host)
    {
        Canvas canvas = new() { Width = WindowSize, Height = WindowSize };
        _ = canvas.Children.Add(host);
        Window window = new() { Width = WindowSize, Height = WindowSize, Content = canvas };
        window.Show();
        window.UpdateLayout();
        return window;
    }

    /// <summary>A core that records the answer to the request for a provider.</summary>
    private sealed class RecordingCore : IAutomationInteropCore
    {
        /// <inheritdoc/>
        public bool ClientsAreListening => false;

        /// <summary>Gets the provider that stands for the host window of every handle.</summary>
        internal WindowProvider Host { get; } = new();

        /// <summary>Gets the window of the last request.</summary>
        internal IntPtr Window { get; private set; }

        /// <summary>Gets the first parameter of the last request.</summary>
        internal IntPtr ReceivedWordParameter { get; private set; }

        /// <summary>Gets the second parameter of the last request.</summary>
        internal IntPtr ReceivedLongParameter { get; private set; }

        /// <summary>Gets the provider of the last request.</summary>
        internal IRawElementProviderSimple? Element { get; private set; }

        /// <summary>Gets the handle that the last host provider was asked for.</summary>
        internal IntPtr HostHandle { get; private set; }

        /// <inheritdoc/>
        public IntPtr ReturnRawElementProvider(IntPtr hwnd, IntPtr wordParameter, IntPtr longParameter, IRawElementProviderSimple el)
        {
            Window = hwnd;
            ReceivedWordParameter = wordParameter;
            ReceivedLongParameter = longParameter;
            Element = el;
            return CoreResult;
        }

        /// <inheritdoc/>
        public IRawElementProviderSimple? HostProviderFromHandle(IntPtr hwnd)
        {
            HostHandle = hwnd;
            return Host;
        }

        /// <inheritdoc/>
        public void RaiseAutomationEvent(AutomationEvent eventId, IRawElementProviderSimple provider, AutomationEventArgs e)
        {
        }

        /// <inheritdoc/>
        public void RaiseAutomationPropertyChangedEvent(IRawElementProviderSimple element, AutomationPropertyChangedEventArgs e)
        {
        }

        /// <inheritdoc/>
        public void RaiseStructureChangedEvent(IRawElementProviderSimple provider, StructureChangedEventArgs e)
        {
        }
    }

    /// <summary>A provider that stands for a window.</summary>
    private sealed class WindowProvider : IRawElementProviderSimple
    {
        /// <inheritdoc/>
        public ProviderOptions ProviderOptions => ProviderOptions.ServerSideProvider;

        /// <inheritdoc/>
        public IRawElementProviderSimple HostRawElementProvider => null!;

        /// <inheritdoc/>
        public object GetPatternProvider(int patternId) => null!;

        /// <inheritdoc/>
        public object GetPropertyValue(int propertyId) => default!;
    }
}
