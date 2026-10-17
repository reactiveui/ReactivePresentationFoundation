// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies whether a window can be resized and, if so, how it can be resized. Used by the <c>System.Windows.Window.ResizeMode</c> property.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public enum ResizeMode
{
    /// <summary>A window cannot be resized. The Minimize and Maximize buttons are not displayed in the title bar.</summary>
    NoResize = 0,

    /// <summary>A window can only be minimized and restored. The Minimize and Maximize buttons are both shown, but only the Minimize button is enabled.</summary>
    CanMinimize = 1,

    /// <summary>A window can be resized. The Minimize and Maximize buttons are both shown and enabled.</summary>
    CanResize = 2,

    /// <summary>A window can be resized. The Minimize and Maximize buttons are both shown and enabled. A resize grip appears in the bottom-right corner of the window.</summary>
    CanResizeWithGrip = 3,
}
