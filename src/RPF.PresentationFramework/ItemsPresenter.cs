// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Presents the generated item host belonging to a templated <see cref="ItemsControl"/>.</summary>
public class ItemsPresenter : FrameworkElement
{
    /// <summary>Stores the item owner currently lending its generated host.</summary>
    private ItemsControl? _owner;

    /// <summary>Connects this presenter to its actual template owner.</summary>
    /// <param name="owner">The templated items control.</param>
    internal void SetTemplateOwner(ItemsControl owner)
    {
        if (ReferenceEquals(_owner, owner))
        {
            return;
        }

        ClearTemplateOwner(_owner);
        _owner = owner;
        owner.TransferItemPresentation(this);
    }

    /// <summary>Releases an item host retained by a retiring control template.</summary>
    /// <param name="owner">The retiring template owner.</param>
    internal void ClearTemplateOwner(Control? owner)
    {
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

    /// <inheritdoc/>
    protected override Size MeasureCore(Size availableSize)
    {
        _owner?.RefreshItemContainers();
        var host = _owner?.ItemPresentation;
        host?.Measure(availableSize);
        return host?.DesiredSize ?? default;
    }

    /// <inheritdoc/>
    protected override void ArrangeCore(Size finalSize)
    {
        _owner?.ItemPresentation.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
    }
}
