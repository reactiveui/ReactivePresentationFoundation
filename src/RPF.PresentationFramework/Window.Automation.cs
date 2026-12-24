// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace System.Windows;

/// <summary>Publishes the automation peer of a shown window to in-process automation clients.</summary>
public partial class Window
{
    /// <summary>Stores the provider that was registered as a root, so closing removes exactly that one.</summary>
    private AutomationPeerProvider? _registeredRoot;

    /// <summary>Gets a value indicating whether the window is shown by <see cref="ShowDialog"/>.</summary>
    internal bool IsModalDialog => _showingAsDialog;

    /// <summary>Gets a value indicating whether an automation client has requested the current window root.</summary>
    internal bool HasConnectedAutomationRoot => _registeredRoot is { } root && AutomationRootRegistry.IsConnected(root);

    /// <summary>Reads the native handle of the window when a client asks for it.</summary>
    /// <returns>The handle, or zero when the host has none.</returns>
    internal IntPtr ReadNativeHandle() => _host is RPF.Presentation.IWin32WindowHost { IsOpen: true } host ? host.WindowHandle : IntPtr.Zero;

    /// <summary>Registers the provider of the window peer as a top-level root of the process.</summary>
    private void RegisterAutomationRoot()
    {
        if (_registeredRoot is not null || GetAutomationPeer() is not { } peer)
        {
            return;
        }

        var provider = peer.GetProvider();
        _registeredRoot = provider;
        WeakReference<Window> weak = new(this);
        AutomationRootRegistry.Register(provider, () => weak.TryGetTarget(out var window) ? window.ReadNativeHandle() : IntPtr.Zero);
        if (!AutomationInteropProvider.ClientsAreListening)
        {
            return;
        }

        AutomationInteropProvider.RaiseAutomationEvent(WindowPatternIdentifiers.WindowOpenedEvent, provider, new(WindowPatternIdentifiers.WindowOpenedEvent));
    }

    /// <summary>Removes the registered root of the window.</summary>
    private void UnregisterAutomationRoot()
    {
        if (_registeredRoot is not { } provider)
        {
            return;
        }

        _registeredRoot = null;
        try
        {
            if (AutomationInteropProvider.ClientsAreListening)
            {
                AutomationInteropProvider.RaiseAutomationEvent(WindowPatternIdentifiers.WindowClosedEvent, provider, new WindowClosedEventArgs(provider.GetRuntimeId()));
            }
        }
        finally
        {
            _ = AutomationRootRegistry.Unregister(provider);
        }
    }
}
