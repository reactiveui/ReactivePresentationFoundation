// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon context menu.</summary>
public class RibbonContextMenu : ContextMenu
{
    /// <summary>Identifies the has gallery dependency property.</summary>
    public static readonly DependencyProperty HasGalleryProperty;

    /// <summary>Stores the key that writes the has gallery dependency property.</summary>
    private static readonly DependencyPropertyKey HasGalleryPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasGallery), typeof(bool), typeof(RibbonContextMenu), new(default(bool)));

    /// <summary>Initializes static members of the <see cref="RibbonContextMenu"/> class.</summary>
    static RibbonContextMenu()
    {
        HasGalleryProperty = HasGalleryPropertyKey.DependencyProperty;
    }

    /// <summary>Gets a value indicating whether has gallery applies.</summary>
    public bool HasGallery
    {
        get => (bool)GetValue(HasGalleryProperty);
    }

    /// <summary>
    /// Chooses the context menu a ribbon control gets when it has none of its own. The menus offer the commands of the quick access
    /// toolbar and of the ribbon; they are built from ribbon menu items, which are not ported yet, so no control gets one for now.
    /// </summary>
    /// <param name="owner">The control.</param>
    /// <returns>The context menu; null while the menu items are not ported.</returns>
    internal static RibbonContextMenu ChooseContextMenu(DependencyObject owner) => null;

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonContextMenuAutomationPeer(this);
}
