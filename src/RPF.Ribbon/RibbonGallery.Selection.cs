// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonGallery.cs.
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Threading;
using System.Xml;
using Microsoft.Windows.Input;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the selection, the current item and the highlight of the gallery.</content>
public partial class RibbonGallery
{
    /// <summary>Identifies the <see cref="SelectionChanged"/> routed event, raised when <see cref="SelectedItem"/> changes.</summary>
    public static readonly RoutedEvent SelectionChangedEvent =
        EventManager.RegisterRoutedEvent(nameof(SelectionChanged), RoutingStrategy.Bubble, typeof(RoutedPropertyChangedEventHandler<object>), typeof(RibbonGallery));

    /// <summary>Identifies the <see cref="SelectedItem"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
        nameof(SelectedItem),
        typeof(object),
        typeof(RibbonGallery),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, null, CoerceSelectedItem));

    /// <summary>Identifies the <see cref="SelectedValue"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedValueProperty = DependencyProperty.Register(
        nameof(SelectedValue),
        typeof(object),
        typeof(RibbonGallery),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, null, CoerceSelectedValue));

    /// <summary>Identifies the <see cref="SelectedValuePath"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedValuePathProperty =
        DependencyProperty.Register(nameof(SelectedValuePath), typeof(string), typeof(RibbonGallery), new FrameworkPropertyMetadata(string.Empty, OnSelectedValuePathChanged));

    /// <summary>Identifies the <see cref="IsSynchronizedWithCurrentItem"/> dependency property.</summary>
    public static readonly DependencyProperty IsSynchronizedWithCurrentItemProperty =
        DependencyProperty.Register(nameof(IsSynchronizedWithCurrentItem), typeof(bool?), typeof(RibbonGallery), new FrameworkPropertyMetadata(null, OnIsSynchronizedWithCurrentItemChanged));

    /// <summary>Identifies the <see cref="HighlightedItem"/> dependency property.</summary>
    public static readonly DependencyProperty HighlightedItemProperty;

    /// <summary>The path of the binding that reads the inner text of an XML node.</summary>
    private const string InnerTextPath = "/InnerText";

    /// <summary>The key that writes the <see cref="HighlightedItem"/> property.</summary>
    private static readonly DependencyPropertyKey HighlightedItemPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HighlightedItem), typeof(object), typeof(RibbonGallery), new FrameworkPropertyMetadata(OnHighlightedItemChangedPrivate, CoerceHighlightedItem));

    /// <summary>Occurs when <see cref="SelectedItem"/> changes.</summary>
    public event RoutedPropertyChangedEventHandler<object> SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <summary>Occurs when the highlighted item changed.</summary>
    internal event EventHandler HighlightChanged;

    /// <summary>Gets or sets the selected item.</summary>
    public object SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>Gets or sets the value of the selected item, as the path <see cref="SelectedValuePath"/> reads it.</summary>
    public object SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <summary>Gets or sets the path that reads the value of the selected item.</summary>
    [Localizability(LocalizationCategory.NeverLocalize)]
    public string SelectedValuePath
    {
        get => (string)GetValue(SelectedValuePathProperty);
        set => SetValue(SelectedValuePathProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the selected item follows the current item of the collection view and the other way around. Null chooses to
    /// follow it only when the items come from a collection view source.
    /// </summary>
    public bool? IsSynchronizedWithCurrentItem
    {
        get => (bool?)GetValue(IsSynchronizedWithCurrentItemProperty);
        set => SetValue(IsSynchronizedWithCurrentItemProperty, value);
    }

    /// <summary>Gets the highlighted item.</summary>
    public object HighlightedItem
    {
        get => GetValue(HighlightedItemProperty);
        internal set => SetValue(HighlightedItemPropertyKey, value);
    }

    /// <summary>Gets or sets a value indicating whether the selected item follows the current item of the collection view.</summary>
    internal bool IsSynchronizedWithCurrentItemInternal
    {
        get => _bits[(int)Bits.IsSynchronizedWithCurrentItemInternal];
        set => _bits[(int)Bits.IsSynchronizedWithCurrentItemInternal] = value;
    }

    /// <summary>Gets or sets the view of the items, which the gallery follows the current item of.</summary>
    internal CollectionView CollectionView { get; set; }

    /// <summary>Gets or sets the view of the collection view source the items come from, which the selected item follows the current item of too.</summary>
    internal CollectionView SourceCollectionView { get; set; }

    /// <summary>Gets the containers that are selected.</summary>
    internal Collection<RibbonGalleryItem> SelectedContainers => _selectedContainers;

    /// <summary>Gets the category of the selected item.</summary>
    internal RibbonGalleryCategory SelectedCategory => _selectedContainers.Count > 0 ? _selectedContainers[0].RibbonGalleryCategory : null;

    /// <summary>Gets or sets a value indicating whether a change of the selection is being made.</summary>
    internal bool IsSelectionChangeActive
    {
        get => _bits[(int)Bits.IsSelectionChangeActive];
        set => _bits[(int)Bits.IsSelectionChangeActive] = value;
    }

    /// <summary>Gets the category of the highlighted item.</summary>
    internal RibbonGalleryCategory HighlightedCategory => _highlightedContainer?.RibbonGalleryCategory;

    /// <summary>Gets the container of the highlighted item.</summary>
    internal RibbonGalleryItem HighlightedContainer => _highlightedContainer;

    /// <summary>Gets or sets a value indicating whether a change of the highlight is being made.</summary>
    private bool IsHighlightChangeActive
    {
        get => _bits[(int)Bits.IsHighlightChangeActive];
        set => _bits[(int)Bits.IsHighlightChangeActive] = value;
    }

    /// <summary>Gets or sets a value indicating whether the selected item is coerced even when it did not change.</summary>
    private bool ShouldForceCoerceSelectedItem
    {
        get => _bits[(int)Bits.ShouldForceCoerceSelectedItem];
        set => _bits[(int)Bits.ShouldForceCoerceSelectedItem] = value;
    }

    /// <summary>Gets or sets a value indicating whether the selected value is coerced even when it did not change.</summary>
    private bool ShouldForceCoerceSelectedValue
    {
        get => _bits[(int)Bits.ShouldForceCoerceSelectedValue];
        set => _bits[(int)Bits.ShouldForceCoerceSelectedValue] = value;
    }

    /// <summary>Gets or sets a value indicating whether the highlighted item is coerced even when it did not change.</summary>
    private bool ShouldForceCoerceHighlightedItem
    {
        get => _bits[(int)Bits.ShouldForceCoerceHighlightedItem];
        set => _bits[(int)Bits.ShouldForceCoerceHighlightedItem] = value;
    }

    /// <summary>Gets the view of the collection view source the items of an items control come from.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="view">The view.</param>
    /// <returns>True when the items come from a collection view source that has a view.</returns>
    internal static bool TryGetSourceCollectionView(ItemsControl itemsControl, out CollectionView view)
    {
        view = itemsControl is not null && BindingOperations.GetBinding(itemsControl, ItemsSourceProperty)?.Source is CollectionViewSource source ? source.View as CollectionView : null;
        return view is not null;
    }

    /// <summary>Compares an item with another one, as the selection does.</summary>
    /// <param name="knownValue">The first item.</param>
    /// <param name="itemValue">The second item.</param>
    /// <returns>True when the items are equal.</returns>
    internal static bool VerifyEqual(object knownValue, object itemValue) => Equals(knownValue, itemValue);

    /// <summary>Coerces the selected item even when it did not change, which is needed once items were removed or replaced.</summary>
    internal void ForceCoerceSelectedItem()
    {
        try
        {
            ShouldForceCoerceSelectedItem = true;
            CoerceValue(SelectedItemProperty);
        }
        finally
        {
            ShouldForceCoerceSelectedItem = false;
        }
    }

    /// <summary>Coerces the selected value even when it did not change, which is needed once containers were generated.</summary>
    internal void ForceCoerceSelectedValue()
    {
        try
        {
            ShouldForceCoerceSelectedValue = true;
            CoerceValue(SelectedValueProperty);
        }
        finally
        {
            ShouldForceCoerceSelectedValue = false;
        }
    }

    /// <summary>Coerces the highlighted item even when it did not change, which is needed once items were removed or replaced.</summary>
    internal void ForceCoerceHighlightedItem()
    {
        try
        {
            ShouldForceCoerceHighlightedItem = true;
            CoerceValue(HighlightedItemProperty);
        }
        finally
        {
            ShouldForceCoerceHighlightedItem = false;
        }
    }

    /// <summary>Gets the value of an item, as the selected value path reads it.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The value; the item itself, or its inner text when it is an XML node, when there is no path.</returns>
    internal object GetSelectableValueFromItem(object item) => GetSelectableValueFromItem(item, new());

    /// <summary>
    /// Changes the selection: the selected item, the selected value, the current item and the selected state of the containers.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="container">The container of the item; null when there is none.</param>
    /// <param name="isSelected">True to select the item, false to unselect it.</param>
    internal void ChangeSelection(object item, RibbonGalleryItem container, bool isSelected)
    {
        if (IsSelectionChangeActive)
        {
            return;
        }

        var oldItem = SelectedItem;
        var selectedItemChanged = !VerifyEqual(oldItem, item);
        try
        {
            IsSelectionChangeActive = true;
            if (isSelected == selectedItemChanged)
            {
                UpdateSelectedItem(item, container, isSelected);
            }

            // The container is selected too, and tells its event.
            if (isSelected && container is not null && !_selectedContainers.Contains(container))
            {
                _selectedContainers.Add(container);
                container.IsSelected = true;
                container.OnSelected(new(RibbonGalleryItem.SelectedEvent, container));
            }
        }
        finally
        {
            IsSelectionChangeActive = false;
        }

        if (!selectedItemChanged)
        {
            return;
        }

        OnSelectionChanged(new(oldItem, isSelected ? item : null, SelectionChangedEvent));
    }

    /// <summary>Changes the highlight: the highlighted item and the highlighted state of the container.</summary>
    /// <param name="item">The item.</param>
    /// <param name="container">The container of the item; null when there is none.</param>
    /// <param name="isHighlighted">True to highlight the item, false to clear the highlight.</param>
    internal void ChangeHighlight(object item, RibbonGalleryItem container, bool isHighlighted)
    {
        if (IsHighlightChangeActive)
        {
            return;
        }

        try
        {
            IsHighlightChangeActive = true;
            _highlightedContainer?.IsHighlighted = false;
            if (!isHighlighted)
            {
                _highlightedContainer = null;
                HighlightedItem = null;
                return;
            }

            _highlightedContainer = container;
            HighlightedItem = item;
            container?.IsHighlighted = true;
        }
        finally
        {
            IsHighlightChangeActive = false;
        }
    }

    /// <summary>Raises the <see cref="SelectionChanged"/> event and runs the command with the new selected item.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnSelectionChanged(RoutedPropertyChangedEventArgs<object> e)
    {
        RaiseEvent(e);
        if (!ShouldExecuteCommand || e.Handled || e.NewValue is null)
        {
            return;
        }

        CommandHelpers.InvokeCommandSource(CommandParameter, PreviewCommandParameter, this, CommandOperation.Execute);
    }

    /// <summary>Raises the event that tells the highlight changed and previews, or stops previewing, the command.</summary>
    /// <param name="e">The change of the highlighted item.</param>
    protected virtual void OnHighlightedItemChanged(DependencyPropertyChangedEventArgs e)
    {
        HighlightChanged?.Invoke(this, EventArgs.Empty);
        if (ShouldExecuteCommand && e.OldValue is not null)
        {
            CommandHelpers.InvokeCommandSource(CommandParameter, PreviewCommandParameter, this, CommandOperation.CancelPreview);
        }

        if (!ShouldExecuteCommand || e.NewValue is null)
        {
            return;
        }

        // The preview runs in a callback of the dispatcher, so that the binding of the preview parameter is updated to the highlighted item first.
        _ = Dispatcher.BeginInvoke(
            DispatcherPriority.Send,
            (DispatcherOperationCallback)(_ =>
            {
                CommandHelpers.InvokeCommandSource(CommandParameter, PreviewCommandParameter, this, CommandOperation.Preview);
                return null;
            }),
            null);
    }

    /// <summary>Keeps the selected item in line with the current item when the gallery is initialized.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        UpdateIsSynchronizedWithCurrentItemInternal();
    }

    /// <summary>Follows the current item of the view of the new source.</summary>
    /// <param name="oldValue">The old source.</param>
    /// <param name="newValue">The new source.</param>
    protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
    {
        base.OnItemsSourceChanged(oldValue, newValue);
        UpdateIsSynchronizedWithCurrentItemInternal();

        // The containers can be generated, and the generator done, before the source changed. This is one more try to get the selection in line.
        SynchronizeWithCurrentItem();
    }

    /// <inheritdoc/>
    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        if (managerType != typeof(CurrentChangedEventManager))
        {
            return false;
        }

        if (ReferenceEquals(sender, CollectionView))
        {
            OnCurrentItemChanged();
        }
        else
        {
            OnSourceCollectionViewCurrentItemChanged();
        }

        return true;
    }

    /// <summary>Selects an item that is in the gallery, or keeps the selected item when the item is not there.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="value">The item.</param>
    /// <returns>The item; unset when the gallery does not have it.</returns>
    private static object CoerceSelectedItem(DependencyObject d, object value)
    {
        var gallery = (RibbonGallery)d;
        if (gallery.IsSelectionChangeActive)
        {
            return value;
        }

        var oldItem = gallery.SelectedItem;
        if (!VerifyEqual(oldItem, value))
        {
            if (value is null)
            {
                gallery.ChangeSelection(oldItem, null, false);
                return value;
            }

            // An item that none of the categories has is not selected.
            if (!gallery.ContainsItem(value, false, out _, out var galleryItem))
            {
                return DependencyProperty.UnsetValue;
            }

            gallery.ChangeSelection(value, galleryItem, true);
            return value;
        }

        // Items were removed or replaced, which may have removed the selected item.
        if (gallery.ShouldForceCoerceSelectedItem && !gallery.ContainsItem(value, true, out _, out _))
        {
            gallery.ChangeSelection(oldItem, null, false);
            return null;
        }

        return value;
    }

    /// <summary>Selects the item that has a value, or keeps the selected value when no item has it.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="value">The value.</param>
    /// <returns>The value; unset when no item has it.</returns>
    private static object CoerceSelectedValue(DependencyObject d, object value)
    {
        var gallery = (RibbonGallery)d;
        if (gallery.IsSelectionChangeActive)
        {
            return value;
        }

        if (!VerifyEqual(gallery.SelectedValue, value))
        {
            if (value is null)
            {
                gallery.InvalidateProperty(SelectedItemProperty);
                return value;
            }

            // A value that none of the items has is not selected.
            if (!gallery.ContainsValue(value, false, out var newItem, out _, out _))
            {
                return DependencyProperty.UnsetValue;
            }

            gallery.SetCurrentValue(SelectedItemProperty, newItem);
            return value;
        }

        // The containers were generated: the selected item follows the selected value that was set before, when an item has it by now.
        if (!gallery.ShouldForceCoerceSelectedValue)
        {
            return value;
        }

        if (!gallery.ContainsValue(value, true, out var item, out _, out _))
        {
            return DependencyProperty.UnsetValue;
        }

        gallery.SetCurrentValue(SelectedItemProperty, item);
        return value;
    }

    /// <summary>Highlights an item that is in the gallery, or keeps the highlighted item when the item is not there.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="value">The item.</param>
    /// <returns>The item; unset when the gallery does not have it.</returns>
    private static object CoerceHighlightedItem(DependencyObject d, object value)
    {
        var gallery = (RibbonGallery)d;
        if (gallery.IsHighlightChangeActive)
        {
            return value;
        }

        var oldItem = gallery.HighlightedItem;
        if (!VerifyEqual(oldItem, value))
        {
            if (value is null)
            {
                gallery.ChangeHighlight(oldItem, null, false);
                return value;
            }

            // An item that none of the categories has is not highlighted.
            if (!gallery.ContainsItem(value, false, out _, out var galleryItem))
            {
                return DependencyProperty.UnsetValue;
            }

            gallery.ChangeHighlight(value, galleryItem, true);
            return value;
        }

        // Items were removed or replaced, which may have removed the highlighted item.
        if (gallery.ShouldForceCoerceHighlightedItem && !gallery.ContainsItem(value, true, out _, out _))
        {
            gallery.ChangeHighlight(oldItem, null, false);
            return null;
        }

        return value;
    }

    /// <summary>Calls the virtual method that tells the highlighted item changed.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnHighlightedItemChangedPrivate(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RibbonGallery)d).OnHighlightedItemChanged(e);

    /// <summary>Reads the selected value again with the new path, when there is a selected value.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnSelectedValuePathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gallery = (RibbonGallery)d;
        if (!DependencyPropertyHelper.GetValueSource(gallery, SelectedValueProperty).IsCoerced && gallery.SelectedValue is null)
        {
            return;
        }

        gallery.CoerceValue(SelectedValueProperty);
    }

    /// <summary>Follows the current item, or stops following it, as the property says.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnIsSynchronizedWithCurrentItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((RibbonGallery)d).UpdateIsSynchronizedWithCurrentItemInternal();

    /// <summary>Gets the inner text of an XML node.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The inner text; null when the item is no XML node.</returns>
    private static string GetInnerText(object item) => item is XmlNode node ? node.InnerText : null;

    /// <summary>Gets the value of an item, as the selected value path reads it.</summary>
    /// <param name="item">The item.</param>
    /// <param name="dummyElement">An element that evaluates the binding of the path.</param>
    /// <returns>The value.</returns>
    private object GetSelectableValueFromItem(object item, ContentControl dummyElement)
    {
        var useXml = item is XmlNode;

        // Without a path the item is its own value, or its inner text when it is an XML node.
        if (string.IsNullOrEmpty(SelectedValuePath))
        {
            return useXml ? GetInnerText(item) : item;
        }

        var itemBinding = new Binding { Source = item };
        if (useXml)
        {
            itemBinding.XPath = SelectedValuePath;
            itemBinding.Path = new(InnerTextPath);
        }
        else
        {
            itemBinding.Path = new(SelectedValuePath);
        }

        _ = dummyElement.SetBinding(ContentControl.ContentProperty, itemBinding);
        return dummyElement.Content;
    }

    /// <summary>Changes the selected item, the selected value and the containers that are selected, for a selection or for an unselection.</summary>
    /// <param name="item">The item.</param>
    /// <param name="container">The container of the item; null when there is none.</param>
    /// <param name="isSelected">True to select the item, false to unselect it.</param>
    private void UpdateSelectedItem(object item, RibbonGalleryItem container, bool isSelected)
    {
        if (!isSelected && container is not null)
        {
            // Only one container is unselected. The selected item and the current item stay as they are, as this is what
            // happens to a container that is cleared or one that is unselected by its property.
            container.IsSelected = false;
            var index = _selectedContainers.IndexOf(container);
            if (index > -1)
            {
                _selectedContainers.RemoveAt(index);
                container.OnUnselected(new(RibbonGalleryItem.UnselectedEvent, container));
            }
        }
        else
        {
            // The selected item changes, which starts by unselecting all the containers.
            UnselectAllContainers(isSelected);
        }

        if (!isSelected)
        {
            return;
        }

        SetCurrentValue(SelectedItemProperty, item);
        SetCurrentValue(SelectedValueProperty, GetSelectableValueFromItem(item));

        // The current item follows. Without a container, the category that has the item is found.
        if (container is not null)
        {
            SynchronizeWithCurrentItem(container.RibbonGalleryCategory, item);
        }
        else
        {
            SynchronizeWithCurrentItem();
        }
    }

    /// <summary>Unselects all containers; when nothing is selected after, the selected item and the current items are cleared too.</summary>
    /// <param name="isSelected">True when an item is selected after, false when nothing is.</param>
    private void UnselectAllContainers(bool isSelected)
    {
        for (var index = 0; index < _selectedContainers.Count; index++)
        {
            var galleryItem = _selectedContainers[index];
            galleryItem.IsSelected = false;
            galleryItem.OnUnselected(new(RibbonGalleryItem.UnselectedEvent, galleryItem));
            if (!isSelected)
            {
                MoveCurrentToPosition(galleryItem.RibbonGalleryCategory.CollectionView, -1);
            }
        }

        _selectedContainers.Clear();
        if (isSelected)
        {
            return;
        }

        SetCurrentValue(SelectedItemProperty, null);
        SetCurrentValue(SelectedValueProperty, null);
        MoveCurrentToPosition(CollectionView, -1);
        MoveCurrentToPosition(SourceCollectionView, -1);

        // A combo box handles the unselected event of the items while the selected item of the gallery is still the old one. It must
        // refresh its selection properties once the selected item is null.
        if (LogicalTreeHelper.GetParent(this) is not RibbonComboBox comboBoxParent || !ReferenceEquals(this, comboBoxParent.FirstGallery) || comboBoxParent.IsSelectedItemCached)
        {
            return;
        }

        comboBoxParent.UpdateSelectionProperties();
    }

    /// <summary>Finds an item in the categories, and its container.</summary>
    /// <param name="item">The item.</param>
    /// <param name="ignoreItemContainerGeneratorStatus">True to look even when the containers are not generated.</param>
    /// <param name="category">The category that has the item.</param>
    /// <param name="galleryItem">The container of the item.</param>
    /// <returns>True when the gallery has the item, or when the containers are not generated and the status is not ignored.</returns>
    private bool ContainsItem(object item, bool ignoreItemContainerGeneratorStatus, out RibbonGalleryCategory category, out RibbonGalleryItem galleryItem)
    {
        category = null;
        galleryItem = null;
        if (!ignoreItemContainerGeneratorStatus && ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            return true;
        }

        foreach (var current in Items)
        {
            category = ItemContainerGenerator.ContainerFromItem(current) as RibbonGalleryCategory;
            if (category is null)
            {
                continue;
            }

            var index = category.Items.IndexOf(item);
            if (index > -1)
            {
                galleryItem = category.ItemContainerGenerator.ContainerFromIndex(index) as RibbonGalleryItem;
                return true;
            }

            category = null;
        }

        return false;
    }

    /// <summary>Finds the item that has a value in the categories, and its container.</summary>
    /// <param name="value">The value.</param>
    /// <param name="ignoreItemContainerGeneratorStatus">True to look even when the containers are not generated.</param>
    /// <param name="item">The item that has the value.</param>
    /// <param name="category">The category that has the item.</param>
    /// <param name="galleryItem">The container of the item.</param>
    /// <returns>True when an item has the value, or when the containers are not generated and the status is not ignored.</returns>
    private bool ContainsValue(object value, bool ignoreItemContainerGeneratorStatus, out object item, out RibbonGalleryCategory category, out RibbonGalleryItem galleryItem)
    {
        item = null;
        category = null;
        galleryItem = null;
        if (!ignoreItemContainerGeneratorStatus && ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            return true;
        }

        var dummyElement = new ContentControl();
        foreach (var current in Items)
        {
            category = ItemContainerGenerator.ContainerFromItem(current) as RibbonGalleryCategory;
            if (category is null)
            {
                continue;
            }

            for (var index = 0; index < category.Items.Count; index++)
            {
                item = category.Items[index];
                if (VerifyEqual(value, GetSelectableValueFromItem(item, dummyElement)))
                {
                    galleryItem = category.ItemContainerGenerator.ContainerFromIndex(index) as RibbonGalleryItem;
                    return true;
                }

                item = null;
            }

            category = null;
        }

        return false;
    }

    /// <summary>Moves the current item of a view, when the gallery follows the current item.</summary>
    /// <param name="cv">The view.</param>
    /// <param name="item">The item.</param>
    private void MoveCurrentTo(CollectionView cv, object item)
    {
        if (cv is null || !IsSynchronizedWithCurrentItemInternal)
        {
            return;
        }

        _ = cv.MoveCurrentTo(item);
    }

    /// <summary>Moves the current item of a view to a position, when the gallery follows the current item.</summary>
    /// <param name="cv">The view.</param>
    /// <param name="position">The position.</param>
    private void MoveCurrentToPosition(CollectionView cv, int position)
    {
        if (cv is null || !IsSynchronizedWithCurrentItemInternal)
        {
            return;
        }

        _ = cv.MoveCurrentToPosition(position);
    }

    /// <summary>Follows the current item as the property <see cref="IsSynchronizedWithCurrentItem"/> says, and tells the categories.</summary>
    private void UpdateIsSynchronizedWithCurrentItemInternal()
    {
        var oldValue = IsSynchronizedWithCurrentItemInternal;
        if (oldValue)
        {
            RemoveCurrentItemChangedListener();
        }

        // Null means to follow the current item of the source when it is a collection view source.
        IsSynchronizedWithCurrentItemInternal = IsSynchronizedWithCurrentItem ?? (IsInitialized && TryGetSourceCollectionView(this, out _));
        var newValue = IsSynchronizedWithCurrentItemInternal;
        if (newValue)
        {
            AddCurrentItemChangedListener();
            SynchronizeWithCurrentItem();
        }

        if (oldValue == newValue)
        {
            return;
        }

        for (var index = 0; index < Items.Count; index++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(index) is not RibbonGalleryCategory category)
            {
                continue;
            }

            if (newValue)
            {
                category.AddCurrentItemChangedListener();
            }
            else
            {
                category.RemoveCurrentItemChangedListener();
            }
        }
    }

    /// <summary>Follows the current item of the view of the items and of the source.</summary>
    private void AddCurrentItemChangedListener()
    {
        CollectionView = Items;
        _ = TryGetSourceCollectionView(this, out var sourceView);
        SourceCollectionView = sourceView;

        // The view of the source is followed only when it is another one.
        if (ReferenceEquals(SourceCollectionView, CollectionView.SourceCollection))
        {
            SourceCollectionView = null;
        }

        CurrentChangedEventManager.AddListener(CollectionView, this);
        if (SourceCollectionView is null)
        {
            return;
        }

        CurrentChangedEventManager.AddListener(SourceCollectionView, this);
    }

    /// <summary>Stops following the current item of the views.</summary>
    private void RemoveCurrentItemChangedListener()
    {
        if (CollectionView is not null)
        {
            CurrentChangedEventManager.RemoveListener(CollectionView, this);
            CollectionView = null;
        }

        if (SourceCollectionView is null)
        {
            return;
        }

        CurrentChangedEventManager.RemoveListener(SourceCollectionView, this);
        SourceCollectionView = null;
    }

    /// <summary>Gets the selected item and the current items in line, as far as the containers are generated.</summary>
    private void SynchronizeWithCurrentItem()
    {
        if (!IsSynchronizedWithCurrentItemInternal)
        {
            return;
        }

        var selectedItem = SelectedItem;
        if (selectedItem is not null)
        {
            // The current item follows the selected item.
            if (ContainsItem(selectedItem, false, out var category, out _))
            {
                SynchronizeWithCurrentItem(category, selectedItem);
            }

            return;
        }

        // The selected item follows the current item. The containers of the categories may not be generated yet,
        // which is retried when they are.
        if (ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
        {
            OnCurrentItemChanged();
        }

        OnSourceCollectionViewCurrentItemChanged();
    }

    /// <summary>Moves the current item of the views to the selected item.</summary>
    /// <param name="category">The category that has the selected item.</param>
    /// <param name="selectedItem">The selected item.</param>
    private void SynchronizeWithCurrentItem(RibbonGalleryCategory category, object selectedItem)
    {
        if (category is not null)
        {
            // The current item of the category is the selected item, and the one of the gallery is the category.
            MoveCurrentTo(category.CollectionView, selectedItem);
            MoveCurrentTo(CollectionView, ItemContainerGenerator.ItemFromContainer(category));
        }

        // The current item of the source is the selected item.
        var index = SourceCollectionView is not null ? SourceCollectionView.IndexOf(selectedItem) : -1;
        if (index < 0)
        {
            return;
        }

        MoveCurrentToPosition(SourceCollectionView, index);
    }

    /// <summary>Selects the first item of the category that is current in the view of the gallery.</summary>
    private void OnCurrentItemChanged()
    {
        if (CollectionView is null || IsSelectionChangeActive)
        {
            return;
        }

        if (ItemContainerGenerator.ContainerFromItem(CollectionView.CurrentItem) is not RibbonGalleryCategory { Items.IsEmpty: false } category)
        {
            return;
        }

        SetCurrentValue(SelectedItemProperty, category.Items[0]);
    }

    /// <summary>Selects the item that is current in the view of the source.</summary>
    private void OnSourceCollectionViewCurrentItemChanged()
    {
        if (IsSelectionChangeActive || SourceCollectionView is null)
        {
            return;
        }

        SetCurrentValue(SelectedItemProperty, SourceCollectionView.CurrentItem);
    }
}
