// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>
/// Keeps the panel that hosts the items of the menu item inside its submenu: the built-in popup, or the popup named PART_Popup of a
/// control template, whose items presenter then hosts the panel as in WPF.
/// </content>
[TemplatePart(Name = PopupTemplatePartName, Type = typeof(Primitives.Popup))]
public partial class MenuItem
{
    /// <summary>The name of the popup of a control template that shows the submenu.</summary>
    private const string PopupTemplatePartName = "PART_Popup";

    /// <summary>The popup of the control template that shows the submenu, when the template has one.</summary>
    private Primitives.Popup? _templateSubmenu;

    /// <summary>Gets the popup that shows the submenu: the one of the control template, or else the built-in one.</summary>
    private Primitives.Popup ActiveSubmenu => _templateSubmenu ?? _submenu;

    /// <summary>Takes the popup of the applied control template as the popup of the submenu.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UseTemplateSubmenu(GetTemplateChild(PopupTemplatePartName) as Primitives.Popup);
    }

    /// <inheritdoc/>
    internal override bool TryPlaceItemsHost(Panel previous, Panel current)
    {
        if (!ReferenceEquals(_submenu.Child, previous))
        {
            return false;
        }

        // The host of a menu item is the child of its submenu.
        _submenu.Child = current;
        return true;
    }

    /// <inheritdoc/>
    internal override void OnItemsHostReplaced(Panel previous, Panel current) => current.DataContext = DataContext;

    /// <inheritdoc/>
    internal override void OnItemPresentationTransferring()
    {
        // The items presenter of the template takes the host from the built-in submenu.
        if (!ReferenceEquals(_submenu.Child, ItemsHostPanel))
        {
            return;
        }

        _submenu.Child = null;
    }

    /// <inheritdoc/>
    internal override void OnItemPresentationReleased()
    {
        if (_submenu.Child is not null || ItemsHostPanel.ParentVisual is not null)
        {
            return;
        }

        _submenu.Child = ItemsHostPanel;
    }

    /// <summary>Makes a popup of the control template the popup of the submenu, or returns to the built-in one.</summary>
    /// <param name="popup">The popup of the template, or null.</param>
    private void UseTemplateSubmenu(Primitives.Popup? popup)
    {
        if (ReferenceEquals(_templateSubmenu, popup))
        {
            return;
        }

        if (IsSubmenuOpen)
        {
            SetCurrentValue(IsSubmenuOpenProperty, false);
        }

        if (_templateSubmenu is { } previous)
        {
            previous.Opened -= HandleSubmenuOpened;
            previous.Closed -= HandleSubmenuPopupClosed;
        }

        _templateSubmenu = popup;
        if (popup is null)
        {
            return;
        }

        popup.Opened += HandleSubmenuOpened;
        popup.Closed += HandleSubmenuPopupClosed;
        if (popup.ReadLocalValue(Primitives.Popup.StaysOpenProperty) != DependencyProperty.UnsetValue)
        {
            return;
        }

        // As for the built-in submenu, input outside the submenu closes it.
        popup.SetCurrentValue(Primitives.Popup.StaysOpenProperty, false);
    }

    /// <summary>Raises the submenu opened event when the popup of the submenu opened.</summary>
    /// <param name="sender">The popup.</param>
    /// <param name="e">The event data.</param>
    private void HandleSubmenuOpened(object? sender, EventArgs e) => OnSubmenuOpened(new(SubmenuOpenedEvent) { Source = this });
}
