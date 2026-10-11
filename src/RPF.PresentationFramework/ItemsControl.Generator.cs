// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Exposes the item container generator of an items control.</summary>
public partial class ItemsControl
{
    /// <summary>Stores the lazily created public generator.</summary>
    private ItemContainerGenerator? _generator;

    /// <summary>Gets the object that maps items to the containers generated for them.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Advanced)]
    public ItemContainerGenerator ItemContainerGenerator => _generator ??= new(this);

    /// <summary>Gets the container coordinator, or null before the first refresh.</summary>
    internal virtual ItemContainerCoordinator? Containers => _containers;

    /// <summary>Gets the generator if the owner or an observer has already requested it.</summary>
    internal ItemContainerGenerator? ExistingItemContainerGenerator => _generator;

    /// <summary>
    /// Gets a value indicating whether the control currently shows containers it generates itself, outside the host of the items
    /// control, as a combo box does in its open drop-down. The generator then reports those containers.
    /// </summary>
    internal virtual bool PresentsContainersItself => false;

    /// <summary>Realizes the containers used by public generator lookups.</summary>
    internal virtual void RefreshItemContainersForGenerator()
    {
        // The items of a control with a template are presented in the host of its template, so the template comes before the
        // containers are realized when the generator is asked for a container before layout. The template of an item container is
        // applied when the container is measured, as its owner prepares it before.
        if (Template is not null && _itemsDirty && !PresentsContainersItself && ItemsControlFromItemContainer(this) is null)
        {
            _ = ApplyTemplate();
        }

        RefreshItemContainers();
    }

    /// <summary>
    /// Releases the containers generated into the host of the items control, for a control that is about to present its items
    /// itself. They are generated again when they are next asked for.
    /// </summary>
    internal void ReleaseGeneratedContainers()
    {
        if (_containers is not { } containers)
        {
            return;
        }

        _groupPresentation?.Flatten(containers);
        containers.RemoveMissing([]);
        containers.Update([], false);
        _containers = null;
        InvalidateItems();
    }
}
