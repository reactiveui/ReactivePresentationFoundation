// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies whether a window is minimized, maximized, or restored. Used by the <c>System.Windows.Window.WindowState</c> property.</summary>
public enum WindowState
{
    /// <summary>The window is restored.</summary>
    Normal = 0,

    /// <summary>The window is minimized.</summary>
    Minimized = 1,

    /// <summary>The window is maximized.</summary>
    Maximized = 2,
}
