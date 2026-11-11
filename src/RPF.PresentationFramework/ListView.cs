// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Specialized;
using System.Windows.Automation.Peers;

namespace System.Windows.Controls;

/// <summary>Displays a collection of data items in a list that can be presented through a <see cref="ViewBase"/>.</summary>
[StyleTypedProperty(Property = "ItemContainerStyle", StyleTargetType = typeof(ListViewItem))]
public class ListView : ListBox
{
    /// <summary>Identifies the <see cref="View"/> dependency property.</summary>
    public static readonly DependencyProperty ViewProperty = DependencyProperty.Register(
        nameof(View),
        typeof(ViewBase),
        typeof(ListView),
        new(null, OnViewChanged));

    /// <summary>Stores the header row presenter of a <see cref="GridView"/>, shown above the rows when no template is applied.</summary>
    private GridViewHeaderRowPresenter? _header;

    /// <summary>Initializes static members of the <see cref="ListView"/> class.</summary>
    static ListView() => SelectionModeProperty.OverrideMetadata(typeof(ListView), new FrameworkPropertyMetadata(SelectionMode.Extended));

    /// <summary>Gets or sets the object that defines how the items are presented.</summary>
    public ViewBase? View { get => (ViewBase?)GetValue(ViewProperty); set => SetValue(ViewProperty, value); }

    /// <inheritdoc/>
    internal override Size MeasureControlContent(Size availableSize)
    {
        if (_header is null || Template is not null)
        {
            return base.MeasureControlContent(availableSize);
        }

        _header.Measure(availableSize);
        var headerSize = _header.DesiredSize;
        var items = MeasureItemPresentation(new(availableSize.Width, Math.Max(0, availableSize.Height - headerSize.Height)));
        return new(Math.Max(headerSize.Width, items.Width), headerSize.Height + items.Height);
    }

    /// <inheritdoc/>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        if (_header is null || Template is not null)
        {
            return base.ArrangeControlContent(finalSize);
        }

        var headerHeight = Math.Min(finalSize.Height, _header.DesiredSize.Height);
        _header.Arrange(new(0, 0, finalSize.Width, headerHeight));
        ItemPresentation.Arrange(new(0, headerHeight, finalSize.Width, Math.Max(0, finalSize.Height - headerHeight)));
        return finalSize;
    }

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is not ListViewItem container)
        {
            return;
        }

        var view = View;
        if (view is null)
        {
            container.ClearDefaultStyleKey();
            return;
        }

        container.SetDefaultStyleKey(view.ItemContainerDefaultStyleKey);
        view.PrepareItem(container);
    }

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is ListViewItem;

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new ListViewItem();

    /// <inheritdoc/>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        (UIElementAutomationPeer.FromElement(this) as ListViewAutomationPeer)?.ViewAutomationPeer?.ItemsChanged(e);
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new ListViewAutomationPeer(this)
    {
        ViewAutomationPeer = View?.GetAutomationPeer(this),
    };

    /// <summary>Installs a replacement view and updates the peer.</summary>
    /// <param name="d">The list view.</param>
    /// <param name="e">The change description.</param>
    private static void OnViewChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var listView = (ListView)d;
        var oldView = (ViewBase?)e.OldValue;
        var newView = (ViewBase?)e.NewValue;
        if (newView is not null)
        {
            if (newView.IsUsed)
            {
                throw new InvalidOperationException("A ViewBase cannot be shared between ListView controls.");
            }

            newView.IsUsed = true;
        }

        listView.ApplyNewView(oldView, newView);
        if (UIElementAutomationPeer.FromElement(listView) is ListViewAutomationPeer peer)
        {
            peer.ViewAutomationPeer?.ViewDetached();
            peer.ViewAutomationPeer = newView?.GetAutomationPeer(listView);
            peer.InvalidatePeer();
        }

        oldView?.IsUsed = false;
    }

    /// <summary>Applies the style key of a view and regenerates loaded containers.</summary>
    /// <param name="oldView">The previous view, or null.</param>
    /// <param name="newView">The new view, or null.</param>
    private void ApplyNewView(ViewBase? oldView, ViewBase? newView)
    {
        if (oldView is not null)
        {
            for (var i = 0; i < Items.Count; i++)
            {
                if (ItemContainerGenerator.ContainerFromIndex(i) is ListViewItem container)
                {
                    oldView.ClearItem(container);
                }
            }
        }

        if (_header is not null)
        {
            RemoveChildVisual(_header);
            (oldView as GridView)?.ReleaseHeaderRowPresenter();
            _header = null;
            InvalidateMeasure();
        }

        if (newView is GridView gridView)
        {
            _header = gridView.EnsureHeaderRowPresenter();
            AddChildVisual(_header);
        }

        if (newView is null)
        {
            ClearValue(DefaultStyleKeyProperty);
        }
        else
        {
            DefaultStyleKey = newView.DefaultStyleKey;
        }

        if (!IsLoaded)
        {
            return;
        }

        ItemContainerGenerator.Refresh();
    }
}
