// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;
using AppKit;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>Turns the rows that <see cref="MacDockMenuPlan"/> planned into a Cocoa menu, and answers whether the system can open a path.</summary>
internal static class MacDockMenuBuilder
{
    /// <summary>Builds the menu.</summary>
    /// <param name="rows">The rows of the menu.</param>
    /// <param name="activate">Runs the jump item of a row that the user chose.</param>
    /// <returns>The menu. Headings are disabled rows, so the menu does not enable items by itself.</returns>
    internal static NSMenu Build(IReadOnlyList<MacDockMenuEntry> rows, Action<JumpItem> activate)
    {
        var menu = new NSMenu { AutoEnablesItems = false };
        foreach (var row in rows)
        {
            menu.AddItem(ItemOf(row, activate));
        }

        return menu;
    }

    /// <summary>Tells whether an application can open a path.</summary>
    /// <param name="path">The path of a file or folder.</param>
    /// <returns>True for a folder, which Finder opens, and for a file that at least one application declares it can open.</returns>
    internal static bool HasHandler(string path)
    {
        if (Directory.Exists(path))
        {
            return true;
        }

        var applications = NSWorkspace.SharedWorkspace.GetUrlsForApplications(NSUrl.FromFilename(path));
        return applications is { Length: > 0 };
    }

    /// <summary>Creates the menu item of a row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="activate">Runs the jump item of the row.</param>
    /// <returns>The item.</returns>
    private static NSMenuItem ItemOf(MacDockMenuEntry row, Action<JumpItem> activate)
    {
        if (row.Kind == MacDockMenuKind.Separator)
        {
            return NSMenuItem.SeparatorItem;
        }

        if (row.Kind == MacDockMenuKind.Heading)
        {
            return new(row.Title) { Enabled = false };
        }

        var item = row.Item!;
        return new(row.Title, (_, _) => activate(item));
    }
}
