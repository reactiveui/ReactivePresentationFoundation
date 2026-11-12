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

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonContextMenuAutomationPeer(this);
}
