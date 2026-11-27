// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;
using RPF.Presentation;

namespace RPF.Platform.Linux;

/// <summary>
/// Shows the jump list of the application as the quicklist of its launcher entry, and adds recent files to the recently used list of the desktop.
/// A desktop entry cannot change its actions at run time, so the tasks are served as a <c>com.canonical.dbusmenu</c> menu instead.
/// </summary>
internal sealed class LinuxJumpListBackend : IJumpListBackend
{
    /// <summary>Sends the menu to the launcher.</summary>
    private readonly LauncherEntryPublisher _publisher;

    /// <summary>Runs an item that the user chose.</summary>
    private readonly Action<JumpItem> _activate;

    /// <summary>The recently used list.</summary>
    private readonly RecentlyUsedXbel _recent;

    /// <summary>The revision of the last menu.</summary>
    private uint _revision;

    /// <summary>Initializes a new instance of the <see cref="LinuxJumpListBackend"/> class.</summary>
    /// <param name="publisher">Sends the menu to the launcher.</param>
    /// <param name="activate">Runs an item that the user chose.</param>
    /// <param name="recent">The recently used list.</param>
    internal LinuxJumpListBackend(LauncherEntryPublisher publisher, Action<JumpItem> activate, RecentlyUsedXbel recent)
    {
        _publisher = publisher;
        _activate = activate;
        _recent = recent;
    }

    /// <inheritdoc/>
    public IJumpListSession? Begin() => _publisher.IsAvailable ? new LinuxJumpListSession(this) : null;

    /// <inheritdoc/>
    public void AddToRecent(string path)
    {
        try
        {
            _recent.Add(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or UriFormatException)
        {
            // A recently used list that cannot be written is not worth failing the application over.
        }
    }

    /// <inheritdoc/>
    public void AddToRecent(JumpTask task)
    {
        // The recently used list of the desktop holds files only; a task has no place in it.
    }

    /// <summary>Publishes a finished jump list as the menu of the launcher.</summary>
    /// <param name="categories">The categories in the order they are shown.</param>
    internal void Publish(IReadOnlyList<(string? Name, IReadOnlyList<JumpItem> Items)> categories)
    {
        _revision++;
        _publisher.SetMenu(DbusMenuModel.FromCategories(_revision, categories, _activate));
    }
}
