// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Navigation;

/// <summary>Specifies whether a <c>System.Windows.Controls.Frame</c> displays its navigation chrome. <c>System.Windows.Navigation.NavigationUIVisibility</c> is used by the
/// <c>System.Windows.Controls.Frame.NavigationUIVisibility</c> property.</summary>
public enum NavigationUIVisibility
{
    /// <summary>The navigation chrome is visible when a <c>System.Windows.Controls.Frame</c> uses its own journal (see <c>System.Windows.Controls.Frame.JournalOwnership</c>).</summary>
    Automatic = 0,

    /// <summary>The navigation chrome is visible.</summary>
    Visible = 1,

    /// <summary>The navigation chrome is not visible.</summary>
    Hidden = 2,
}
