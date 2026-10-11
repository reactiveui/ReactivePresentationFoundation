// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Controls;

/// <summary>Main-menu state of <see cref="Menu"/>.</summary>
public partial class Menu
{
    /// <summary>Identifies the property that makes the menu respond to the Alt and F10 keys.</summary>
    public static readonly DependencyProperty IsMainMenuProperty = DependencyProperty.Register(
        nameof(IsMainMenu),
        typeof(bool),
        typeof(Menu),
        new FrameworkPropertyMetadata(true, OnIsMainMenuChanged));

    /// <summary>Gets or sets whether the menu is the main menu of its window.</summary>
    public bool IsMainMenu
    {
        get => (bool)GetValue(IsMainMenuProperty);
        set => SetValue(IsMainMenuProperty, value);
    }
}
