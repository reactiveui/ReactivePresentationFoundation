// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.UiaCore;

/// <summary>Connects <see cref="AutomationInteropProvider"/> to the accessibility core of an operating system, such as Windows UI Automation.</summary>
/// <remarks>This additive RPF capability has no WPF counterpart.</remarks>
public interface IAutomationInteropCore
{
    /// <summary>Gets a value indicating whether an accessibility client is listening for events.</summary>
    bool ClientsAreListening { get; }

    /// <summary>Answers a request for the provider of a window.</summary>
    /// <param name="hwnd">The window handle.</param>
    /// <param name="wordParameter">The first message parameter.</param>
    /// <param name="longParameter">The second message parameter.</param>
    /// <param name="el">The provider of the window.</param>
    /// <returns>The value to return from the window procedure.</returns>
    IntPtr ReturnRawElementProvider(IntPtr hwnd, IntPtr wordParameter, IntPtr longParameter, IRawElementProviderSimple el);

    /// <summary>Gets the provider that the operating system keeps for a window.</summary>
    /// <param name="hwnd">The window handle.</param>
    /// <returns>The host provider, or <see langword="null"/> when the system has none.</returns>
    IRawElementProviderSimple? HostProviderFromHandle(IntPtr hwnd);

    /// <summary>Raises an automation event.</summary>
    /// <param name="eventId">The event.</param>
    /// <param name="provider">The provider that raises the event.</param>
    /// <param name="e">The event data.</param>
    void RaiseAutomationEvent(AutomationEvent eventId, IRawElementProviderSimple provider, AutomationEventArgs e);

    /// <summary>Raises a property changed event.</summary>
    /// <param name="element">The provider whose property changed.</param>
    /// <param name="e">The event data.</param>
    void RaiseAutomationPropertyChangedEvent(IRawElementProviderSimple element, AutomationPropertyChangedEventArgs e);

    /// <summary>Raises a structure changed event.</summary>
    /// <param name="provider">The provider whose subtree changed.</param>
    /// <param name="e">The event data.</param>
    void RaiseStructureChangedEvent(IRawElementProviderSimple provider, StructureChangedEventArgs e);
}
