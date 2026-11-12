// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Provider;

/// <summary>Receives provider notifications on a platform that has an accessibility bridge.</summary>
internal interface IAutomationInteropSink
{
    /// <summary>Gets a value indicating whether any accessibility client is listening for events.</summary>
    bool ClientsAreListening { get; }

    /// <summary>Delivers an automation event raised by a provider.</summary>
    /// <param name="provider">The provider that raised the event.</param>
    /// <param name="e">The event data.</param>
    void Raise(IRawElementProviderSimple provider, AutomationEventArgs e);
}
