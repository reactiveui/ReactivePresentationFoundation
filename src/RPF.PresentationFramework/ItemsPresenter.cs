// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Presents the generated item host belonging to a templated <see cref="ItemsControl"/>.</summary>
public class ItemsPresenter : FrameworkElement
{
    /// <summary>Stores the item owner currently lending its generated host.</summary>
    private ItemsControl? _owner;

    /// <summary>Stores a group container lending its nested item host.</summary>
    private GroupItem? _groupOwner;

    /// <summary>Gets the actual control whose item or group template owns this presenter.</summary>
    internal ItemsControl? ItemsOwner => _owner ?? _groupOwner?.Owner;

    /// <summary>Connects this presenter to its actual template owner.</summary>
    /// <param name="owner">The templated items control.</param>
    internal void SetTemplateOwner(ItemsControl owner)
    {
        if (ReferenceEquals(_owner, owner))
        {
            return;
        }

        ClearTemplateOwner(_owner);
        ClearTemplateOwner(_groupOwner);
        _owner = owner;
        owner.TransferItemPresentation(this);
    }

    /// <summary>Connects this presenter to its actual group template owner.</summary>
    /// <param name="owner">The templated group container.</param>
    internal void SetTemplateOwner(GroupItem owner)
    {
        if (ReferenceEquals(_groupOwner, owner))
        {
            return;
        }

        ClearTemplateOwner(_owner);
        ClearTemplateOwner(_groupOwner);
        _groupOwner = owner;
        owner.TransferItemPresentation(this);
    }

    /// <summary>Releases an item host retained by a retiring control template.</summary>
    /// <param name="owner">The retiring template owner.</param>
    internal void ClearTemplateOwner(Control? owner)
    {
        if (_groupOwner is not null && ReferenceEquals(_groupOwner, owner))
        {
            var previousGroup = _groupOwner;
            _groupOwner = null;
            previousGroup.ReleaseItemPresentation(this);
            return;
        }

        if (_owner is null || !ReferenceEquals(_owner, owner))
        {
            return;
        }

        var previous = _owner;
        _owner = null;
        previous.ReleaseItemPresentation(this);
    }

    /// <summary>Attaches an unparented generated item host.</summary>
    /// <param name="host">The owner's generated item host.</param>
    internal void AttachItemHost(FrameworkElement host) => AddChildVisual(host);

    /// <summary>Detaches the generated item host during template retirement.</summary>
    /// <param name="host">The owner's generated item host.</param>
    internal void DetachItemHost(FrameworkElement host) => RemoveChildVisual(host);

    /// <summary>Called when the items panel template of the presenter changes.</summary>
    /// <param name="oldTemplate">The previous template.</param>
    /// <param name="newTemplate">The new template.</param>
    protected virtual void OnTemplateChanged(ItemsPanelTemplate oldTemplate, ItemsPanelTemplate newTemplate)
    {
        // The host is supplied by the owner, so there is no presenter-specific work.
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        _owner?.RefreshItemContainers();
        var host = _owner?.ItemsHostPanel ?? _groupOwner?.ItemsHost;
        host?.Measure(availableSize);
        return host?.DesiredSize ?? default;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        (_owner?.ItemsHostPanel ?? _groupOwner?.ItemsHost)?.Arrange(new(0, 0, finalSize.Width, finalSize.Height));

        return finalSize;
    }
}
