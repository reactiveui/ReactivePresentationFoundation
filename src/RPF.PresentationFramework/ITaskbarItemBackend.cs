// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Connects the taskbar item of a window to the taskbar, dock or launcher of the operating system. This interface is an RPF addition to WPF.</summary>
public interface ITaskbarItemBackend
{
    /// <summary>Opens the taskbar item of a window that is shown.</summary>
    /// <param name="window">The window whose taskbar item is opened.</param>
    /// <returns>The session that applies the state of the taskbar item, or null when this platform has no taskbar integration for the window.</returns>
    ITaskbarItemSession? Open(Window window);
}
