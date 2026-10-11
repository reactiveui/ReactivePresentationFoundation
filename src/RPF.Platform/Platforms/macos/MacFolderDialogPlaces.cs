// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;
using CoreGraphics;
using Foundation;
using Microsoft.Win32;

namespace RPF.Platform.MacOS;

/// <summary>Provides a custom places menu for a Cocoa folder panel.</summary>
internal sealed class MacFolderDialogPlaces : IDisposable
{
    /// <summary>The accessory width in points.</summary>
    private const int MenuWidth = 400;

    /// <summary>The accessory height in points.</summary>
    private const int MenuHeight = 28;

    /// <summary>The panel receiving navigation requests.</summary>
    private readonly NSOpenPanel _panel;

    /// <summary>The accessory control retained across panel presentations.</summary>
    private readonly NSPopUpButton _menu;

    /// <summary>The paths in menu order.</summary>
    private readonly string[] _paths;

    /// <summary>Captures navigation failures at the native event boundary.</summary>
    private readonly FolderDialogCallbackGuard _failure = new();

    /// <summary>Initializes a new instance of the <see cref="MacFolderDialogPlaces"/> class without changing the current directory.</summary>
    /// <param name="panel">The folder panel.</param>
    /// <param name="paths">The resolved custom directories.</param>
    internal MacFolderDialogPlaces(NSOpenPanel panel, string[] paths)
    {
        _panel = panel;
        _paths = paths;
        _menu = new(new CGRect(0, 0, MenuWidth, MenuHeight), true);
        _menu.AddItem(FolderDialogText.PlacesLabel(typeof(OpenFolderDialog).Assembly));
        _menu.AddItems(paths);
        _menu.Activated += Navigate;
    }

    /// <summary>Gets the control to compose into the folder accessory.</summary>
    internal NSView View => _menu;

    /// <inheritdoc />
    public void Dispose()
    {
        _menu.Activated -= Navigate;
        _menu.Dispose();
    }

    /// <summary>Rethrows a failure captured during menu activation.</summary>
    internal void ThrowIfFailed() => _failure.ThrowIfFailed();

    /// <summary>Navigates the panel to the chosen custom directory.</summary>
    /// <param name="sender">The control that raised the event.</param>
    /// <param name="e">The event arguments.</param>
    private void Navigate(object? sender, EventArgs e) => _failure.Run(() =>
    {
        var path = FolderDialogPlaces.Select(_paths, _menu.IndexOfSelectedItem);
        if (path is null)
        {
            return;
        }

        _panel.DirectoryUrl = NSUrl.FromFilename(path);
    });
}
