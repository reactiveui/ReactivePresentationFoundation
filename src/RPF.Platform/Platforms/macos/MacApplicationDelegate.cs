// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>The delegate of the application, which hands the menu of the jump list to the dock when the user opens the menu of the application icon.</summary>
[Register("RpfApplicationDelegate")]
internal sealed class MacApplicationDelegate : NSApplicationDelegate
{
    /// <summary>Gets or sets the rows that the dock shows above its own commands, or null when the application has no jump list.</summary>
    internal NSMenu? DockMenu { get; set; }

    /// <summary>Handles <c>applicationDockMenu:</c>.</summary>
    /// <param name="sender">The application.</param>
    /// <returns>The menu of the jump list, or nil for the standard dock menu, which is what AppKit expects when the application has no list.</returns>
    public override NSMenu ApplicationDockMenu(NSApplication sender) => DockMenu ?? null!;
}
