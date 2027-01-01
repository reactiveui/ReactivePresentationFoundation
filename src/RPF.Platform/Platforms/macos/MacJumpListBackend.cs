// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;
using AppKit;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>Shows the jump list of the application as the menu of its dock icon, and records recent files with the system.</summary>
internal sealed class MacJumpListBackend : IJumpListBackend
{
    /// <summary>The delegate that serves the dock menu, created when the first list begins.</summary>
    private MacApplicationDelegate? _delegate;

    /// <inheritdoc/>
    public IJumpListSession? Begin() => TryAttach() ? new MacJumpListSession(this) : null;

    /// <inheritdoc/>
    public void AddToRecent(string path) => RecordRecent(path);

    /// <inheritdoc/>
    public void AddToRecent(JumpTask task)
    {
        // The recent documents of the system hold files only; a task has no place in them.
    }

    /// <summary>Registers a local file or directory with the application's recent documents.</summary>
    /// <param name="path">The accepted filesystem path.</param>
    internal static void RecordRecent(string path)
    {
        using var url = NSUrl.FromFilename(path);
        NSDocumentController.SharedDocumentController.NoteNewRecentDocumentURL(url);
    }

    /// <summary>Gives the dock the menu of a finished jump list.</summary>
    /// <param name="rows">The rows of the menu.</param>
    internal void Publish(IReadOnlyList<MacDockMenuEntry> rows)
    {
        if (_delegate is null)
        {
            return;
        }

        _delegate.DockMenu = rows.Count == 0 ? null : MacDockMenuBuilder.Build(rows, JumpItemLauncher.Start);
    }

    /// <summary>Makes sure the application has the delegate that serves the dock menu.</summary>
    /// <returns>False when the host application set a delegate of its own, because then no method can be added to it.</returns>
    private bool TryAttach()
    {
        _delegate = MacApplicationDelegate.Attach();
        return _delegate is not null;
    }
}
