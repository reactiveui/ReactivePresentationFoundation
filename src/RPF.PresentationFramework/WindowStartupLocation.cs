// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies the position that a <c>System.Windows.Window</c> will be shown in when it is first opened. Used by the <c>System.Windows.Window.WindowStartupLocation</c>
/// property.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public enum WindowStartupLocation
{
    /// <summary>The startup location of a <c>System.Windows.Window</c> is set from code, or defers to the default Windows location.</summary>
    Manual = 0,

    /// <summary>The startup location of a <c>System.Windows.Window</c> is the center of the screen that contains the mouse cursor.</summary>
    CenterScreen = 1,

    /// <summary>The startup location of a <c>System.Windows.Window</c> is the center of the <c>System.Windows.Window</c> that owns it, as specified by the
    /// <c>System.Windows.Window.Owner</c> property.</summary>
    CenterOwner = 2,
}
