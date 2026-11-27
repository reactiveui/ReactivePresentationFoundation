// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs (OnTaskbarItemInfoChanged).
using System.Windows.Shell;
using RPF.Presentation;

namespace System.Windows;

/// <summary>Carries the taskbar item of the window to the taskbar integration of the platform.</summary>
public partial class Window
{
    /// <summary>Carries the taskbar item to the platform, created when the window first gets a taskbar item.</summary>
    private TaskbarItemCoordinator? _taskbarItem;

    /// <summary>Gets whether the window has a native window that is shown, which is when the taskbar button exists.</summary>
    internal bool HasShownHost => _host is { IsOpen: true };

    /// <summary>Follows the taskbar item the window now has.</summary>
    /// <param name="e">The change.</param>
    private void OnTaskbarItemInfoChanged(DependencyPropertyChangedEventArgs e)
    {
        // A change inside the item reports the same item as the old and the new value; the item reports those itself.
        if (ReferenceEquals(e.OldValue, e.NewValue))
        {
            return;
        }

        _taskbarItem ??= new(this);
        _taskbarItem.Replace((TaskbarItemInfo?)e.OldValue, (TaskbarItemInfo?)e.NewValue);
    }

    /// <summary>Applies what depends on the native window being shown: its initial window state, then its taskbar item.</summary>
    /// <param name="host">The host that showed the native window.</param>
    private void ApplyShownState(IWindowHost host)
    {
        ApplyInitialWindowState(host);
        _taskbarItem?.Apply();
    }

    /// <summary>Ends the connection of the taskbar item to the platform.</summary>
    private void ReleaseTaskbarItem()
    {
        _taskbarItem?.Dispose();
        _taskbarItem = null;
    }
}
