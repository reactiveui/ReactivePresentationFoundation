// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Primitives;

/// <summary>Coordinates retained menu containers and exclusive submenu selection.</summary>
[SuppressMessage("Style", "SST1496", Justification = "The WPF public contract defines MenuBase as an abstract base without abstract members.")]
public abstract partial class MenuBase : ItemsControl
{
    /// <summary>Stores interaction independently from the visual ancestry of popup children.</summary>
    private readonly MenuNavigation _navigation;

    /// <summary>Stores the item for which the next container is created.</summary>
    private object? _currentItem;

    /// <summary>Initializes a new instance of the <see cref="MenuBase"/> class.</summary>
    [SuppressMessage("Safety", "SST2403", Justification = "The private coordinator only stores this reference; it cannot invoke callbacks during construction.")]
    protected MenuBase()
    {
        _navigation = new(this);
        Unloaded += (_, _) => _navigation.Dismiss();
    }

    /// <summary>Gets the retained menu interaction coordinator.</summary>
    internal MenuNavigation Navigation => _navigation;

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() =>
        MenuItemContainerFactory.Create(this, ref _currentItem, UsesItemContainerTemplate, ItemContainerTemplateSelector);

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => MenuItemContainerFactory.IsOwnContainer(item, ref _currentItem);

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item) => _navigation.Prepare(element, item);

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item) => _navigation.Clear(element, item);

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape)
        {
            // The first Escape closes the open submenu, and the next one leaves menu mode.
            if (CurrentSelection is { IsSubmenuOpen: true } selected)
            {
                selected.CloseBranch();
                OpenOnMouseEnter = false;
            }
            else
            {
                KeyboardLeaveMenuMode();
            }

            e.Handled = true;
            return;
        }

        if (key is not (Key.LeftAlt or Key.RightAlt or Key.F10))
        {
            return;
        }

        KeyboardLeaveMenuMode();
        e.Handled = true;
    }
}
