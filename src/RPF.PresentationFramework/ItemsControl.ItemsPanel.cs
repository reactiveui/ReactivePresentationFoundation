// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>Hosts the item containers in the panel that <see cref="ItemsPanel"/> describes.</content>
public partial class ItemsControl
{
    /// <summary>Stores the panel created from <see cref="ItemsPanel"/>; null while the default host is used.</summary>
    private Panel? _customItemsHost;

    /// <summary>Stores the template the custom host was created from.</summary>
    private ItemsPanelTemplate? _customItemsPanel;

    /// <summary>Stores the panel of the control template that is designated as the host of the items (<see cref="Panel.IsItemsHost"/>); null while the template has none.</summary>
    private Panel? _templateItemsHost;

    /// <summary>
    /// Gets the panel that hosts the item containers: the host a combo box shows, else the panel of the control template that has
    /// <see cref="Panel.IsItemsHost"/>, else the one <see cref="ItemsPanel"/> describes, else the default stack panel.
    /// </summary>
    internal Panel ItemsHostPanel => ItemsHostOverride ?? _templateItemsHost ?? _customItemsHost ?? _itemsHost;

    /// <summary>Gets or sets a panel that stands in for the host of the items while a control shows its items in a host it keeps itself, as a combo box does in the popup of its template.</summary>
    internal Panel? ItemsHostOverride { get; set; }

    /// <summary>
    /// Gets a value indicating whether <see cref="ItemsPanel"/> replaces the host of this control. The tab control presents its
    /// items in the tab strip of its own, as the template of WPF does, and the combo box hosts its items in its drop-down itself.
    /// </summary>
    private bool HonorsItemsPanel => this is not (TabControl or ComboBox);

    /// <summary>Creates the panel an items panel template describes. The template is sealed by its first use, as every template is.</summary>
    /// <param name="template">The template.</param>
    /// <returns>The panel.</returns>
    /// <exception cref="InvalidOperationException">The root of the template is not a panel.</exception>
    internal static Panel CreateItemsHost(ItemsPanelTemplate template)
    {
        template.Seal();
        return template.LoadContent() as Panel ?? throw new InvalidOperationException("VisualTree of ItemsPanelTemplate must contain a Panel.");
    }

    /// <summary>
    /// Puts a new host panel where the previous one was, for a control that keeps the host somewhere else than below itself or an
    /// items presenter, such as a menu item, whose host is the child of its submenu.
    /// </summary>
    /// <param name="previous">The host that is replaced.</param>
    /// <param name="current">The host that takes its place.</param>
    /// <returns>True when the control placed the host; false to let the items control place it.</returns>
    internal virtual bool TryPlaceItemsHost(Panel previous, Panel current) => false;

    /// <summary>Tells a control that its host panel was replaced, so that it can give the new one what it gave the previous one.</summary>
    /// <param name="previous">The host that was replaced.</param>
    /// <param name="current">The host that took its place.</param>
    internal virtual void OnItemsHostReplaced(Panel previous, Panel current)
    {
    }

    /// <summary>
    /// Makes a panel of the control template that is designated as the host of the items (<see cref="Panel.IsItemsHost"/>) the host of the item
    /// containers, as WPF does for such a panel, or returns to the default host when the template is retired. The containers are generated
    /// into the new host at the next refresh.
    /// </summary>
    /// <param name="host">The panel of the template; null when the template that had it is retired.</param>
    internal void SetTemplateItemsHost(Panel? host)
    {
        if (ReferenceEquals(_templateItemsHost, host))
        {
            return;
        }

        var previous = ItemsHostPanel;
        if (_containers is { } containers)
        {
            _groupPresentation?.Flatten(containers);
            containers.RemoveMissing([]);
            containers.Update([], false);
            _containers = null;
        }

        previous.RegisterGeneratedItemsHost(null);
        _templateItemsHost = host;
        OnItemsHostReplaced(previous, ItemsHostPanel);
        InvalidateItems();
    }

    /// <summary>Makes the host the panel the current <see cref="ItemsPanel"/> describes, and moves the containers into it at the next refresh.</summary>
    private void UpdateItemsHost()
    {
        var template = HonorsItemsPanel ? ItemsPanel : null;
        if (ReferenceEquals(template, ItemsPanelProperty.DefaultMetadata.DefaultValue))
        {
            template = null;
        }

        if (ReferenceEquals(template, _customItemsPanel))
        {
            return;
        }

        var host = template is null ? null : CreateItemsHost(template);
        ReplaceItemsHost(host);
        _customItemsPanel = template;
    }

    /// <summary>Releases the containers of the current host and puts another host in its place in the visual tree.</summary>
    /// <param name="host">The new custom host; null to return to the default host.</param>
    private void ReplaceItemsHost(Panel? host)
    {
        var previous = ItemsHostPanel;
        var parent = previous.ParentVisual;
        if (_containers is { } containers)
        {
            _groupPresentation?.Flatten(containers);
            containers.RemoveMissing([]);
            containers.Update([], false);
            _containers = null;
        }

        previous.RegisterGeneratedItemsHost(null);
        _customItemsHost = host;
        var current = ItemsHostPanel;
        if (parent is ItemsPresenter presenter)
        {
            presenter.DetachItemHost(previous);
            presenter.AttachItemHost(current);
        }
        else if (!TryPlaceItemsHost(previous, current) && ReferenceEquals(parent, this))
        {
            RemoveChildVisual(previous);
            AddChildVisual(current);
        }

        OnItemsHostReplaced(previous, current);
        InvalidateItems();
    }
}
