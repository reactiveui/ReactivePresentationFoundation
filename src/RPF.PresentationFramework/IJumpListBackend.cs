// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Presentation;

/// <summary>Connects the jump list of the application to the taskbar, dock or launcher of the operating system. This interface is an RPF addition to WPF.</summary>
public interface IJumpListBackend
{
    /// <summary>Starts building the jump list of the application.</summary>
    /// <returns>The session that receives the list, or null when this platform has no jump list.</returns>
    IJumpListSession? Begin();

    /// <summary>Adds a file to the recent category of the application.</summary>
    /// <param name="path">The full path of an existing file.</param>
    void AddToRecent(string path);

    /// <summary>Adds a task to the recent category of the application.</summary>
    /// <param name="task">The task.</param>
    void AddToRecent(JumpTask task);
}
