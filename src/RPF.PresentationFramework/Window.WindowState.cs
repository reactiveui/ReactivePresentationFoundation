// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides the window state, which records whether a window is minimized, maximized or restored.</summary>
public partial class Window
{
    /// <summary>Identifies the WindowState dependency property.</summary>
    public static readonly DependencyProperty WindowStateProperty = DependencyProperty.Register(
        nameof(WindowState),
        typeof(WindowState),
        typeof(Window),
        new FrameworkPropertyMetadata(WindowState.Normal, static (d, _) => ((Window)d).OnStateChanged(EventArgs.Empty)));

    /// <summary>Gets or sets whether the window is minimized, maximized or restored.</summary>
    public WindowState WindowState
    {
        get => (WindowState)GetValue(WindowStateProperty);
        set => SetValue(WindowStateProperty, value);
    }
}
