// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonGalleryCategory.cs.
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Data;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>A category of a ribbon gallery: a header over the items of the category, which are laid out in columns of one width.</summary>
[StyleTypedProperty(Property = nameof(ItemContainerStyle), StyleTargetType = typeof(RibbonGalleryItem))]
[TemplatePart(Name = ItemsHostName, Type = typeof(ItemsPresenter))]
[TemplatePart(Name = HeaderPresenterName, Type = typeof(ContentPresenter))]
public partial class RibbonGalleryCategory : HeaderedItemsControl, IWeakEventListener
{
    /// <summary>Identifies the <see cref="MinColumnCount"/> dependency property, which the gallery defines and the category takes from it unless it is set here.</summary>
    public static readonly DependencyProperty MinColumnCountProperty = RibbonGallery.MinColumnCountProperty.AddOwner(
        typeof(RibbonGalleryCategory),
        new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsMeasure, OnNotifyPropertyChanged, CoerceMinColumnCount));

    /// <summary>Identifies the <see cref="MaxColumnCount"/> dependency property, which the gallery defines and the category takes from it unless it is set here.</summary>
    public static readonly DependencyProperty MaxColumnCountProperty = RibbonGallery.MaxColumnCountProperty.AddOwner(
        typeof(RibbonGalleryCategory),
        new FrameworkPropertyMetadata(int.MaxValue, FrameworkPropertyMetadataOptions.AffectsMeasure, OnNotifyPropertyChanged, CoerceMaxColumnCount));

    /// <summary>Identifies the <see cref="ColumnsStretchToFill"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnsStretchToFillProperty =
        RibbonGallery.ColumnsStretchToFillProperty.AddOwner(typeof(RibbonGalleryCategory), new FrameworkPropertyMetadata(false, OnNotifyPropertyChanged));

    /// <summary>Identifies the <see cref="IsSharedColumnSizeScope"/> dependency property.</summary>
    public static readonly DependencyProperty IsSharedColumnSizeScopeProperty = RibbonGallery.IsSharedColumnSizeScopeProperty.AddOwner(
        typeof(RibbonGalleryCategory),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure, OnNotifyPropertyChanged));

    /// <summary>Identifies the <see cref="HeaderVisibility"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderVisibilityProperty =
        DependencyProperty.Register(nameof(HeaderVisibility), typeof(Visibility), typeof(RibbonGalleryCategory), new FrameworkPropertyMetadata(Visibility.Visible));

    /// <summary>The name of the template part that shows the items.</summary>
    private const string ItemsHostName = "ItemsHost";

    /// <summary>The name of the template part that shows the header.</summary>
    private const string HeaderPresenterName = "PART_Header";

    /// <summary>The presenter of the header.</summary>
    private ContentPresenter _headerPresenter;

    /// <summary>Initializes static members of the <see cref="RibbonGalleryCategory"/> class.</summary>
    static RibbonGalleryCategory()
    {
        var ownerType = typeof(RibbonGalleryCategory);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        ItemTemplateProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, OnNotifyPropertyChanged, CoerceItemTemplate));
        ItemContainerStyleProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnNotifyPropertyChanged, CoerceItemContainerStyle));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Initializes a new instance of the <see cref="RibbonGalleryCategory"/> class.</summary>
    public RibbonGalleryCategory() => ItemContainerGenerator.StatusChanged += OnItemContainerGeneratorStatusChanged;

    /// <summary>Gets or sets the smallest number of columns; the category takes the number of its gallery unless one is set here.</summary>
    public int MinColumnCount
    {
        get => (int)GetValue(MinColumnCountProperty);
        set => SetValue(MinColumnCountProperty, value);
    }

    /// <summary>Gets or sets the largest number of columns; the category takes the number of its gallery unless one is set here.</summary>
    public int MaxColumnCount
    {
        get => (int)GetValue(MaxColumnCountProperty);
        set => SetValue(MaxColumnCountProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the columns are stretched to take all of the width; this is used only while the category is a scope of column size.</summary>
    public bool ColumnsStretchToFill
    {
        get => (bool)GetValue(ColumnsStretchToFillProperty);
        set => SetValue(ColumnsStretchToFillProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the category is a scope of its own for the width of the columns, instead of its gallery. When the gallery and the
    /// category are both a scope, or neither is, the scope is the gallery; the gallery is one by default and the category is not.
    /// </summary>
    public bool IsSharedColumnSizeScope
    {
        get => (bool)GetValue(IsSharedColumnSizeScopeProperty);
        set => SetValue(IsSharedColumnSizeScopeProperty, value);
    }

    /// <summary>Gets or sets whether the header of the category is shown.</summary>
    public Visibility HeaderVisibility
    {
        get => (Visibility)GetValue(HeaderVisibilityProperty);
        set => SetValue(HeaderVisibilityProperty, value);
    }

    /// <summary>Gets the number and the height of the items, from which the panel of the categories calculates the delta of a line of scrolling.</summary>
    internal ItemHeightTotals AverageItemHeightInfo { get; } = new();

    /// <summary>Gets or sets the gallery that holds the category.</summary>
    internal RibbonGallery RibbonGallery { get; set; }

    /// <summary>Gets or sets the panel that shows the items, which it registers itself as.</summary>
    internal Panel ItemsHostSite { get; set; }

    /// <summary>Gets the width of the widest item, as the panel of the items measured it.</summary>
    internal double MaxColumnWidth => ItemsHostSite is RibbonGalleryItemsPanel panel ? panel.MaxColumnWidth : 0.0;

    /// <summary>Gets the presenter of the header.</summary>
    internal ContentPresenter HeaderPresenter => _headerPresenter;

    /// <summary>Gets or sets the view of the items, which the category follows the current item of while its gallery is synchronized with the current item.</summary>
    internal CollectionView CollectionView { get; set; }

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _headerPresenter = (ContentPresenter)GetTemplateChild(HeaderPresenterName);
        SyncProperties();
    }

    /// <summary>Takes up the properties of the gallery that the category follows.</summary>
    internal void SyncProperties()
    {
        PropertyHelper.TransferProperty(this, ItemTemplateProperty);
        PropertyHelper.TransferProperty(this, ItemContainerStyleProperty);
        PropertyHelper.TransferProperty(this, MinColumnCountProperty);
        PropertyHelper.TransferProperty(this, MaxColumnCountProperty);
    }

    /// <summary>Takes up the property of the gallery that changed, when the category follows it.</summary>
    /// <param name="e">The change of the property.</param>
    internal void NotifyPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == ItemTemplateProperty || e.Property == RibbonGallery.GalleryItemTemplateProperty)
        {
            PropertyHelper.TransferProperty(this, ItemTemplateProperty);
        }
        else if (e.Property == ItemContainerStyleProperty || e.Property == RibbonGallery.GalleryItemStyleProperty)
        {
            PropertyHelper.TransferProperty(this, ItemContainerStyleProperty);
        }
        else if (e.Property == MinColumnCountProperty)
        {
            PropertyHelper.TransferProperty(this, MinColumnCountProperty);
        }
        else if (e.Property == MaxColumnCountProperty)
        {
            PropertyHelper.TransferProperty(this, MaxColumnCountProperty);
        }
    }

    /// <summary>Follows the current item of the view of the items, when the gallery is synchronized with the current item.</summary>
    internal void AddCurrentItemChangedListener()
    {
        if (RibbonGallery is not { IsSynchronizedWithCurrentItemInternal: true })
        {
            return;
        }

        CollectionView = Items;

        // The currency of the view of this category is followed.
        CurrentChangedEventManager.AddListener(CollectionView, this);
    }

    /// <summary>Stops following the current item of the view of the items.</summary>
    internal void RemoveCurrentItemChangedListener()
    {
        if (CollectionView is null)
        {
            return;
        }

        CurrentChangedEventManager.RemoveListener(CollectionView, this);
        CollectionView = null;
    }

    /// <inheritdoc/>
    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        if (managerType != typeof(CurrentChangedEventManager))
        {
            return false;
        }

        OnCurrentItemChanged();
        return true;
    }

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is RibbonGalleryItem;

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new RibbonGalleryItem();

    /// <summary>Selects the item container when it holds the selected item of the gallery, and makes a selected container the selected item of the gallery when there is none.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        var galleryItem = (RibbonGalleryItem)element;
        galleryItem.RibbonGalleryCategory = this;
        if (RibbonGallery is { } gallery)
        {
            SynchronizeSelection(gallery, galleryItem, item);
        }

        galleryItem.SyncKeyTipAndContent();
        base.PrepareContainerForItemOverride(element, item);
    }

    /// <summary>Clears the selection and the highlight of an item container that is detached.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        var galleryItem = (RibbonGalleryItem)element;

        // The gallery is told directly, not by the properties of the container, because the generator has detached the container
        // already and could not tell the item of the container when the properties change.
        if (galleryItem.IsHighlighted)
        {
            galleryItem.RibbonGallery?.ChangeHighlight(item, galleryItem, false);
        }

        if (galleryItem.IsSelected)
        {
            galleryItem.RibbonGallery?.ChangeSelection(item, galleryItem, false);
        }

        galleryItem.RibbonGalleryCategory = null;
        base.ClearContainerForItemOverride(element, item);
    }

    /// <summary>Follows the current item of the view of the items.</summary>
    /// <param name="e">The new source.</param>
    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        AddCurrentItemChangedListener();
    }

    /// <summary>Follows the current item of the view of the new source.</summary>
    /// <param name="oldValue">The old source.</param>
    /// <param name="newValue">The new source.</param>
    protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
    {
        base.OnItemsSourceChanged(oldValue, newValue);
        RemoveCurrentItemChangedListener();
        AddCurrentItemChangedListener();

        // The containers can be generated, and the generator done, before the source changed. This is one more try to get the selection in line.
        SynchronizeWithCurrentItem();
    }

    /// <summary>Keeps the selected and the highlighted item of the gallery in line with the items of the category.</summary>
    /// <param name="e">The change of the items.</param>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        if (RibbonGallery is not { } gallery)
        {
            return;
        }

        if (e.Action is NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Replace)
        {
            SynchronizeAfterRemove(gallery, e.OldItems);
        }
        else if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            SynchronizeAfterReset(gallery);
        }
        else if (e.Action != NotifyCollectionChangedAction.Add)
        {
            return;
        }

        // The width of the columns is calculated again.
        gallery.IsMaxColumnWidthValid = false;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonGalleryCategoryAutomationPeer(this);

    /// <summary>Takes up the changed property and lets the gallery lay out the categories again when the property is about the layout.</summary>
    /// <param name="d">The category.</param>
    /// <param name="e">The change.</param>
    private static void OnNotifyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var galleryCategory = (RibbonGalleryCategory)d;
        galleryCategory.NotifyPropertyChanged(e);

        // The panels of all the categories measure with these.
        if (e.Property != MinColumnCountProperty && e.Property != MaxColumnCountProperty && e.Property != IsSharedColumnSizeScopeProperty && e.Property != ColumnsStretchToFillProperty)
        {
            return;
        }

        galleryCategory.RibbonGallery?.InvalidateMeasureOnAllCategoriesPanel();
    }

    /// <summary>Takes the item template of the gallery unless one is set on the category.</summary>
    /// <param name="d">The category.</param>
    /// <param name="baseValue">The item template of the category.</param>
    /// <returns>The item template.</returns>
    private static object CoerceItemTemplate(DependencyObject d, object baseValue)
    {
        var category = (RibbonGalleryCategory)d;
        return PropertyHelper.GetCoercedTransferPropertyValue(category, baseValue, ItemTemplateProperty, category.RibbonGallery, RibbonGallery.GalleryItemTemplateProperty);
    }

    /// <summary>Takes the item container style of the gallery unless one is set on the category.</summary>
    /// <param name="d">The category.</param>
    /// <param name="baseValue">The item container style of the category.</param>
    /// <returns>The item container style.</returns>
    private static object CoerceItemContainerStyle(DependencyObject d, object baseValue)
    {
        var category = (RibbonGalleryCategory)d;
        return PropertyHelper.GetCoercedTransferPropertyValue(category, baseValue, ItemContainerStyleProperty, category.RibbonGallery, RibbonGallery.GalleryItemStyleProperty);
    }

    /// <summary>Takes the smallest number of columns of the gallery unless one is set on the category.</summary>
    /// <param name="d">The category.</param>
    /// <param name="baseValue">The number of the category.</param>
    /// <returns>The number.</returns>
    private static object CoerceMinColumnCount(DependencyObject d, object baseValue)
    {
        var category = (RibbonGalleryCategory)d;
        return PropertyHelper.GetCoercedTransferPropertyValue(category, baseValue, MinColumnCountProperty, category.RibbonGallery, RibbonGallery.MinColumnCountProperty);
    }

    /// <summary>Takes the largest number of columns of the gallery unless one is set on the category, never fewer than the smallest number.</summary>
    /// <param name="d">The category.</param>
    /// <param name="baseValue">The number of the category.</param>
    /// <returns>The number.</returns>
    private static object CoerceMaxColumnCount(DependencyObject d, object baseValue)
    {
        var category = (RibbonGalleryCategory)d;
        var maxColumnCount = PropertyHelper.GetCoercedTransferPropertyValue(category, baseValue, MaxColumnCountProperty, category.RibbonGallery, RibbonGallery.MaxColumnCountProperty);
        return category.MinColumnCount is var min && (int)maxColumnCount < min ? min : maxColumnCount;
    }

    /// <summary>Sets the selection of an item container, or of the gallery, from the other one.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <param name="galleryItem">The container.</param>
    /// <param name="item">The item.</param>
    private static void SynchronizeSelection(RibbonGallery gallery, RibbonGalleryItem galleryItem, object item)
    {
        var selectedItem = gallery.SelectedItem;
        if (selectedItem is not null)
        {
            // The container is selected when it holds the selected item.
            if (RibbonGallery.VerifyEqual(item, selectedItem))
            {
                galleryItem.IsSelected = true;
            }

            return;
        }

        if (galleryItem.IsSelected)
        {
            // A container that is selected makes its item the selected item.
            gallery.SelectedItem = item;
            return;
        }

        var selectedValue = gallery.SelectedValue;
        if (selectedValue is null || !RibbonGallery.VerifyEqual(selectedValue, gallery.GetSelectableValueFromItem(item)))
        {
            return;
        }

        galleryItem.IsSelected = true;
    }

    /// <summary>Gets the selected and the highlighted item in line after items were removed or replaced.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <param name="oldItems">The items that are gone.</param>
    private static void SynchronizeAfterRemove(RibbonGallery gallery, IList oldItems)
    {
        var selectedItem = gallery.SelectedItem;
        var highlightedItem = gallery.HighlightedItem;
        if (selectedItem is null && highlightedItem is null)
        {
            return;
        }

        foreach (var oldItem in oldItems)
        {
            if (selectedItem is not null && RibbonGallery.VerifyEqual(selectedItem, oldItem))
            {
                gallery.ForceCoerceSelectedItem();
                return;
            }

            if (highlightedItem is not null && RibbonGallery.VerifyEqual(highlightedItem, oldItem))
            {
                gallery.ForceCoerceHighlightedItem();
                return;
            }
        }
    }

    /// <summary>Gets the selected and the highlighted item in line after the items were reset.</summary>
    /// <param name="gallery">The gallery.</param>
    private static void SynchronizeAfterReset(RibbonGallery gallery)
    {
        if (gallery.SelectedItem is not null)
        {
            gallery.ForceCoerceSelectedItem();
        }

        if (gallery.HighlightedItem is null)
        {
            return;
        }

        gallery.ForceCoerceHighlightedItem();
    }

    /// <summary>Gets the selection in line with the current item when the containers are generated.</summary>
    /// <param name="sender">The generator.</param>
    /// <param name="e">The event data.</param>
    private void OnItemContainerGeneratorStatusChanged(object sender, EventArgs e)
    {
        if (ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            return;
        }

        SynchronizeWithCurrentItem();
    }

    /// <summary>Selects the current item of the view when the gallery has no selected item.</summary>
    private void SynchronizeWithCurrentItem()
    {
        if (RibbonGallery is not { IsSynchronizedWithCurrentItemInternal: true, SelectedItem: null } || ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            return;
        }

        OnCurrentItemChanged();
    }

    /// <summary>Selects the current item of the view of the items in the gallery.</summary>
    private void OnCurrentItemChanged()
    {
        if (RibbonGallery is not { IsSelectionChangeActive: false } gallery || CollectionView is null)
        {
            return;
        }

        if (ItemContainerGenerator.ContainerFromItem(CollectionView.CurrentItem) is RibbonGalleryItem galleryItem)
        {
            // This is the quick way to select it.
            galleryItem.IsSelected = true;
            return;
        }

        // The container of the current item may not be generated, as items are generated when they are in view.
        gallery.SelectedItem = CollectionView.CurrentItem;
    }

    /// <summary>The number and the cumulated height of the items of a category, from which the delta of a line of scrolling is the average height.</summary>
    internal sealed class ItemHeightTotals
    {
        /// <summary>Gets or sets the number of items.</summary>
        internal int Count { get; set; }

        /// <summary>Gets or sets the sum of the heights of the items.</summary>
        internal double CumulativeHeight { get; set; }
    }
}
