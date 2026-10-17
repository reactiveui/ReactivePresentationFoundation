// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies the type of border that a <c>System.Windows.Window</c> has. Used by the <c>System.Windows.Window.WindowStyle</c> property.</summary>
public enum WindowStyle
{
    /// <summary>Only the client area is visible - the title bar and border are not shown. A <c>System.Windows.Navigation.NavigationWindow</c> with a
    /// <c>System.Windows.Window.WindowStyle</c> of <c>System.Windows.WindowStyle.None</c> will still display the navigation user interface (UI).</summary>
    None = 0,

    /// <summary>A window with a single border. This is the default value.</summary>
    SingleBorderWindow = 1,

    /// <summary>A window with a 3-D border.</summary>
    ThreeDBorderWindow = 2,

    /// <summary>A fixed tool window.</summary>
    ToolWindow = 3,
}
