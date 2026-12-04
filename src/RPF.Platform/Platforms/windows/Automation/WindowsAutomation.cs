// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Threading;
using RPF.UiaCore;

namespace RPF.Platform.Windows;

/// <summary>Installs the UI Automation bridge for the windows of this process.</summary>
internal static class WindowsAutomation
{
    /// <summary>The installed bridge.</summary>
    private static UiaBridge? _bridge;

    /// <summary>Gets the installed bridge, or null when UI Automation is not installed.</summary>
    internal static UiaBridge? Bridge => Volatile.Read(ref _bridge);

    /// <summary>Installs the bridge over the UI Automation core of Windows, for the providers of the calling thread.</summary>
    internal static void Install() => Install(Win32UiaServices.Instance, new DispatcherUiaThread(Dispatcher.CurrentDispatcher));

    /// <summary>Installs a bridge and makes it the core of <see cref="System.Windows.Automation.Provider.AutomationInteropProvider"/>.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="thread">The thread that owns the providers.</param>
    /// <returns>The bridge.</returns>
    internal static UiaBridge Install(IUiaServices services, IUiaThread thread)
    {
        UiaBridge bridge = new(services, thread);
        Volatile.Write(ref _bridge, bridge);
        AutomationInteropCore.Install(bridge);
        return bridge;
    }

    /// <summary>Removes the bridge.</summary>
    internal static void Uninstall()
    {
        Volatile.Write(ref _bridge, null);
        AutomationInteropCore.Install(null);
    }
}
