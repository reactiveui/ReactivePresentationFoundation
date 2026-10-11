// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonGallery.cs.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Windows.Controls;
using Microsoft.Windows.Input;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>A gallery of the ribbon: categories of items that are laid out in columns of one width, of which one can be selected and one is highlighted.</summary>
[StyleTypedProperty(Property = nameof(AllFilterItemContainerStyle), StyleTargetType = typeof(RibbonMenuItem))]
[StyleTypedProperty(Property = nameof(FilterItemContainerStyle), StyleTargetType = typeof(RibbonMenuItem))]
[StyleTypedProperty(Property = nameof(GalleryItemStyle), StyleTargetType = typeof(RibbonGalleryItem))]
[StyleTypedProperty(Property = nameof(ItemContainerStyle), StyleTargetType = typeof(RibbonGalleryCategory))]
[TemplatePart(Name = ItemsHostName, Type = typeof(ItemsPresenter))]
[TemplatePart(Name = FilterMenuButtonTemplatePartName, Type = typeof(RibbonMenuButton))]
[TemplatePart(Name = ScrollViewerTemplatePartName, Type = typeof(ScrollViewer))]
[TemplatePart(Name = FilterContentPaneTemplatePartName, Type = typeof(ContentPresenter))]
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public partial class RibbonGallery : ItemsControl, IWeakEventListener, IPreviewCommandSource
{
    /// <summary>Identifies the <see cref="MinColumnCount"/> dependency property, which the categories take unless they set one of their own.</summary>
    public static readonly DependencyProperty MinColumnCountProperty = DependencyProperty.Register(
        nameof(MinColumnCount),
        typeof(int),
        typeof(RibbonGallery),
        new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutPropertyChange),
        IsMinMaxColumnCountValid);

    /// <summary>Identifies the <see cref="MaxColumnCount"/> dependency property, which the categories take unless they set one of their own.</summary>
    public static readonly DependencyProperty MaxColumnCountProperty = DependencyProperty.Register(
        nameof(MaxColumnCount),
        typeof(int),
        typeof(RibbonGallery),
        new FrameworkPropertyMetadata(int.MaxValue, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutPropertyChange, CoerceMaxColumnCount),
        IsMinMaxColumnCountValid);

    /// <summary>Identifies the <see cref="ColumnsStretchToFill"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnsStretchToFillProperty =
        DependencyProperty.Register(nameof(ColumnsStretchToFill), typeof(bool), typeof(RibbonGallery), new FrameworkPropertyMetadata(false, OnLayoutPropertyChange));

    /// <summary>Identifies the <see cref="IsSharedColumnSizeScope"/> dependency property.</summary>
    public static readonly DependencyProperty IsSharedColumnSizeScopeProperty = DependencyProperty.Register(
        nameof(IsSharedColumnSizeScope),
        typeof(bool),
        typeof(RibbonGallery),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutPropertyChange));

    /// <summary>Identifies the <see cref="CategoryTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty CategoryTemplateProperty =
        DependencyProperty.Register(nameof(CategoryTemplate), typeof(DataTemplate), typeof(RibbonGallery), new FrameworkPropertyMetadata(null, OnCategoryTemplateChanged));

    /// <summary>Identifies the <see cref="CategoryStyle"/> dependency property.</summary>
    public static readonly DependencyProperty CategoryStyleProperty =
        DependencyProperty.Register(nameof(CategoryStyle), typeof(Style), typeof(RibbonGallery), new FrameworkPropertyMetadata(null, OnCategoryStyleChanged));

    /// <summary>Identifies the <see cref="GalleryItemTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty GalleryItemTemplateProperty = DependencyProperty.Register(
        nameof(GalleryItemTemplate),
        typeof(DataTemplate),
        typeof(RibbonGallery),
        new FrameworkPropertyMetadata(null, OnNotifyGalleryItemTemplateOrStylePropertyChanged));

    /// <summary>Identifies the <see cref="GalleryItemStyle"/> dependency property.</summary>
    public static readonly DependencyProperty GalleryItemStyleProperty =
        DependencyProperty.Register(nameof(GalleryItemStyle), typeof(Style), typeof(RibbonGallery), new FrameworkPropertyMetadata(null, OnNotifyGalleryItemTemplateOrStylePropertyChanged));

    /// <summary>Identifies the <see cref="SmallImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty SmallImageSourceProperty = RibbonControlService.SmallImageSourceProperty.AddOwner(typeof(RibbonGallery));

    /// <summary>Identifies the <see cref="ToolTipTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty =
        RibbonControlService.ToolTipTitleProperty.AddOwner(typeof(RibbonGallery), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty =
        RibbonControlService.ToolTipDescriptionProperty.AddOwner(typeof(RibbonGallery), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty =
        RibbonControlService.ToolTipImageSourceProperty.AddOwner(typeof(RibbonGallery), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty =
        RibbonControlService.ToolTipFooterTitleProperty.AddOwner(typeof(RibbonGallery), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
        RibbonControlService.ToolTipFooterDescriptionProperty.AddOwner(typeof(RibbonGallery), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        RibbonControlService.ToolTipFooterImageSourceProperty.AddOwner(typeof(RibbonGallery), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonGallery));

    /// <summary>Identifies the <see cref="QuickAccessToolBarId"/> dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarIdProperty = RibbonControlService.QuickAccessToolBarIdProperty.AddOwner(typeof(RibbonGallery));

    /// <summary>Identifies the <see cref="CanAddToQuickAccessToolBarDirectly"/> dependency property.</summary>
    public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty =
        RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty.AddOwner(typeof(RibbonGallery), new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the width of the widest item of the categories that share the width of the columns with the gallery.</summary>
    internal static readonly DependencyProperty MaxColumnWidthProperty =
        DependencyProperty.Register(nameof(MaxColumnWidth), typeof(double), typeof(RibbonGallery), new FrameworkPropertyMetadata(0.0, OnLayoutPropertyChange));

    /// <summary>The name of the template part that shows the categories.</summary>
    private const string ItemsHostName = "ItemsPresenter";

    /// <summary>The name of the template part that is the filter menu button.</summary>
    private const string FilterMenuButtonTemplatePartName = "PART_FilterMenuButton";

    /// <summary>The name of the template part that shows the content of the filter pane.</summary>
    private const string FilterContentPaneTemplatePartName = "PART_FilterContentPane";

    /// <summary>The name of the template part that scrolls the categories.</summary>
    private const string ScrollViewerTemplatePartName = "PART_ScrollViewer";

    /// <summary>The flags of the gallery that are set when it is created.</summary>
    private const int InitialBits = (int)Bits.CanExecute | (int)Bits.ShouldExecuteCommand | (int)Bits.ShouldGalleryItemsAcquireFocus;

    /// <summary>The containers that are selected: the one of the selected item, and others when the gallery holds the item more than once.</summary>
    private readonly Collection<RibbonGalleryItem> _selectedContainers = [];

    /// <summary>The flags of the gallery.</summary>
    private BitVector32 _bits = new(InitialBits);

    /// <summary>The item container that is highlighted.</summary>
    private RibbonGalleryItem _highlightedContainer;

    /// <summary>The template part that scrolls the categories.</summary>
    private ScrollViewer _scrollViewer;

    /// <summary>Initializes static members of the <see cref="RibbonGallery"/> class.</summary>
    static RibbonGallery()
    {
        HighlightedItemProperty = HighlightedItemPropertyKey.DependencyProperty;
        var ownerType = typeof(RibbonGallery);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        ItemContainerStyleProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, OnCoerceItemContainerStyle));
        ItemTemplateProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, OnCoerceItemTemplate));
        EventManager.RegisterClassHandler(ownerType, MouseMoveEvent, new MouseEventHandler(OnMouseMove), true);
        ToolTipProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, RibbonHelper.CoerceRibbonToolTip));
        ToolTipService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        ContextMenuProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(RibbonHelper.OnContextMenuChanged, RibbonHelper.OnCoerceContextMenu));
        ContextMenuService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        ScrollViewer.VerticalScrollBarVisibilityProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null));
        EventManager.RegisterClassHandler(ownerType, RibbonControlService.DismissPopupEvent, new RibbonDismissPopupEventHandler(OnDismissPopupThunk));
        FilterCommand = new("Filter", ownerType);
        CommandManager.RegisterClassCommandBinding(ownerType, new(FilterCommand, FilterExecuted, FilterCanExecute));
        EventManager.RegisterClassHandler(ownerType, LoadedEvent, new RoutedEventHandler(OnLoaded));
        EventManager.RegisterClassHandler(ownerType, UnloadedEvent, new RoutedEventHandler(OnUnloaded));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Initializes a new instance of the <see cref="RibbonGallery"/> class.</summary>
    public RibbonGallery()
    {
        ItemContainerGenerator.StatusChanged += OnItemContainerGeneratorStatusChanged;

        // The selectors are replaced by the ones that honor the templates and styles of the filter items.
        CoerceValue(FilterItemTemplateSelectorProperty);
        CoerceValue(FilterItemContainerStyleSelectorProperty);
    }

    /// <summary>The flags of the gallery.</summary>
    private enum Bits
    {
        /// <summary>A change of the selection is being made, which the changes it causes must not start again.</summary>
        IsSelectionChangeActive = 0x1,

        /// <summary>A change of the highlight is being made.</summary>
        IsHighlightChangeActive = 0x2,

        /// <summary>The selected item is coerced even when it did not change.</summary>
        ShouldForceCoerceSelectedItem = 0x4,

        /// <summary>The selected value is coerced even when it did not change.</summary>
        ShouldForceCoerceSelectedValue = 0x8,

        /// <summary>The highlighted item is coerced even when it did not change.</summary>
        ShouldForceCoerceHighlightedItem = 0x10,

        /// <summary>The selected item follows the current item of the collection view.</summary>
        IsSynchronizedWithCurrentItemInternal = 0x20,

        /// <summary>The command can run.</summary>
        CanExecute = 0x40,

        /// <summary>The commands run, which they do not while a combo box changes the selection and the highlight for a moment.</summary>
        ShouldExecuteCommand = 0x80,

        /// <summary>The items take the focus when they are highlighted, which those of a combo box do not.</summary>
        ShouldGalleryItemsAcquireFocus = 0x100,

        /// <summary>The highlight is changed by the mouse.</summary>
        HighlightChangedViaMouse = 0x200,

        /// <summary>The header template of the filter item that shows the current filter is bound to the template of the current filter.</summary>
        FilterMenuButtonTemplateIsBound = 0x400,
    }

    /// <summary>Gets or sets the smallest number of columns of the categories that do not set one of their own.</summary>
    public int MinColumnCount
    {
        get => (int)GetValue(MinColumnCountProperty);
        set => SetValue(MinColumnCountProperty, value);
    }

    /// <summary>Gets or sets the largest number of columns of the categories that do not set one of their own.</summary>
    public int MaxColumnCount
    {
        get => (int)GetValue(MaxColumnCountProperty);
        set => SetValue(MaxColumnCountProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the columns are stretched to take all of the width; this is used only while the gallery is the scope of the column size.</summary>
    public bool ColumnsStretchToFill
    {
        get => (bool)GetValue(ColumnsStretchToFillProperty);
        set => SetValue(ColumnsStretchToFillProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the gallery is a scope for the width of the columns of its categories. When the gallery and a category are both
    /// a scope, or neither is, the scope is the gallery; the gallery is one by default and a category is not.
    /// </summary>
    public bool IsSharedColumnSizeScope
    {
        get => (bool)GetValue(IsSharedColumnSizeScopeProperty);
        set => SetValue(IsSharedColumnSizeScopeProperty, value);
    }

    /// <summary>Gets or sets the template of the categories; it takes the place of the item template.</summary>
    public DataTemplate CategoryTemplate
    {
        get => (DataTemplate)GetValue(CategoryTemplateProperty);
        set => SetValue(CategoryTemplateProperty, value);
    }

    /// <summary>Gets or sets the style of the categories; it takes the place of the item container style.</summary>
    public Style CategoryStyle
    {
        get => (Style)GetValue(CategoryStyleProperty);
        set => SetValue(CategoryStyleProperty, value);
    }

    /// <summary>Gets or sets the template of the items of the categories.</summary>
    public DataTemplate GalleryItemTemplate
    {
        get => (DataTemplate)GetValue(GalleryItemTemplateProperty);
        set => SetValue(GalleryItemTemplateProperty, value);
    }

    /// <summary>Gets or sets the style of the items of the categories.</summary>
    public Style GalleryItemStyle
    {
        get => (Style)GetValue(GalleryItemStyleProperty);
        set => SetValue(GalleryItemStyleProperty, value);
    }

    /// <summary>Gets or sets the image of the gallery, normally 16 by 16.</summary>
    public ImageSource SmallImageSource
    {
        get => RibbonControlService.GetSmallImageSource(this);
        set => RibbonControlService.SetSmallImageSource(this, value);
    }

    /// <summary>Gets or sets the title of the tooltip.</summary>
    public string ToolTipTitle
    {
        get => RibbonControlService.GetToolTipTitle(this);
        set => RibbonControlService.SetToolTipTitle(this, value);
    }

    /// <summary>Gets or sets the description in the tooltip.</summary>
    public string ToolTipDescription
    {
        get => RibbonControlService.GetToolTipDescription(this);
        set => RibbonControlService.SetToolTipDescription(this, value);
    }

    /// <summary>Gets or sets the image in the tooltip.</summary>
    public ImageSource ToolTipImageSource
    {
        get => RibbonControlService.GetToolTipImageSource(this);
        set => RibbonControlService.SetToolTipImageSource(this, value);
    }

    /// <summary>Gets or sets the title of the footer of the tooltip.</summary>
    public string ToolTipFooterTitle
    {
        get => RibbonControlService.GetToolTipFooterTitle(this);
        set => RibbonControlService.SetToolTipFooterTitle(this, value);
    }

    /// <summary>Gets or sets the description in the footer of the tooltip.</summary>
    public string ToolTipFooterDescription
    {
        get => RibbonControlService.GetToolTipFooterDescription(this);
        set => RibbonControlService.SetToolTipFooterDescription(this, value);
    }

    /// <summary>Gets or sets the image in the footer of the tooltip.</summary>
    public ImageSource ToolTipFooterImageSource
    {
        get => RibbonControlService.GetToolTipFooterImageSource(this);
        set => RibbonControlService.SetToolTipFooterImageSource(this, value);
    }

    /// <summary>Gets the ribbon the gallery belongs to, which holds the brushes of its states.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets or sets what identifies the gallery in the quick access toolbar.</summary>
    public object QuickAccessToolBarId
    {
        get => RibbonControlService.GetQuickAccessToolBarId(this);
        set => RibbonControlService.SetQuickAccessToolBarId(this, value);
    }

    /// <summary>Gets or sets a value indicating whether the user can add the gallery to the quick access toolbar from its context menu.</summary>
    public bool CanAddToQuickAccessToolBarDirectly
    {
        get => RibbonControlService.GetCanAddToQuickAccessToolBarDirectly(this);
        set => RibbonControlService.SetCanAddToQuickAccessToolBarDirectly(this, value);
    }

    /// <summary>Gets or sets the width of the widest item of the categories that share the width of the columns with the gallery.</summary>
    internal double MaxColumnWidth
    {
        get => (double)GetValue(MaxColumnWidthProperty);
        set => SetValue(MaxColumnWidthProperty, value);
    }

    /// <summary>Gets or sets the width the columns of the categories that share the width are arranged with, which is such that the columns take the width that is left.</summary>
    internal double ArrangeWidth { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="ArrangeWidth"/> is valid: it is not once <see cref="MaxColumnWidth"/> changed.</summary>
    internal bool IsArrangeWidthValid { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="MaxColumnWidth"/> is valid: it is not once the items changed.</summary>
    internal bool IsMaxColumnWidthValid { get; set; }

    /// <summary>Gets or sets the panel that shows the categories, which it registers itself as.</summary>
    internal Panel ItemsHostSite { get; set; }

    /// <summary>Gets the scroll viewer of the template.</summary>
    internal ScrollViewer ScrollViewer => _scrollViewer;

    /// <summary>Gets or sets a value indicating whether items take the focus when highlighted; those of a gallery in a combo box do not.</summary>
    internal bool ShouldGalleryItemsAcquireFocus
    {
        get => _bits[(int)Bits.ShouldGalleryItemsAcquireFocus];
        set => _bits[(int)Bits.ShouldGalleryItemsAcquireFocus] = value;
    }

    /// <summary>Gets or sets a value indicating whether the highlight is being changed by the mouse.</summary>
    internal bool HasHighlightChangedViaMouse
    {
        get => _bits[(int)Bits.HighlightChangedViaMouse];
        set => _bits[(int)Bits.HighlightChangedViaMouse] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the commands run when the selection and the highlight change. A combo box changes the selected
    /// and the highlighted item of its gallery for a moment at times, which must not run the commands.
    /// </summary>
    internal bool ShouldExecuteCommand
    {
        get => _bits[(int)Bits.ShouldExecuteCommand];
        set => _bits[(int)Bits.ShouldExecuteCommand] = value;
    }

    /// <summary>Takes the template parts: the filter menu button, the filter pane and the scroll viewer.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        ApplyFilterTemplateParts();
        _scrollViewer = GetTemplateChild(ScrollViewerTemplatePartName) as ScrollViewer;

        // Coercing gives the gallery its default context menu when none was set.
        PropertyHelper.TransferProperty(this, ContextMenuProperty);
        PropertyHelper.TransferProperty(this, RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty);
    }

    /// <summary>Scrolls an item into view; this does not work with virtualization.</summary>
    /// <param name="item">The item.</param>
    public void ScrollIntoView(object item)
    {
        if (item is null)
        {
            return;
        }

        // The selected and the highlighted item have their container at hand.
        if (VerifyEqual(item, SelectedItem) && _selectedContainers.Count > 0)
        {
            _selectedContainers[0].BringIntoView();
        }
        else if (VerifyEqual(item, HighlightedItem) && _highlightedContainer is not null)
        {
            _highlightedContainer.BringIntoView();
        }
        else if (ContainsItem(item, true, out _, out var galleryItem) && galleryItem is not null)
        {
            // Any other item needs its container found.
            galleryItem.BringIntoView();
        }
    }

    /// <summary>Lays out the categories again, as one of the properties that the layout of all categories depends on changed.</summary>
    internal void InvalidateMeasureOnAllCategoriesPanel()
    {
        if (Items is null)
        {
            return;
        }

        for (var index = 0; index < Items.Count; index++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(index) is RibbonGalleryCategory { ItemsHostSite: { } itemsHostSite })
            {
                TreeHelper.InvalidateMeasureForVisualAncestorPath<RibbonGallery>(itemsHostSite, false);
            }
        }
    }

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is RibbonGalleryCategory;

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new RibbonGalleryCategory();

    /// <summary>Gives a category its gallery and the selection of the gallery, and takes the item properties of the gallery back from it.</summary>
    /// <param name="element">The category.</param>
    /// <param name="item">The item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        var category = (RibbonGalleryCategory)element;
        category.RibbonGallery = this;
        if (SelectedValue is not null && SelectedItem is null)
        {
            // The selected item follows the selected value.
            ForceCoerceSelectedValue();
        }

        if (HasItems)
        {
            SelectContainersOfSelectedItem(category);
        }

        // The category takes these from the gallery when it is prepared, which is wrong as its items are no categories.
        var saved = RibbonHelper.CaptureItemProperties(category);
        base.PrepareContainerForItemOverride(element, item);
        RibbonHelper.RestoreItemPropertiesTakenFromParent(category, this, saved);
    }

    /// <summary>Clears the selection and the highlight of the items of a category that is detached.</summary>
    /// <param name="element">The category.</param>
    /// <param name="item">The item.</param>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        var category = (RibbonGalleryCategory)element;
        for (var index = 0; index < category.Items.Count; index++)
        {
            if (category.ItemContainerGenerator.ContainerFromIndex(index) is not RibbonGalleryItem galleryItem)
            {
                continue;
            }

            // The properties of the container are not changed but the gallery is told, as the generator has detached the container
            // already and could not tell the item of the container when the properties change.
            var dataItem = category.Items[index];
            if (galleryItem.IsHighlighted)
            {
                galleryItem.RibbonGallery.ChangeHighlight(dataItem, galleryItem, false);
            }

            if (galleryItem.IsSelected)
            {
                galleryItem.RibbonGallery.ChangeSelection(dataItem, galleryItem, false);
            }
        }

        category.RibbonGallery = null;
        base.ClearContainerForItemOverride(element, item);
    }

    /// <summary>Keeps the selected and the highlighted item in line with the items.</summary>
    /// <param name="e">The change of the items.</param>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        if (e.Action is not (NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Reset or NotifyCollectionChangedAction.Replace))
        {
            return;
        }

        if (SelectedItem is not null)
        {
            ForceCoerceSelectedItem();
        }

        if (HighlightedItem is null)
        {
            return;
        }

        ForceCoerceHighlightedItem();
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonGalleryAutomationPeer(this);

    /// <summary>Tells the layout that the gallery depends on that a property of the layout changed.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnLayoutPropertyChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gallery = (RibbonGallery)d;
        gallery.IsArrangeWidthValid = false;
        gallery.InvalidateMeasureOnAllCategoriesPanel();
    }

    /// <summary>Keeps the largest number of columns from being smaller than the smallest.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="baseValue">The number.</param>
    /// <returns>The number, or the smallest number.</returns>
    private static object CoerceMaxColumnCount(DependencyObject d, object baseValue) => ((RibbonGallery)d).MinColumnCount is var min && min > (int)baseValue ? min : baseValue;

    /// <summary>Checks a number of columns.</summary>
    /// <param name="value">The number.</param>
    /// <returns>True when the number is above zero.</returns>
    private static bool IsMinMaxColumnCountValid(object value) => (int)value > 0;

    /// <summary>Makes the category template the item template, whenever one is set.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnCategoryTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => d.CoerceValue(ItemTemplateProperty);

    /// <summary>Takes the category template for the item template when one is set, which is what the gallery asks for.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="baseValue">The item template.</param>
    /// <returns>The category template, or the item template when there is none.</returns>
    private static object OnCoerceItemTemplate(DependencyObject d, object baseValue) =>
        PropertyHelper.IsDefaultValue(d, CategoryTemplateProperty) ? baseValue : d.GetValue(CategoryTemplateProperty);

    /// <summary>Makes the category style the item container style, whenever one is set.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnCategoryStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => d.CoerceValue(ItemContainerStyleProperty);

    /// <summary>Takes the category style for the item container style when one is set, which is what the gallery asks for.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="baseValue">The item container style.</param>
    /// <returns>The category style, or the item container style when there is none.</returns>
    private static object OnCoerceItemContainerStyle(DependencyObject d, object baseValue) =>
        PropertyHelper.IsDefaultValue(d, CategoryStyleProperty) ? baseValue : d.GetValue(CategoryStyleProperty);

    /// <summary>Tells the categories that the template or the style of the items changed.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnNotifyGalleryItemTemplateOrStylePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gallery = (RibbonGallery)d;
        for (var index = 0; index < gallery.Items.Count; index++)
        {
            (gallery.ItemContainerGenerator.ContainerFromIndex(index) as RibbonGalleryCategory)?.NotifyPropertyChanged(e);
        }
    }

    /// <summary>Scrolls the selected item into view when the gallery is loaded, as it is when its drop down opens.</summary>
    /// <param name="sender">The gallery.</param>
    /// <param name="e">The event data.</param>
    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        var gallery = (RibbonGallery)sender;
        gallery.ScrollIntoView(gallery.SelectedItem);
    }

    /// <summary>Invalidates the calculations of the layout when the gallery is unloaded, so that they are made again when the drop down opens.</summary>
    /// <param name="sender">The gallery.</param>
    /// <param name="e">The event data.</param>
    private static void OnUnloaded(object sender, RoutedEventArgs e)
    {
        // These can be wrong after items were removed from the menu that holds the gallery, which changes the constraint.
        var gallery = (RibbonGallery)sender;
        gallery.IsArrangeWidthValid = false;
        gallery.IsMaxColumnWidthValid = false;
    }

    /// <summary>Gets the containers of a category that hold the selected item selected, or the item of a selected container the selected item.</summary>
    /// <param name="category">The category.</param>
    private void SelectContainersOfSelectedItem(RibbonGalleryCategory category)
    {
        var selectedItem = SelectedItem;
        for (var index = 0; index < category.Items.Count; index++)
        {
            if (category.ItemContainerGenerator.ContainerFromIndex(index) is not RibbonGalleryItem galleryItem)
            {
                continue;
            }

            if (selectedItem is not null)
            {
                if (VerifyEqual(selectedItem, category.Items[index]))
                {
                    galleryItem.IsSelected = true;
                }
            }
            else if (galleryItem.IsSelected)
            {
                SetCurrentValue(SelectedItemProperty, category.Items[index]);
            }
        }
    }

    /// <summary>Takes the categories into the filters when the containers are generated, and gets the selection in line with the current item.</summary>
    /// <param name="sender">The generator.</param>
    /// <param name="e">The event data.</param>
    private void OnItemContainerGeneratorStatusChanged(object sender, EventArgs e)
    {
        if (ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            return;
        }

        RepopulateCategoryFilters();
        SynchronizeWithCurrentItem();
    }
}
