// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Runtime.ExceptionServices;

namespace System.Windows.Controls;

/// <summary>Displays selectable item containers with single, multiple, or extended selection.</summary>
public partial class ListBox : Primitives.Selector
{
    /// <summary>Identifies the selection gesture mode.</summary>
    public static readonly DependencyProperty SelectionModeProperty = DependencyProperty.Register(
        nameof(SelectionMode),
        typeof(SelectionMode),
        typeof(ListBox),
        new(SelectionMode.Single),
        static value => value is SelectionMode.Single or SelectionMode.Multiple or SelectionMode.Extended);

    /// <summary>Identifies the selected item collection.</summary>
    public static readonly DependencyProperty SelectedItemsProperty;

    /// <summary>Authorizes updates to the selected item collection.</summary>
    private static readonly DependencyPropertyKey SelectedItemsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedItems),
        typeof(IList),
        typeof(ListBox),
        new((object?)null));

    /// <summary>Stores a private reference key for null item occurrences.</summary>
    private static readonly object NullItemKey = new();

    /// <summary>Stores item occurrences independently of their collection indices.</summary>
    private List<ItemState> _states = [];

    /// <summary>Stores the selected occurrences in selection order.</summary>
    private List<ItemState> _selection = [];

    /// <summary>Stores selection membership independently of selection order.</summary>
    private HashSet<ItemState> _selectedStates = [];

    /// <summary>Prevents inherited single-selection callbacks during a list transaction.</summary>
    private bool _committing;

    /// <summary>Stores a selection requested by a binding during an active transaction.</summary>
    private List<ItemState>? _deferredSelection;

    /// <summary>Stores the range selection anchor.</summary>
    private ItemState? _anchor;

    /// <summary>Stores the occurrence used for keyboard navigation.</summary>
    private ItemState? _current;

    /// <summary>Stores item transition events deferred until all projections are committed.</summary>
    private List<(ListBoxItem Container, bool Selected)> _containerEvents = [];

    /// <summary>Initializes the read-only selection collection property and the default virtualizing items panel.</summary>
    static ListBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ListBox), new FrameworkPropertyMetadata(typeof(ListBox)));
        SelectedItemsProperty = SelectedItemsPropertyKey.DependencyProperty;

        // As in WPF, the items of a list box are hosted in a virtualizing stack panel.
        var template = new ItemsPanelTemplate { StandaloneFactory = static () => new VirtualizingStackPanel() };
        template.Seal();
        ItemsPanelProperty.OverrideMetadata(typeof(ListBox), new FrameworkPropertyMetadata(template));
    }

    /// <summary>Initializes a new instance of the <see cref="ListBox"/> class.</summary>
    public ListBox() => InitializeSelectedItems();

    /// <summary>Gets the selected items. Mutations require a multiple selection mode.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList SelectedItems => (IList)GetValue(SelectedItemsProperty)!;

    /// <summary>Gets or sets how selection gestures operate.</summary>
    public SelectionMode SelectionMode { get => (SelectionMode)GetValue(SelectionModeProperty)!; set => SetValue(SelectionModeProperty, value); }

    /// <inheritdoc/>
    internal override bool SynchronizesContainerSelection => false;

    /// <inheritdoc/>
    internal override bool UsesBaseItemPresentationTree => false;

    /// <inheritdoc/>
    protected internal override bool HandlesScrolling => true;

    /// <summary>Selects every item in a multiple selection mode.</summary>
    public void SelectAll()
    {
        VerifyMultipleSelection();
        CommitSelection([.. _states]);
    }

    /// <summary>Clears the selection.</summary>
    public void UnselectAll()
    {
        VerifyAccess();
        CommitSelection([]);
    }

    /// <summary>Applies a pointer gesture to a realized container.</summary>
    /// <param name="container">The activated container.</param>
    /// <param name="modifiers">The current input modifiers.</param>
    internal void ActivateContainer(ListBoxItem container, ModifierKeys modifiers)
    {
        var state = _states.Find(value => ReferenceEquals(value.Container ?? value.Item as ListBoxItem, container));
        if (!IsEnabled || !container.IsEnabled || state is null)
        {
            return;
        }

        _current = state;
        ApplyGesture(state, modifiers);
    }

    /// <summary>Incorporates direct changes to a container's selected state.</summary>
    /// <param name="container">The changed container.</param>
    internal void ContainerSelectionChanged(ListBoxItem container)
    {
        if (_committing)
        {
            return;
        }

        var state = _states.Find(value => ReferenceEquals(value.Container ?? value.Item as ListBoxItem, container));
        if (state is null)
        {
            return;
        }

        var next = new List<ItemState>(_selection);
        if (container.IsSelected)
        {
            if (SelectionMode == SelectionMode.Single)
            {
                next.Clear();
            }

            if (!next.Contains(state))
            {
                next.Add(state);
            }
        }
        else
        {
            _ = next.Remove(state);
        }

        CommitSelection(next);
    }

    /// <summary>Defers item events while selected properties and peer containers are updating.</summary>
    /// <param name="container">The changed item.</param>
    /// <param name="selected">The new item state.</param>
    /// <returns>Whether the item event was deferred.</returns>
    internal bool DeferContainerEvent(ListBoxItem container, bool selected)
    {
        if (!_committing)
        {
            return false;
        }

        _containerEvents.Add((container, selected));
        return true;
    }

    /// <summary>Leaves item reconciliation to this list's occurrence-aware collection handler.</summary>
    internal override void ReconcileSelectionAfterItemsChanged()
    {
    }

    /// <summary>Replaces the selected items in a multiple selection mode.</summary>
    /// <param name="selectedItems">The items to select.</param>
    /// <returns>Whether every supplied item belongs to this list.</returns>
    protected bool SetSelectedItems(IEnumerable selectedItems)
    {
        ArgumentNullException.ThrowIfNull(selectedItems);
        VerifyMultipleSelection();
        var next = new List<ItemState>();
        foreach (var item in selectedItems)
        {
            var state = FindItem(item, next);
            if (state is null)
            {
                return false;
            }

            next.Add(state);
        }

        CommitSelection(next);
        return true;
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ListBoxAutomationPeer(this);

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new ListBoxItem();

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is ListBoxItem;

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is not ListBoxItem container)
        {
            throw new InvalidOperationException("A ListBox item container must be a ListBoxItem.");
        }

        ValidateContainerOwner(container);
        base.PrepareContainerForItemOverride(element, item);
        var state = _states.Find(value => ReferenceEquals(value.Container, container))
            ?? _states.Find(value => value.Container is null && ReferenceEquals(value.Item, item));
        if (state is null)
        {
            return;
        }

        state.Container = container;
        container.Owner = this;
        var wasCommitting = _committing;
        _committing = true;
        try
        {
            var selected = _selectedStates.Contains(state);
            if (container.IsSelected != selected)
            {
                container.SetCurrentValue(ListBoxItem.IsSelectedProperty, selected);
            }
        }
        finally
        {
            _committing = wasCommitting;
        }
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ListBoxItem container && ReferenceEquals(container.Owner, this))
        {
            _ = _containerEvents.RemoveAll(value => ReferenceEquals(value.Container, container));
            container.Owner = null;
            var state = _states.Find(value => ReferenceEquals(value.Container, container));
            if (state is not null)
            {
                state.Container = null;
            }

            container.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
        }

        base.ClearContainerForItemOverride(element, item);
    }

    /// <inheritdoc/>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        if (e.Action == NotifyCollectionChangedAction.Replace && e.NewStartingIndex >= Items.Count)
        {
            // The selector looks up the replacement occurrence after the generator has prepared it.
            _ = Items.GetItemAt(e.NewStartingIndex);
        }

        var next = ReconcileOccurrences(e);
        var failure = ReleaseRemovedOccurrences(next);
        _states = next;
        RegisterExplicitContainers();
        var selected = FilterOccurrences(_selection, next);
        AdoptExplicitSelections(selected);
        if (_anchor is not null && !next.Contains(_anchor))
        {
            _anchor = null;
        }

        if (_current is not null && !next.Contains(_current))
        {
            _current = null;
        }

        try
        {
            CommitSelection(selected);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <inheritdoc/>
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        if (_committing)
        {
            return;
        }

        AdoptPrimarySelection();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size constraint)
    {
        var host = ItemsHostPanel;
        if (Template is not null)
        {
            _ = ApplyTemplate();
            host.Visibility = host.ParentVisual is ItemsPresenter ? Visibility.Visible : Visibility.Collapsed;
            var root = TemplateRoot;
            root?.Measure(constraint);
            return root?.DesiredSize ?? new();
        }

        host.Visibility = Visibility.Visible;
        var desired = base.MeasureOverride(constraint);
        for (var index = 0; index < _states.Count; index++)
        {
            _states[index].Container = ItemContainerFromIndex(index) as ListBoxItem;
        }

        SynchronizeContainers();
        return desired;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        if (Template is null)
        {
            _ = base.ArrangeOverride(arrangeBounds);
        }
        else
        {
            TemplateRoot?.Arrange(new(0, 0, arrangeBounds.Width, arrangeBounds.Height));
        }

        return arrangeBounds;
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (_committing || _states is null)
        {
            return;
        }

        if (e.Property == SelectionModeProperty && SelectionMode == SelectionMode.Single && _selection.Count > 1)
        {
            CommitSelection([_selection[0]]);
        }
        else if (e.Property == SelectedIndexProperty && !IsSelectionUpdating)
        {
            AdoptPrimarySelection();
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        if (IsSelectAllGesture(e))
        {
            SelectAll();
            e.Handled = true;
            return;
        }

        var index = _current is null ? SelectedIndex : _states.IndexOf(_current);
        if (e.Key == Input.Key.Space)
        {
            ActivateCurrentItem(index, e);
            return;
        }

        var target = GetNavigationTarget(e.Key, index);
        if (target == int.MinValue)
        {
            return;
        }

        NavigateToItem(target, e);
        e.Handled = true;
    }

    /// <summary>Checks whether an occurrence accepts physical selection.</summary>
    /// <param name="state">The occurrence to inspect.</param>
    /// <returns>Whether its container or explicit item is enabled and visible.</returns>
    private static bool CanActivate(ItemState state) =>
        (state.Container ?? state.Item as UIElement) is not UIElement element || (element.IsEnabled && element.Visibility == Visibility.Visible);

    /// <summary>Filters a requested selection to surviving item occurrences.</summary>
    /// <param name="requested">The requested occurrences.</param>
    /// <param name="available">The surviving occurrences.</param>
    /// <returns>The retained selection in its existing order.</returns>
    private static List<ItemState> FilterOccurrences(List<ItemState> requested, List<ItemState> available)
    {
        var membership = new HashSet<ItemState>(available);
        var result = new List<ItemState>();
        foreach (var state in requested)
        {
            if (membership.Contains(state))
            {
                result.Add(state);
            }
        }

        return result;
    }

    /// <summary>Copies items whose occurrences leave or enter the selection.</summary>
    /// <param name="source">The occurrences to compare.</param>
    /// <param name="excluded">The opposite selection's membership.</param>
    /// <returns>The changed source items.</returns>
    private static object?[] GetSelectionDifference(List<ItemState> source, HashSet<ItemState> excluded)
    {
        var result = new List<object?>();
        foreach (var state in source)
        {
            if (!excluded.Contains(state))
            {
                result.Add(state.Item);
            }
        }

        return result.ToArray();
    }

    /// <summary>Inserts source items as distinct occurrences.</summary>
    /// <param name="states">The occurrence collection.</param>
    /// <param name="index">The insertion position.</param>
    /// <param name="items">The new source items.</param>
    private static void InsertOccurrences(List<ItemState> states, int index, IList items)
    {
        foreach (var item in items)
        {
            states.Insert(index, new(item));
            index++;
        }
    }

    /// <summary>Applies an insertion to the occurrence order.</summary>
    /// <param name="states">The current occurrences.</param>
    /// <param name="e">The collection change.</param>
    /// <returns>The resulting occurrence order.</returns>
    private static List<ItemState> AddOccurrences(List<ItemState> states, NotifyCollectionChangedEventArgs e)
    {
        InsertOccurrences(states, e.NewStartingIndex, e.NewItems!);
        return states;
    }

    /// <summary>Applies a removal to the occurrence order.</summary>
    /// <param name="states">The current occurrences.</param>
    /// <param name="e">The collection change.</param>
    /// <returns>The resulting occurrence order.</returns>
    private static List<ItemState> RemoveOccurrences(List<ItemState> states, NotifyCollectionChangedEventArgs e)
    {
        states.RemoveRange(e.OldStartingIndex, e.OldItems!.Count);
        return states;
    }

    /// <summary>Applies a replacement to the occurrence order.</summary>
    /// <param name="states">The current occurrences.</param>
    /// <param name="e">The collection change.</param>
    /// <returns>The resulting occurrence order.</returns>
    private static List<ItemState> ReplaceOccurrences(List<ItemState> states, NotifyCollectionChangedEventArgs e)
    {
        var oldItems = e.OldItems!;
        var previous = states.GetRange(e.OldStartingIndex, oldItems.Count);
        states.RemoveRange(e.OldStartingIndex, oldItems.Count);
        var offset = 0;
        foreach (var item in e.NewItems!)
        {
            var oldState = offset < previous.Count ? previous[offset] : null;
            var state = oldState is not null && ReferenceEquals(oldState.Item, item) && ReferenceEquals(oldItems[offset], item)
                ? oldState
                : new ItemState(item);
            states.Insert(e.NewStartingIndex + offset, state);
            offset++;
        }

        return states;
    }

    /// <summary>Remaps a visual retained by the shared container coordinator to its latest occurrence.</summary>
    /// <param name="state">The removed occurrence.</param>
    /// <param name="next">The surviving occurrences.</param>
    private void TransferRetainedContainer(ItemState state, List<ItemState> next)
    {
        if (state.Container is not { ParentVisual: not null } container)
        {
            return;
        }

        if (Containers is not { } containers)
        {
            return;
        }

        var index = containers.IndexFromContainer(container);
        if (index < 0 || index >= next.Count || next[index].Container is not null ||
            !containers.TryGetItem(container, out var item) || !ReferenceEquals(next[index].Item, item))
        {
            return;
        }

        next[index].Container = container;
        state.Container = null;
    }

    /// <summary>Checks whether a navigation gesture changes selection.</summary>
    /// <param name="modifiers">The input modifiers.</param>
    /// <returns>Whether navigation should select its target.</returns>
    private bool ShouldSelectNavigation(ModifierKeys modifiers) => SelectionMode switch
    {
        SelectionMode.Single => true,
        SelectionMode.Multiple => false,
        _ => (modifiers & Input.ModifierKeys.Control) == 0 || (modifiers & Input.ModifierKeys.Shift) != 0,
    };

    /// <summary>Checks the mode-specific SelectAll shortcut.</summary>
    /// <param name="e">The key gesture.</param>
    /// <returns>Whether the gesture selects all items.</returns>
    private bool IsSelectAllGesture(KeyEventArgs e) =>
        e.Key == Input.Key.A && (e.Modifiers & Input.ModifierKeys.Control) != 0 && SelectionMode != SelectionMode.Single;

    /// <summary>Activates the current occurrence using Space.</summary>
    /// <param name="index">The current occurrence index.</param>
    /// <param name="e">The key gesture.</param>
    private void ActivateCurrentItem(int index, KeyEventArgs e)
    {
        if (index < 0 || index >= _states.Count || !CanActivate(_states[index]))
        {
            return;
        }

        ApplyGesture(_states[index], e.Modifiers);
        e.Handled = true;
    }

    /// <summary>Computes the first navigation candidate.</summary>
    /// <param name="key">The navigation key.</param>
    /// <param name="index">The current occurrence index.</param>
    /// <returns>The candidate, or a sentinel for an unrelated key.</returns>
    private int GetNavigationTarget(Key key, int index) => key switch
    {
        Input.Key.Home => 0,
        Input.Key.End => _states.Count - 1,
        Input.Key.Down => index + 1,
        Input.Key.Up => index < 0 ? _states.Count - 1 : index - 1,
        Input.Key.PageDown => GetPageTarget(index, true),
        Input.Key.PageUp => GetPageTarget(index, false),
        _ => int.MinValue,
    };

    /// <summary>Computes the target of a page step as WPF does: the last or first item in view, or a page further when the current item is already there.</summary>
    /// <param name="index">The current occurrence index.</param>
    /// <param name="down">Whether the step goes toward the end.</param>
    /// <returns>The candidate, or a sentinel when the items host does not page.</returns>
    private int GetPageTarget(int index, bool down)
    {
        if (ItemsHostPanel is not VirtualizingStackPanel panel || panel.VisibleItemRange() is not { } range)
        {
            return GetViewportEdgeTarget(down);
        }

        var page = Math.Max(1, range.Last - range.First);
        if (down)
        {
            return index < range.Last ? range.Last : Math.Min(_states.Count - 1, index + page);
        }

        return index > range.First ? range.First : Math.Max(0, index - page);
    }

    /// <summary>Computes the target of a page step for an items host that does not virtualize: the item at the edge of the viewport, or of the next page.</summary>
    /// <param name="down">Whether the step goes toward the end.</param>
    /// <returns>The candidate, or a sentinel when the items are not in a scrolling viewport that has focus.</returns>
    private int GetViewportEdgeTarget(bool down)
    {
        if (Keyboard.FocusedElement as DependencyObject is not { } source || FindViewport(source) is not { } viewport)
        {
            return int.MinValue;
        }

        // Pending scroll commands, such as the one that brought the focused item into view, run first so that they do not undo the page step.
        UpdateLayout();
        var direction = down ? FocusNavigationDirection.Down : FocusNavigationDirection.Up;
        var target = IndexOfEdgeItem(source, direction, viewport);
        if (target >= 0 && target == IndexOfItemContaining(source))
        {
            // Focus is at the edge of the viewport already, so the step goes a page further.
            if (down)
            {
                viewport.PageDown();
            }
            else
            {
                viewport.PageUp();
            }

            UpdateLayout();
            target = IndexOfEdgeItem(source, direction, viewport);
        }

        return target >= 0 ? target : int.MinValue;
    }

    /// <summary>Finds the scroll content presenter that shows an element of the list.</summary>
    /// <param name="source">The element, such as the focused item.</param>
    /// <returns>The presenter, or null when the element is not in one.</returns>
    private ScrollContentPresenter? FindViewport(DependencyObject source)
    {
        for (var visual = source as Visual; visual is not null; visual = visual.ParentVisual)
        {
            if (visual is ScrollContentPresenter presenter)
            {
                return presenter;
            }
        }

        return null;
    }

    /// <summary>Finds the index of the item at the edge of the viewport in a direction.</summary>
    /// <param name="source">The element focus moves from.</param>
    /// <param name="direction">The direction of the page step.</param>
    /// <param name="viewport">The viewport.</param>
    /// <returns>The index, or -1 when no item is in the viewport.</returns>
    private int IndexOfEdgeItem(DependencyObject source, FocusNavigationDirection direction, ScrollContentPresenter viewport) =>
        IndexOfItemContaining(KeyboardNavigation.Current.PredictFocusedElementAtViewportEdge(source, direction, treeViewNavigation: false, viewport, viewport));

    /// <summary>Finds the index of the item whose container is an element or contains it.</summary>
    /// <param name="element">The element, or null.</param>
    /// <returns>The index, or -1 when the element is in no container of the list.</returns>
    private int IndexOfItemContaining(DependencyObject? element)
    {
        for (var current = element as Visual; current is not null; current = current.ParentVisual)
        {
            if (current is not ListBoxItem container)
            {
                continue;
            }

            for (var index = 0; index < _states.Count; index++)
            {
                if (ReferenceEquals(_states[index].Container ?? _states[index].Item as ListBoxItem, container))
                {
                    return index;
                }
            }
        }

        return -1;
    }

    /// <summary>Moves focus past disabled occurrences and optionally selects the target.</summary>
    /// <param name="target">The first candidate index.</param>
    /// <param name="e">The navigation gesture.</param>
    private void NavigateToItem(int target, KeyEventArgs e)
    {
        var step = e.Key is Input.Key.Up or Input.Key.End or Input.Key.PageUp ? -1 : 1;
        for (; target >= 0 && target < _states.Count; target += step)
        {
            if (!CanActivate(_states[target]))
            {
                continue;
            }

            _current = _states[target];

            // A virtualizing host realizes the target first, so that it can take the focus.
            _ = (BringItemIndexIntoView(target) as UIElement ?? _current.Container)?.Focus();
            if (ShouldSelectNavigation(e.Modifiers))
            {
                ApplyGesture(_current, e.Modifiers);
            }

            return;
        }
    }

    /// <summary>Rejects preparing a container that belongs to another list.</summary>
    /// <param name="container">The proposed container.</param>
    private void ValidateContainerOwner(ListBoxItem container)
    {
        if (container.ComboBoxOwner is null && (container.Owner is null || ReferenceEquals(container.Owner, this)))
        {
            return;
        }

        throw new InvalidOperationException("A ListBoxItem already belongs to another list.");
    }

    /// <summary>Wires explicit items before their first layout without taking foreign ownership.</summary>
    private void RegisterExplicitContainers()
    {
        foreach (var state in _states)
        {
            if (state.Item is ListBoxItem { ComboBoxOwner: null } container && (container.Owner is null || ReferenceEquals(container.Owner, this)))
            {
                container.Owner = this;
            }
        }
    }

    /// <summary>Adopts explicit containers that were selected before they joined the list.</summary>
    /// <param name="selected">The pending selection.</param>
    private void AdoptExplicitSelections(List<ItemState> selected)
    {
        var membership = new HashSet<ItemState>(selected);
        foreach (var state in _states)
        {
            if (state.Item is not ListBoxItem { IsSelected: true } container || !ReferenceEquals(container.Owner, this) || membership.Contains(state))
            {
                continue;
            }

            if (SelectionMode == SelectionMode.Single)
            {
                selected.Clear();
                membership.Clear();
            }

            selected.Add(state);
            _ = membership.Add(state);
        }
    }

    /// <summary>Releases removed occurrences and remaps duplicate retained visuals.</summary>
    /// <param name="next">The surviving occurrences.</param>
    /// <returns>The first release failure, if a user callback throws.</returns>
    private ExceptionDispatchInfo? ReleaseRemovedOccurrences(List<ItemState> next)
    {
        ExceptionDispatchInfo? failure = null;
        var membership = new HashSet<ItemState>(next);
        foreach (var state in _states)
        {
            if (membership.Contains(state))
            {
                continue;
            }

            TransferRetainedContainer(state, next);
            try
            {
                ReleaseExplicitContainer(state, next);
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }

        return failure;
    }

    /// <summary>Releases logical ownership of explicit items removed before their first layout.</summary>
    /// <param name="state">The removed occurrence.</param>
    /// <param name="next">The surviving occurrences.</param>
    private void ReleaseExplicitContainer(ItemState state, List<ItemState> next)
    {
        if (state.Item is not ListBoxItem container || !ReferenceEquals(container.Owner, this) ||
            next.Exists(value => ReferenceEquals(value.Item, container)))
        {
            return;
        }

        container.Owner = null;
        container.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
    }

    /// <summary>Preserves exact local occurrences or matches identities after a source reset.</summary>
    /// <param name="e">The source change.</param>
    /// <returns>The new occurrence order.</returns>
    private List<ItemState> ReconcileOccurrences(NotifyCollectionChangedEventArgs e)
    {
        var next = new List<ItemState>(_states);
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                return AddOccurrences(next, e);

            case NotifyCollectionChangedAction.Remove:
                return RemoveOccurrences(next, e);

            case NotifyCollectionChangedAction.Replace:
                return IsCurrentReplacement(e) ? ReplaceOccurrences(next, e) : ReconcileReset(next);

            case NotifyCollectionChangedAction.Move:
            {
                var moved = next.GetRange(e.OldStartingIndex, e.OldItems!.Count);
                next.RemoveRange(e.OldStartingIndex, moved.Count);
                next.InsertRange(e.NewStartingIndex, moved);
                break;
            }

            default:
                return ReconcileReset(next);
        }

        return next;
    }

    /// <summary>Tests whether a replacement still describes the collection after its preparation callbacks.</summary>
    /// <param name="change">The replacement being reconciled.</param>
    /// <returns>Whether the positional replacement can still update selection occurrences.</returns>
    private bool IsCurrentReplacement(NotifyCollectionChangedEventArgs change)
    {
        var start = change.NewStartingIndex;
        var oldStart = change.OldStartingIndex;
        var oldCount = change.OldItems!.Count;
        var replacements = change.NewItems!;
        if (start < 0 || oldStart < 0 || oldStart > _states.Count - oldCount ||
            start > Items.Count - replacements.Count || Items.Count != _states.Count - oldCount + replacements.Count)
        {
            return false;
        }

        for (var offset = 0; offset < replacements.Count; offset++)
        {
            if (!ReferenceEquals(Items[start + offset], replacements[offset]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Preserves occurrence identities in order when the source publishes only a reset.</summary>
    /// <param name="available">The previous occurrences.</param>
    /// <returns>The reset occurrence order.</returns>
    private List<ItemState> ReconcileReset(List<ItemState> available)
    {
        var heads = new Dictionary<object, int>(available.Count, ReferenceEqualityComparer.Instance);
        var following = new int[available.Count];
        for (var index = available.Count - 1; index >= 0; index--)
        {
            var key = available[index].Item ?? NullItemKey;
            following[index] = heads.TryGetValue(key, out var head) ? head : -1;
            heads[key] = index;
        }

        var next = new List<ItemState>(Items.Count);
        foreach (var item in Items)
        {
            var key = item ?? NullItemKey;
            if (!heads.TryGetValue(key, out var index) || index < 0)
            {
                next.Add(new(item));
                continue;
            }

            next.Add(available[index]);
            heads[key] = following[index];
        }

        return next;
    }

    /// <summary>Selects enabled occurrences between the anchor and the current item.</summary>
    /// <param name="state">The range endpoint.</param>
    /// <param name="preserve">Whether the existing selection should be retained.</param>
    private void SelectRange(ItemState state, bool preserve)
    {
        _anchor ??= _selection.Count == 0 ? state : _selection[0];
        var first = _states.IndexOf(_anchor);
        var last = _states.IndexOf(state);
        var next = preserve ? new List<ItemState>(_selection) : [];
        var membership = new HashSet<ItemState>(next);
        for (var index = Math.Min(first, last); index <= Math.Max(first, last); index++)
        {
            var candidate = _states[index];
            if (CanActivate(candidate) && membership.Add(candidate))
            {
                next.Add(candidate);
            }
        }

        CommitSelection(next);
    }

    /// <summary>Toggles an occurrence while preserving its peers.</summary>
    /// <param name="state">The toggled occurrence.</param>
    private void ToggleOccurrence(ItemState state)
    {
        var next = new List<ItemState>(_selection);
        if (!next.Remove(state))
        {
            next.Add(state);
        }

        CommitSelection(next);
    }

    /// <summary>Copies selected source items for enumeration and array copying.</summary>
    /// <returns>The current selection snapshot.</returns>
    private object?[] SnapshotSelectedItems()
    {
        var result = new object?[_selection.Count];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = _selection[index].Item;
        }

        return result;
    }

    /// <summary>Applies mode-specific pointer or Space selection.</summary>
    /// <param name="state">The target occurrence.</param>
    /// <param name="modifiers">The input modifiers.</param>
    private void ApplyGesture(ItemState state, ModifierKeys modifiers)
    {
        var control = (modifiers & Input.ModifierKeys.Control) != 0;
        if (SelectionMode == SelectionMode.Extended && (modifiers & Input.ModifierKeys.Shift) != 0)
        {
            SelectRange(state, control);
            return;
        }

        _anchor = state;
        if (SelectionMode == SelectionMode.Multiple || (SelectionMode == SelectionMode.Extended && control))
        {
            ToggleOccurrence(state);
            return;
        }

        CommitSelection([state]);
    }

    /// <summary>Reconciles a public single-selection property assignment.</summary>
    private void AdoptPrimarySelection()
    {
        var state = SelectedIndex >= 0 && SelectedIndex < _states.Count ? _states[SelectedIndex] : null;
        _current = state;
        _anchor = state;
        CommitSelection(state is null ? [] : [state]);
    }

    /// <summary>Commits all selection projections before publishing one list event.</summary>
    /// <param name="next">The selected occurrences.</param>
    private void CommitSelection(List<ItemState> next)
    {
        if (_committing)
        {
            _deferredSelection = next;
            return;
        }

        var membership = new HashSet<ItemState>(next);
        var removed = GetSelectionDifference(_selection, membership);
        var added = GetSelectionDifference(next, _selectedStates);
        _selection = next;
        _selectedStates = membership;
        _committing = true;
        try
        {
            var primary = next.Count == 0 ? null : next[0];
            var index = primary is null ? -1 : _states.IndexOf(primary);
            if (index == SelectedIndex && !ReferenceEquals(primary?.Item, SelectedItem))
            {
                SetCurrentValue(SelectedIndexProperty, -1);
            }

            SetCurrentValue(SelectedIndexProperty, index);
            SynchronizeContainers();
        }
        finally
        {
            _committing = false;
        }

        var containerEvents = _containerEvents;
        _containerEvents = [];
        var deferredSelection = _deferredSelection;
        _deferredSelection = null;

        if (removed.Length != 0 || added.Length != 0)
        {
            base.OnSelectionChanged(new(SelectionChangedEvent, removed, added) { Source = this });
        }

        foreach (var (container, selected) in containerEvents)
        {
            container.RaiseSelectionEvent(selected);
        }

        if (deferredSelection is null)
        {
            return;
        }

        CommitSelection(FilterOccurrences(deferredSelection, _states));
    }

    /// <summary>Updates container selection while preserving container bindings.</summary>
    private void SynchronizeContainers()
    {
        var wasCommitting = _committing;
        _committing = true;
        try
        {
            foreach (var state in _states)
            {
                var container = state.Container ?? state.Item as ListBoxItem;
                if (container is not null && ReferenceEquals(container.Owner, this))
                {
                    var selected = _selectedStates.Contains(state);
                    if (container.IsSelected != selected)
                    {
                        container.SetCurrentValue(ListBoxItem.IsSelectedProperty, selected);
                    }
                }
            }
        }
        finally
        {
            _committing = wasCommitting;
        }

        if (wasCommitting)
        {
            return;
        }

        var events = _containerEvents;
        _containerEvents = [];
        foreach (var (container, selected) in events)
        {
            container.RaiseSelectionEvent(selected);
        }
    }

    /// <summary>Finds an item occurrence not already used by a requested selection.</summary>
    /// <param name="item">The item.</param>
    /// <param name="excluded">Occurrences already selected.</param>
    /// <returns>The matching occurrence.</returns>
    private ItemState? FindItem(object? item, List<ItemState> excluded) =>
        _states.Find(value => !excluded.Contains(value) && ReferenceEquals(value.Item, item))
        ?? _states.Find(value => !excluded.Contains(value) && Equals(value.Item, item));

    /// <summary>Rejects multiple selection operations in single mode.</summary>
    private void VerifyMultipleSelection()
    {
        VerifyAccess();
        if (SelectionMode != SelectionMode.Single)
        {
            return;
        }

        throw new InvalidOperationException("This operation requires Multiple or Extended selection mode.");
    }

    /// <summary>Assigns the live read-only selection collection after instance fields are initialized.</summary>
    private void InitializeSelectedItems() => SetValue(SelectedItemsPropertyKey, new SelectedItemCollection(this));

    /// <summary>Stores one item occurrence and its realized container.</summary>
    /// <param name="item">The source item.</param>
    private sealed class ItemState(object? item)
    {
        /// <summary>Gets the source item.</summary>
        internal object? Item { get; } = item;

        /// <summary>Gets or sets the realized container.</summary>
        internal ListBoxItem? Container { get; set; }
    }

    /// <summary>Exposes selection transactions through the WPF IList surface.</summary>
    /// <param name="owner">The owning list.</param>
    private sealed class SelectedItemCollection(ListBox owner) : IList
    {
        /// <inheritdoc/>
        public int Count => owner._selection.Count;

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        public bool IsFixedSize => false;

        /// <inheritdoc/>
        public bool IsSynchronized => false;

        /// <inheritdoc/>
        public object SyncRoot => this;

        /// <inheritdoc/>
        public object? this[int index]
        {
            get => owner._selection[index].Item;
            set
            {
                owner.VerifyMultipleSelection();
                var next = new List<ItemState>(owner._selection);
                next.RemoveAt(index);
                var state = owner.FindItem(value, next) ?? throw new ArgumentException("The item is not in the list.", nameof(value));
                next.Insert(index, state);
                owner.CommitSelection(next);
            }
        }

        /// <inheritdoc/>
        public int Add(object? value)
        {
            owner.VerifyMultipleSelection();
            var next = new List<ItemState>(owner._selection);
            var state = owner.FindItem(value, next);
            if (state is null)
            {
                return IndexOf(value);
            }

            next.Add(state);
            owner.CommitSelection(next);
            return next.Count - 1;
        }

        /// <inheritdoc/>
        public void Clear()
        {
            owner.VerifyMultipleSelection();
            owner.UnselectAll();
        }

        /// <inheritdoc/>
        public bool Contains(object? value) => IndexOf(value) >= 0;

        /// <inheritdoc/>
        public int IndexOf(object? value) => owner._selection.FindIndex(state => Equals(state.Item, value));

        /// <inheritdoc/>
        public void Insert(int index, object? value)
        {
            owner.VerifyMultipleSelection();
            var next = new List<ItemState>(owner._selection);
            var state = owner.FindItem(value, next) ?? throw new ArgumentException("The item is not in the list.", nameof(value));
            next.Insert(index, state);
            owner.CommitSelection(next);
        }

        /// <inheritdoc/>
        public void Remove(object? value)
        {
            owner.VerifyMultipleSelection();
            var index = IndexOf(value);
            if (index < 0)
            {
                return;
            }

            RemoveAt(index);
        }

        /// <inheritdoc/>
        public void RemoveAt(int index)
        {
            owner.VerifyMultipleSelection();
            var next = new List<ItemState>(owner._selection);
            next.RemoveAt(index);
            owner.CommitSelection(next);
        }

        /// <inheritdoc/>
        public void CopyTo(Array array, int index) => owner.SnapshotSelectedItems().CopyTo(array, index);

        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => owner.SnapshotSelectedItems().GetEnumerator();
    }
}
