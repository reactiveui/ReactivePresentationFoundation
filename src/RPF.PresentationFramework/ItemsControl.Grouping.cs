// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Composes grouped presentation without changing the flat leaf item collection.</summary>
public partial class ItemsControl
{
    /// <summary>Identifies the group style selection callback.</summary>
    public static readonly DependencyProperty GroupStyleSelectorProperty = DependencyProperty.Register(nameof(GroupStyleSelector), typeof(GroupStyleSelector), typeof(ItemsControl));

    /// <summary>Identifies whether the active item view supplies groups.</summary>
    public static readonly DependencyProperty IsGroupingProperty;

    /// <summary>Authorizes the computed grouping state.</summary>
    private static readonly DependencyPropertyKey IsGroupingPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsGrouping), typeof(bool), typeof(ItemsControl), new(false));

    /// <summary>Stores the composed group presentation.</summary>
    private GroupPresentationCoordinator? _groupPresentation;

    /// <summary>Stores the item presentation invalidation revision.</summary>
    private ulong _itemPresentationRevision;

    /// <summary>Initializes static members of the <see cref="ItemsControl"/> class.</summary>
    static ItemsControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ItemsControl), new FrameworkPropertyMetadata(typeof(ItemsControl)));
        HasItemsProperty = HasItemsPropertyKey.DependencyProperty;
        AlternationIndexProperty = AlternationIndexPropertyKey.DependencyProperty;
        IsGroupingProperty = IsGroupingPropertyKey.DependencyProperty;
        VirtualizingPanel.ScrollUnitProperty.OverrideMetadata(typeof(ItemsControl), new FrameworkPropertyMetadata(OnScrollUnitChanged, CoerceScrollUnit));
    }

    /// <summary>Gets the group styles, indexed by nesting level and repeating the final style at deeper levels.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public ObservableCollection<GroupStyle> GroupStyle { get; } = [];

    /// <summary>Gets or sets the callback that selects a style for each group and nesting level.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public GroupStyleSelector? GroupStyleSelector { get => (GroupStyleSelector?)GetValue(GroupStyleSelectorProperty); set => SetValue(GroupStyleSelectorProperty, value); }

    /// <summary>Gets whether the active item view supplies a group hierarchy.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsGrouping => (bool)GetValue(IsGroupingProperty)!;

    /// <summary>Gets the current invalidation revision for selector reentry detection.</summary>
    internal ulong ItemPresentationRevision => _itemPresentationRevision;

    /// <summary>Finds a realized leaf by its flat item occurrence index.</summary>
    /// <param name="index">The flat occurrence index.</param>
    /// <returns>The retained leaf container, or null before realization.</returns>
    internal UIElement? ItemContainerFromIndex(int index) => _containers?.ContainerFromIndex(index);

    /// <summary>Invalidates grouped presentation after an external publisher changes.</summary>
    internal void InvalidateGroupPresentation()
    {
        UpdateGroupingState();
        InvalidateItems();
    }

    /// <summary>Publishes the active view's grouping state before selection notifications.</summary>
    private void UpdateGroupingState()
    {
        SetValue(IsGroupingPropertyKey, Items.CollectionView?.Groups is not null);
        OnGroupingStateChanged();
    }

    /// <summary>Responds to changes in the owned group style collection.</summary>
    /// <param name="sender">The owned style collection.</param>
    /// <param name="args">The collection change.</param>
    private void GroupStylesChanged(object? sender, NotifyCollectionChangedEventArgs args) => InvalidateGroupPresentation();
}
