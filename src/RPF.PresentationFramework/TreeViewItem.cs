// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays a selectable header and an expandable hierarchy of child items.</summary>
public partial class TreeViewItem : HeaderedItemsControl
{
    /// <summary>Identifies whether child items are expanded.</summary>
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(nameof(IsExpanded), typeof(bool), typeof(TreeViewItem), new(false));

    /// <summary>Identifies whether the header is selected.</summary>
    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(TreeViewItem), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies whether the selection is active: the keyboard focus is within the tree view that holds the item.</summary>
    public static readonly DependencyProperty IsSelectionActiveProperty = Primitives.Selector.IsSelectionActiveProperty.AddOwner(typeof(TreeViewItem));

    /// <summary>Identifies the bubbling expansion event.</summary>
    public static readonly RoutedEvent ExpandedEvent = EventManager.RegisterRoutedEvent(nameof(Expanded), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TreeViewItem));

    /// <summary>Identifies the bubbling collapse event.</summary>
    public static readonly RoutedEvent CollapsedEvent = EventManager.RegisterRoutedEvent(nameof(Collapsed), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TreeViewItem));

    /// <summary>Identifies the bubbling selection event.</summary>
    public static readonly RoutedEvent SelectedEvent = EventManager.RegisterRoutedEvent(nameof(Selected), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TreeViewItem));

    /// <summary>Identifies the bubbling deselection event.</summary>
    public static readonly RoutedEvent UnselectedEvent = EventManager.RegisterRoutedEvent(nameof(Unselected), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TreeViewItem));

    /// <summary>The name of the presenter of the header in the template.</summary>
    private const string HeaderPartName = "PART_Header";

    /// <summary>The name of the presenter of the items in the template.</summary>
    private const string ItemsHostPartName = "ItemsHost";

    /// <summary>Initializes static members of the <see cref="TreeViewItem"/> class.</summary>
    static TreeViewItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(TreeViewItem), new FrameworkPropertyMetadata(typeof(TreeViewItem)));
        VirtualizingPanel.IsVirtualizingProperty.OverrideMetadata(typeof(TreeViewItem), new FrameworkPropertyMetadata(false));
        IsTabStopProperty.OverrideMetadata(typeof(TreeViewItem), new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="TreeViewItem"/> class.</summary>
    public TreeViewItem()
    {
        Focusable = true;
        ItemsHostPanel.Visibility = Visibility.Collapsed;
    }

    /// <summary>Occurs when child items expand.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "Preserves the canonical WPF routed event delegate.")]
    public event RoutedEventHandler Expanded { add => AddHandler(ExpandedEvent, value); remove => RemoveHandler(ExpandedEvent, value); }

    /// <summary>Occurs when child items collapse.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "Preserves the canonical WPF routed event delegate.")]
    public event RoutedEventHandler Collapsed { add => AddHandler(CollapsedEvent, value); remove => RemoveHandler(CollapsedEvent, value); }

    /// <summary>Occurs when the header becomes selected.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "Preserves the canonical WPF routed event delegate.")]
    public event RoutedEventHandler Selected { add => AddHandler(SelectedEvent, value); remove => RemoveHandler(SelectedEvent, value); }

    /// <summary>Occurs when the header becomes deselected.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "Preserves the canonical WPF routed event delegate.")]
    public event RoutedEventHandler Unselected { add => AddHandler(UnselectedEvent, value); remove => RemoveHandler(UnselectedEvent, value); }

    /// <summary>Gets or sets whether child items are expanded.</summary>
    public bool IsExpanded { get => (bool)GetValue(IsExpandedProperty)!; set => SetValue(IsExpandedProperty, value); }

    /// <summary>Gets or sets whether the header is selected.</summary>
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty)!; set => SetValue(IsSelectedProperty, value); }

    /// <summary>Gets whether keyboard focus is active within this hierarchy.</summary>
    public bool IsSelectionActive => (bool)GetValue(IsSelectionActiveProperty)!;

    /// <summary>Gets or sets the owner of this container.</summary>
    internal ItemsControl? ParentItemsControl { get; set; }

    /// <summary>Gets or sets the represented data item.</summary>
    internal object? DataItem { get; set; }

    /// <summary>Gets the root tree owning this container.</summary>
    internal TreeView? TreeOwner => (ParentItemsControl ?? ItemsControlFromItemContainer(this)) switch
    {
        TreeView tree => tree,
        TreeViewItem parent => parent.TreeOwner,
        _ => null,
    };

    /// <summary>Gets the element that shows the header: the <c>PART_Header</c> presenter of the template, or the header presentation of the control while it has no template.</summary>
    internal FrameworkElement HeaderElement => Template is not null && GetTemplateChild(HeaderPartName) is FrameworkElement header ? header : HeaderPresentation;

    /// <summary>Expands this item and every descendant item.</summary>
    public void ExpandSubtree()
    {
        SetCurrentValue(IsExpandedProperty, true);
        RefreshItemContainers();
        foreach (var child in ItemsHostPanel.Children)
        {
            if (child is TreeViewItem container)
            {
                container.ExpandSubtree();
            }
        }
    }

    /// <summary>IsDescendantOf supports hierarchy state and container lifecycle.</summary>
    /// <param name="ancestor">The ancestor used for the operation.</param>
    /// <returns>The result of the hierarchy operation.</returns>
    internal bool IsDescendantOf(TreeViewItem ancestor)
    {
        for (TreeViewItem? current = this; current is not null; current = (current.ParentItemsControl ?? ItemsControlFromItemContainer(current)) as TreeViewItem)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc/>
    internal override void OnItemsHostReplaced(Panel previous, Panel current) =>
        current.Visibility = IsExpanded ? Visibility.Visible : Visibility.Collapsed;

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.TreeViewItemAutomationPeer(this);

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new TreeViewItem();

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is TreeViewItem;

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item) => TreeView.PrepareItem(this, element, item);

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item) => TreeView.ClearItem(element, item);

    /// <inheritdoc/>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        TreeOwner?.RestoreRemovedSelection(this);
    }

    /// <summary>Raises the expansion event.</summary>
    /// <param name="e">The routed expansion event.</param>
    protected virtual void OnExpanded(RoutedEventArgs e)
    {
        e.RoutedEvent = ExpandedEvent;
        RaiseEvent(e);
    }

    /// <summary>Raises the collapse event.</summary>
    /// <param name="e">The routed collapse event.</param>
    protected virtual void OnCollapsed(RoutedEventArgs e)
    {
        e.RoutedEvent = CollapsedEvent;
        RaiseEvent(e);
    }

    /// <summary>Raises the selection event.</summary>
    /// <param name="e">The routed selection event.</param>
    protected virtual void OnSelected(RoutedEventArgs e)
    {
        e.RoutedEvent = SelectedEvent;
        RaiseEvent(e);
    }

    /// <summary>Raises the deselection event.</summary>
    /// <param name="e">The routed deselection event.</param>
    protected virtual void OnUnselected(RoutedEventArgs e)
    {
        e.RoutedEvent = UnselectedEvent;
        RaiseEvent(e);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == IsExpandedProperty)
        {
            ItemsHostPanel.Visibility = IsExpanded ? Visibility.Visible : Visibility.Collapsed;
            if (IsExpanded)
            {
                RefreshItemContainers();
                OnExpanded(new(ExpandedEvent) { Source = this });
            }
            else
            {
                OnCollapsed(new(CollapsedEvent) { Source = this });
            }

            InvalidateMeasure();
        }
        else if (e.Property == IsSelectedProperty)
        {
            TreeOwner?.ChangeSelection(this, IsSelected);
            if (IsSelected)
            {
                OnSelected(new(SelectedEvent) { Source = this });
            }
            else
            {
                OnUnselected(new(UnselectedEvent) { Source = this });
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        if (!ReferenceEquals(e.Source, this))
        {
            return;
        }

        SetCurrentValue(IsSelectedProperty, true);
    }

    /// <inheritdoc/>
    protected override void OnPointerPressed(Point position)
    {
        base.OnPointerPressed(position);
        SetCurrentValue(IsSelectedProperty, true);
        _ = Focus();
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        if (e.Key is Key.Add or Key.Subtract)
        {
            e.Handled = ExpandOnKey(e.Key == Key.Add);
            return;
        }

        TreeOwner?.Navigate(this, e);
    }

    /// <summary>Expands or collapses the item for the numeric pad keys when it has items and is enabled, as WPF does.</summary>
    /// <param name="expand">Whether to expand instead of collapse.</param>
    /// <returns>Whether the expansion changed.</returns>
    private bool ExpandOnKey(bool expand)
    {
        if (!HasItems || !IsEnabled || IsExpanded == expand)
        {
            return false;
        }

        SetCurrentValue(IsExpandedProperty, expand);
        return true;
    }
}
