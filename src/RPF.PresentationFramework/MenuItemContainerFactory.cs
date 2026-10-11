// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/MenuBase.cs.

namespace System.Windows.Controls;

/// <summary>Creates the containers of the items of a menu or a menu item, from an item container template when the control uses them.</summary>
internal static class MenuItemContainerFactory
{
    /// <summary>Gets whether an item is a container itself, and keeps the item of which a container is created next otherwise.</summary>
    /// <param name="item">The item.</param>
    /// <param name="pending">The item for which the next container is created.</param>
    /// <returns>Whether the item is a menu item or a separator.</returns>
    internal static bool IsOwnContainer(object item, ref object? pending)
    {
        var own = item is MenuItem or Separator;
        pending = own ? null : item;
        return own;
    }

    /// <summary>Creates the container of the pending item.</summary>
    /// <param name="owner">The menu or menu item.</param>
    /// <param name="pending">The item for which the container is created; it is consumed.</param>
    /// <param name="usesTemplate">Whether the owner uses item container templates.</param>
    /// <param name="selector">The selector of the item container template.</param>
    /// <returns>The container.</returns>
    internal static DependencyObject Create(ItemsControl owner, ref object? pending, bool usesTemplate, ItemContainerTemplateSelector? selector)
    {
        var item = pending;
        pending = null;
        if (!usesTemplate || selector?.SelectTemplate(item, owner) is not { } template)
        {
            return new MenuItem();
        }

        var container = template.LoadContent();
        if (container is MenuItem or Separator)
        {
            return container;
        }

        throw new InvalidOperationException($"'{owner.GetType().Name}' can only host a '{nameof(MenuItem)}' or a '{nameof(Separator)}'. '{container}' is an invalid container.");
    }
}
