// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Displays a hierarchy of selectable, expandable item containers.</summary>
public partial class TreeView : ItemsControl
{
    /// <summary>Identifies the selected data item.</summary>
    public static readonly DependencyProperty SelectedItemProperty;

    /// <summary>Identifies the selected data value.</summary>
    public static readonly DependencyProperty SelectedValueProperty;

    /// <summary>Identifies the selected value member path.</summary>
    public static readonly DependencyProperty SelectedValuePathProperty = DependencyProperty.Register(nameof(SelectedValuePath), typeof(string), typeof(TreeView), new(string.Empty));

    /// <summary>Identifies the bubbling selection change event.</summary>
    public static readonly RoutedEvent SelectedItemChangedEvent =
        EventManager.RegisterRoutedEvent(nameof(SelectedItemChanged), RoutingStrategy.Bubble, typeof(RoutedPropertyChangedEventHandler<object>), typeof(TreeView));

    /// <summary>SelectedItemPropertyKey supports hierarchy state and container lifecycle.</summary>
    private static readonly DependencyPropertyKey SelectedItemPropertyKey = DependencyProperty.RegisterReadOnly(nameof(SelectedItem), typeof(object), typeof(TreeView), new((object?)null));

    /// <summary>SelectedValuePropertyKey supports hierarchy state and container lifecycle.</summary>
    private static readonly DependencyPropertyKey SelectedValuePropertyKey = DependencyProperty.RegisterReadOnly(nameof(SelectedValue), typeof(object), typeof(TreeView), new((object?)null));

    /// <summary>Follows keyboard focus that enters the main focus scope; the navigation service holds it weakly, so the tree view keeps it.</summary>
    private readonly EventHandler _focusEnterMainFocusScopeHandler;

    /// <summary>_selectedContainer supports hierarchy state and container lifecycle.</summary>
    private TreeViewItem? _selectedContainer;

    /// <summary>_selectionRevision supports hierarchy state and container lifecycle.</summary>
    private ulong _selectionRevision;

    /// <summary>Initializes the read-only selected property identities.</summary>
    static TreeView()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(TreeView), new FrameworkPropertyMetadata(typeof(TreeView)));
        SelectedItemProperty = SelectedItemPropertyKey.DependencyProperty;
        SelectedValueProperty = SelectedValuePropertyKey.DependencyProperty;

        // As in WPF, a tree view does not virtualize unless asked to, and it scrolls in pixels because its rows nest.
        VirtualizingPanel.IsVirtualizingProperty.OverrideMetadata(typeof(TreeView), new FrameworkPropertyMetadata(false));
        VirtualizingPanel.ScrollUnitProperty.OverrideMetadata(typeof(TreeView), new FrameworkPropertyMetadata(ScrollUnit.Pixel));
    }

    /// <summary>Initializes a new instance of the <see cref="TreeView"/> class.</summary>
    public TreeView()
    {
        Focusable = true;
        _focusEnterMainFocusScopeHandler = OnFocusEnterMainFocusScope;
        KeyboardNavigation.Current.FocusEnterMainFocusScope += _focusEnterMainFocusScopeHandler;
    }

    /// <summary>Occurs when the selected data item changes.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "Preserves the canonical WPF routed event delegate.")]
    public event RoutedPropertyChangedEventHandler<object> SelectedItemChanged
    {
        add => AddHandler(SelectedItemChangedEvent, value);
        remove => RemoveHandler(SelectedItemChangedEvent, value);
    }

    /// <summary>Gets the selected item, or null when there is no selection.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedItem => GetValue(SelectedItemProperty);

    /// <summary>Gets the selected value resolved against <see cref="SelectedValuePath"/>.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedValue => GetValue(SelectedValueProperty);

    /// <summary>Gets or sets the public member path used to obtain the selected value.</summary>
    public string SelectedValuePath { get => (string?)GetValue(SelectedValuePathProperty) ?? string.Empty; set => SetValue(SelectedValuePathProperty, value); }

    /// <summary>PrepareItem supports hierarchy state and container lifecycle.</summary>
    /// <param name="owner">The owner used for the operation.</param>
    /// <param name="element">The element used for the operation.</param>
    /// <param name="item">The item used for the operation.</param>
    internal static void PrepareItem(ItemsControl owner, DependencyObject element, object item)
    {
        if (element is not TreeViewItem container)
        {
            return;
        }

        container.ParentItemsControl = owner;
        container.DataItem = item;
        TreeViewItem.IsVirtualizingPropagationHelper(owner, container);
        owner.PrepareContainerPresentation(container, item);
        container.PrepareHeaderedItemsControl(item, owner);
        container.RefreshItemContainers();
        if (!container.IsSelected)
        {
            return;
        }

        container.TreeOwner?.ChangeSelection(container, true);
    }

    /// <summary>ClearItem supports hierarchy state and container lifecycle.</summary>
    /// <param name="element">The element used for the operation.</param>
    /// <param name="item">The item used for the operation.</param>
    internal static void ClearItem(DependencyObject element, object item)
    {
        if (element is not TreeViewItem container)
        {
            return;
        }

        var tree = container.TreeOwner;
        if (tree?._selectedContainer is { } selected && selected.IsDescendantOf(container))
        {
            var replacement = container.ParentItemsControl as TreeViewItem;
            if (replacement is null && !tree.Items.IsEmpty)
            {
                replacement = tree.ItemContainerGenerator.ContainerFromIndex(0) as TreeViewItem;
            }

            if (replacement is not null)
            {
                replacement.SetCurrentValue(TreeViewItem.IsSelectedProperty, true);
            }
            else
            {
                tree.ChangeSelection(selected, false);
            }
        }

        container.ParentItemsControl = null;
        container.DataItem = null;
        container.ClearHeaderedItemsControl(item);
    }

    /// <summary>ChangeSelection supports hierarchy state and container lifecycle.</summary>
    /// <param name="item">The item used for the operation.</param>
    /// <param name="selected">The selected used for the operation.</param>
    internal void ChangeSelection(TreeViewItem item, bool selected)
    {
        if (ReferenceEquals(_selectedContainer, item) == selected)
        {
            return;
        }

        var revision = ++_selectionRevision;
        var oldItem = SelectedItem;
        var previous = _selectedContainer;
        _selectedContainer = selected ? item : null;
        SetValue(SelectedItemPropertyKey, selected ? item.DataItem ?? item : null);
        if (revision != _selectionRevision)
        {
            return;
        }

        SetValue(SelectedValuePropertyKey, Primitives.Selector.ReadMemberPath(SelectedItem, SelectedValuePath));
        if (revision != _selectionRevision)
        {
            return;
        }

        if (previous is not null && !ReferenceEquals(previous, _selectedContainer))
        {
            previous.SetCurrentValue(TreeViewItem.IsSelectedProperty, false);
        }

        if (revision != _selectionRevision)
        {
            return;
        }

        OnSelectedItemChanged(new(oldItem!, SelectedItem!, SelectedItemChangedEvent) { Source = this });
    }

    /// <summary>Restores selection after an unrealized explicit item loses its logical owner.</summary>
    /// <param name="owner">The control whose items changed.</param>
    internal void RestoreRemovedSelection(ItemsControl owner)
    {
        if (_selectedContainer is not { } selected || ReferenceEquals(selected.TreeOwner, this))
        {
            return;
        }

        var replacement = owner as TreeViewItem;
        replacement ??= FirstContainer(this);

        if (replacement is not null)
        {
            replacement.SetCurrentValue(TreeViewItem.IsSelectedProperty, true);
        }
        else
        {
            ChangeSelection(selected, false);
        }
    }

    /// <summary>Navigate supports hierarchy state and container lifecycle.</summary>
    /// <param name="current">The current used for the operation.</param>
    /// <param name="e">The e used for the operation.</param>
    internal void Navigate(TreeViewItem? current, KeyEventArgs e)
    {
        if (NavigateSpecial(current, e))
        {
            return;
        }

        RefreshItemContainers();
        var target = FindNavigationTarget(current, e.Key);
        if (target is null && !IsBranchKey(current, e.Key))
        {
            return;
        }

        if (target is not null)
        {
            target.SetCurrentValue(TreeViewItem.IsSelectedProperty, true);
            _ = target.Focus();
        }

        e.Handled = true;
    }

    /// <summary>Expands an item and all its descendant containers.</summary>
    /// <param name="item">The root container to expand.</param>
    /// <returns>True when the subtree has been expanded.</returns>
    protected virtual bool ExpandSubtree(TreeViewItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.ExpandSubtree();
        return true;
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.TreeViewAutomationPeer(this);

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new TreeViewItem();

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is TreeViewItem;

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item) => PrepareItem(this, element, item);

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item) => ClearItem(element, item);

    /// <inheritdoc/>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        RestoreRemovedSelection(this);
    }

    /// <summary>Raises the routed selected item change event.</summary>
    /// <param name="e">The committed item change.</param>
    protected virtual void OnSelectedItemChanged(RoutedPropertyChangedEventArgs<object> e) => RaiseEvent(e);

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != SelectedValuePathProperty)
        {
            return;
        }

        SetValue(SelectedValuePropertyKey, Primitives.Selector.ReadMemberPath(SelectedItem, SelectedValuePath));
    }

    /// <summary>Updates <see cref="Primitives.Selector.IsSelectionActiveProperty"/>, which the items of the tree view inherit, as WPF does.</summary>
    /// <param name="e">The change of the property.</param>
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);
        var active = Primitives.Selector.IsSelectionActiveFor(this, (bool)e.NewValue!);
        if (Primitives.Selector.GetIsSelectionActive(this) == active)
        {
            return;
        }

        SetValue(Primitives.Selector.IsSelectionActivePropertyKey, active);
    }

    /// <inheritdoc/>
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        if (!ReferenceEquals(e.Source, this))
        {
            return;
        }

        RefreshItemContainers();
        (_selectedContainer ?? FirstContainer(this))?.Focus();
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        Navigate(_selectedContainer, e);
    }

    /// <summary>AppendVisible supports hierarchy state and container lifecycle.</summary>
    /// <param name="owner">The owner used for the operation.</param>
    /// <param name="result">The result used for the operation.</param>
    private static void AppendVisible(ItemsControl owner, List<TreeViewItem> result)
    {
        owner.RefreshItemContainers();
        foreach (var visual in owner.ItemsHostPanel.Children)
        {
            if (visual is not TreeViewItem child)
            {
                continue;
            }

            if (child.Visibility != Visibility.Visible || !child.IsEnabled)
            {
                continue;
            }

            result.Add(child);
            if (child.IsExpanded)
            {
                AppendVisible(child, result);
            }
        }
    }

    /// <summary>Finds the first realized hierarchical item.</summary>
    /// <param name="owner">The owner used for the operation.</param>
    /// <returns>The result of the hierarchy operation.</returns>
    private static TreeViewItem? FirstContainer(ItemsControl owner)
    {
        foreach (var child in owner.ItemsHostPanel.Children)
        {
            if (child is TreeViewItem container)
            {
                return container;
            }
        }

        return null;
    }

    /// <summary>Expands, collapses, or changes level within a branch.</summary>
    /// <param name="current">The current header.</param>
    /// <param name="key">The horizontal navigation key.</param>
    /// <returns>The next header, or null when expansion alone changed.</returns>
    private static TreeViewItem? NavigateBranch(TreeViewItem current, Key key)
    {
        if (key == Key.Right)
        {
            if (current.IsExpanded)
            {
                return FirstContainer(current);
            }

            current.SetCurrentValue(TreeViewItem.IsExpandedProperty, true);
            return null;
        }

        if (!current.IsExpanded)
        {
            return current.ParentItemsControl as TreeViewItem;
        }

        current.SetCurrentValue(TreeViewItem.IsExpandedProperty, false);
        return null;
    }

    /// <summary>Finds the container that a navigation key selects.</summary>
    /// <param name="current">The selected container, or null.</param>
    /// <param name="key">The key.</param>
    /// <returns>The container to select, or null when the key selects none.</returns>
    private TreeViewItem? FindNavigationTarget(TreeViewItem? current, Key key)
    {
        if (key == Key.End)
        {
            return LastVisible();
        }

        if (key == Key.Home || current is null)
        {
            return SelectsFirstWithoutSelection(key) ? FirstVisible() : null;
        }

        return FindRelativeTarget(current, key);
    }

    /// <summary>Ends the active selection when keyboard focus comes back to the main focus scope and is not within the tree view.</summary>
    /// <param name="sender">The root of the visual tree.</param>
    /// <param name="e">The empty event data.</param>
    private void OnFocusEnterMainFocusScope(object? sender, EventArgs e)
    {
        if (!IsKeyboardFocusWithin)
        {
            ClearValue(Primitives.Selector.IsSelectionActivePropertyKey);
        }
    }
}
