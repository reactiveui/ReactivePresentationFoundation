// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonGallery.cs.
using System.Collections.ObjectModel;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the filtering of the categories of the gallery.</content>
public partial class RibbonGallery
{
    /// <summary>Identifies the <see cref="CanUserFilter"/> dependency property.</summary>
    public static readonly DependencyProperty CanUserFilterProperty =
        DependencyProperty.Register(nameof(CanUserFilter), typeof(bool), typeof(RibbonGallery), new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="FilterItemContainerStyle"/> dependency property.</summary>
    public static readonly DependencyProperty FilterItemContainerStyleProperty =
        DependencyProperty.Register(nameof(FilterItemContainerStyle), typeof(Style), typeof(RibbonGallery), new FrameworkPropertyMetadata(OnFilterItemContainerStyleChanged));

    /// <summary>Identifies the <see cref="AllFilterItemContainerStyle"/> dependency property.</summary>
    public static readonly DependencyProperty AllFilterItemContainerStyleProperty =
        DependencyProperty.Register(nameof(AllFilterItemContainerStyle), typeof(Style), typeof(RibbonGallery), new FrameworkPropertyMetadata(OnFilterItemContainerStyleChanged));

    /// <summary>Identifies the <see cref="FilterItemContainerStyleSelector"/> dependency property.</summary>
    public static readonly DependencyProperty FilterItemContainerStyleSelectorProperty = DependencyProperty.Register(
        nameof(FilterItemContainerStyleSelector),
        typeof(StyleSelector),
        typeof(RibbonGallery),
        new FrameworkPropertyMetadata(OnFilterItemContainerStyleSelectorChanged, OnCoerceFilterItemContainerStyleSelector));

    /// <summary>Identifies the <see cref="FilterMenuButtonStyle"/> dependency property.</summary>
    public static readonly DependencyProperty FilterMenuButtonStyleProperty =
        DependencyProperty.Register(nameof(FilterMenuButtonStyle), typeof(Style), typeof(RibbonGallery), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="FilterPaneContent"/> dependency property.</summary>
    public static readonly DependencyProperty FilterPaneContentProperty =
        DependencyProperty.Register(nameof(FilterPaneContent), typeof(object), typeof(RibbonGallery), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="FilterPaneContentTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty FilterPaneContentTemplateProperty =
        DependencyProperty.Register(nameof(FilterPaneContentTemplate), typeof(DataTemplate), typeof(RibbonGallery), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="FilterItemTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty FilterItemTemplateProperty =
        DependencyProperty.Register(nameof(FilterItemTemplate), typeof(DataTemplate), typeof(RibbonGallery), new FrameworkPropertyMetadata(OnFilterItemTemplateChanged));

    /// <summary>Identifies the <see cref="AllFilterItemTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty AllFilterItemTemplateProperty =
        DependencyProperty.Register(nameof(AllFilterItemTemplate), typeof(DataTemplate), typeof(RibbonGallery), new FrameworkPropertyMetadata(OnFilterItemTemplateChanged));

    /// <summary>Identifies the <see cref="FilterItemTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty FilterItemTemplateSelectorProperty = DependencyProperty.Register(
        nameof(FilterItemTemplateSelector),
        typeof(DataTemplateSelector),
        typeof(RibbonGallery),
        new FrameworkPropertyMetadata(OnFilterItemTemplateSelectorChanged, OnCoerceFilterItemTemplateSelector));

    /// <summary>
    /// Identifies the current filter. Its default is null, as the filter that shows all the categories is not known when the property is
    /// registered: the gallery makes it the current filter once its containers are generated.
    /// </summary>
    internal static readonly DependencyProperty CurrentFilterProperty =
        DependencyProperty.Register(nameof(CurrentFilter), typeof(object), typeof(RibbonGallery), new FrameworkPropertyMetadata(null, OnCurrentFilterChanged));

    /// <summary>Identifies the style of the filter item that shows the current filter.</summary>
    internal static readonly DependencyProperty CurrentFilterStyleProperty =
        DependencyProperty.Register("CurrentFilterStyle", typeof(Style), typeof(RibbonGallery), new FrameworkPropertyMetadata(null, null, OnCoerceCurrentFilterStyle));

    /// <summary>Identifies the template of the filter item that shows the current filter.</summary>
    internal static readonly DependencyProperty CurrentFilterTemplateProperty = DependencyProperty.Register(
        "CurrentFilterTemplate",
        typeof(DataTemplate),
        typeof(RibbonGallery),
        new FrameworkPropertyMetadata(null, OnCurrentFilterTemplateChanged, OnCoerceCurrentFilterTemplate));

    /// <summary>The filter that shows all the categories.</summary>
    private static readonly object AllFilter = RibbonStrings.GalleryAllFilter;

    /// <summary>The filters: the one for all the categories, and one for each category that has a header.</summary>
    private readonly ObservableCollection<object> _categoryFilters = [];

    /// <summary>The template part that is the filter menu button.</summary>
    private RibbonFilterMenuButton _filterMenuButton;

    /// <summary>The template part that shows the content of the filter pane.</summary>
    private ContentPresenter _filterContentPane;

    /// <summary>Gets the command that is run when the user changes the current filter.</summary>
    public static RoutedCommand FilterCommand { get; }

    /// <summary>
    /// Gets the item of the filter that shows all the categories, a localized text. A selector of the filter items can tell it from the
    /// other items by it.
    /// </summary>
    public static object AllFilterItem => AllFilter;

    /// <summary>Gets or sets a value indicating whether the user can filter the categories of the gallery.</summary>
    public bool CanUserFilter
    {
        get => (bool)GetValue(CanUserFilterProperty);
        set => SetValue(CanUserFilterProperty, value);
    }

    /// <summary>Gets or sets the style of the containers of the filter items, which are made of the headers of the categories.</summary>
    public Style FilterItemContainerStyle
    {
        get => (Style)GetValue(FilterItemContainerStyleProperty);
        set => SetValue(FilterItemContainerStyleProperty, value);
    }

    /// <summary>Gets or sets the style of the container of the filter item that shows all the categories.</summary>
    public Style AllFilterItemContainerStyle
    {
        get => (Style)GetValue(AllFilterItemContainerStyleProperty);
        set => SetValue(AllFilterItemContainerStyleProperty, value);
    }

    /// <summary>Gets or sets the selector of the style of the containers of the filter items.</summary>
    public StyleSelector FilterItemContainerStyleSelector
    {
        get => (StyleSelector)GetValue(FilterItemContainerStyleSelectorProperty);
        set => SetValue(FilterItemContainerStyleSelectorProperty, value);
    }

    /// <summary>Gets or sets the style of the filter menu button.</summary>
    public Style FilterMenuButtonStyle
    {
        get => (Style)GetValue(FilterMenuButtonStyleProperty);
        set => SetValue(FilterMenuButtonStyleProperty, value);
    }

    /// <summary>Gets or sets the content of the filter pane, which replaces the filter menu button.</summary>
    public object FilterPaneContent
    {
        get => GetValue(FilterPaneContentProperty);
        set => SetValue(FilterPaneContentProperty, value);
    }

    /// <summary>Gets or sets the template of the content of the filter pane, which replaces the filter menu button.</summary>
    public DataTemplate FilterPaneContentTemplate
    {
        get => (DataTemplate)GetValue(FilterPaneContentTemplateProperty);
        set => SetValue(FilterPaneContentTemplateProperty, value);
    }

    /// <summary>Gets or sets the template of the filter items, which are made of the headers of the categories.</summary>
    public DataTemplate FilterItemTemplate
    {
        get => (DataTemplate)GetValue(FilterItemTemplateProperty);
        set => SetValue(FilterItemTemplateProperty, value);
    }

    /// <summary>Gets or sets the template of the filter item that shows all the categories.</summary>
    public DataTemplate AllFilterItemTemplate
    {
        get => (DataTemplate)GetValue(AllFilterItemTemplateProperty);
        set => SetValue(AllFilterItemTemplateProperty, value);
    }

    /// <summary>Gets or sets the selector of the template of the filter items.</summary>
    public DataTemplateSelector FilterItemTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(FilterItemTemplateSelectorProperty);
        set => SetValue(FilterItemTemplateSelectorProperty, value);
    }

    /// <summary>Gets the presenter of the content of the filter pane.</summary>
    internal ContentPresenter FilterContentPane => _filterContentPane;

    /// <summary>Gets the filter menu button of the template.</summary>
    internal RibbonFilterMenuButton FilterMenuButton => _filterMenuButton;

    /// <summary>Gets or sets the filter that decides which categories are shown.</summary>
    private object CurrentFilter
    {
        get => GetValue(CurrentFilterProperty);
        set => SetValue(CurrentFilterProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the header template of the item that shows the current filter is bound to the template of the current filter.</summary>
    private bool FilterMenuButtonTemplateIsBound
    {
        get => _bits[(int)Bits.FilterMenuButtonTemplateIsBound];
        set => _bits[(int)Bits.FilterMenuButtonTemplateIsBound] = value;
    }

    /// <summary>
    /// Gives the header of the item that shows the current filter the current filter, unless a style gives it a header. The header of a filter item is
    /// its data context by default, but a style of the container can set it.
    /// </summary>
    internal void SetHeaderBindingForCurrentFilterItem()
    {
        if (_filterMenuButton?.CurrentFilterItem is not { } currentFilterItem)
        {
            return;
        }

        currentFilterItem.ClearValue(HeaderedItemsControl.HeaderProperty);
        if (!PropertyHelper.IsDefaultValue(currentFilterItem, HeaderedItemsControl.HeaderProperty))
        {
            return;
        }

        // No style gives the header, so it is the current filter.
        currentFilterItem.Header = CurrentFilter;
    }

    /// <summary>
    /// Binds the header template of the item that shows the current filter to the template of the current filter, when a template for the
    /// filter items is specified. Without one, no binding is made so that a setter of the style of the item for the header template is honored.
    /// </summary>
    internal void SetTemplateBindingForCurrentFilterItem()
    {
        if (_filterMenuButton?.CurrentFilterItem is not { } currentFilterItem)
        {
            return;
        }

        var templateShouldBeBound = ShouldBindCurrentFilterTemplate();
        if (templateShouldBeBound && !FilterMenuButtonTemplateIsBound)
        {
            _ = currentFilterItem.SetBinding(HeaderedItemsControl.HeaderTemplateProperty, new Binding { Source = this, Path = new(CurrentFilterTemplateProperty) });
            FilterMenuButtonTemplateIsBound = true;
        }
        else if (!templateShouldBeBound && FilterMenuButtonTemplateIsBound)
        {
            BindingOperations.ClearBinding(currentFilterItem, HeaderedItemsControl.HeaderTemplateProperty);
            FilterMenuButtonTemplateIsBound = false;
        }
    }

    /// <summary>Shows the categories of the new current filter, and hides the others.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnCurrentFilterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gallery = (RibbonGallery)d;
        var newFilter = e.NewValue;
        for (var index = 0; index < gallery.Items.Count; index++)
        {
            // A category is compared by its header, an item that is no category by itself.
            if (gallery.GetCategoryAt(index) is not { } category)
            {
                continue;
            }

            var dataToCompareAgainst = gallery.Items[index] is RibbonGalleryCategory ? category.Header : gallery.Items[index];
            category.Visibility = ReferenceEquals(newFilter, AllFilter) || ReferenceEquals(newFilter, dataToCompareAgainst) ? Visibility.Visible : Visibility.Collapsed;
        }

        gallery.CoerceValue(CurrentFilterStyleProperty);
        gallery.SetHeaderBindingForCurrentFilterItem();
        gallery.CoerceValue(CurrentFilterTemplateProperty);
    }

    /// <summary>Selects the style of the filter item that shows the current filter, with the selector of the styles of the filter items.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="baseValue">The style.</param>
    /// <returns>The style the selector selects; null when there is none.</returns>
    private static Style OnCoerceCurrentFilterStyle(DependencyObject d, object baseValue)
    {
        var gallery = (RibbonGallery)d;
        var currentFilter = gallery.CurrentFilter;
        var selector = gallery.FilterItemContainerStyleSelector;
        return currentFilter is not null && selector is not null && gallery._filterMenuButton is not null
            ? selector.SelectStyle(currentFilter, gallery._filterMenuButton.CurrentFilterItem)
            : null;
    }

    /// <summary>Selects the template of the filter item that shows the current filter, with the selector of the templates of the filter items.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="baseValue">The template.</param>
    /// <returns>The template the selector selects; null when there is none.</returns>
    private static DataTemplate OnCoerceCurrentFilterTemplate(DependencyObject d, object baseValue)
    {
        var gallery = (RibbonGallery)d;
        var currentFilter = gallery.CurrentFilter;
        var selector = gallery.FilterItemTemplateSelector;
        return currentFilter is not null && selector is not null && gallery._filterMenuButton is not null
            ? selector.SelectTemplate(currentFilter, gallery._filterMenuButton.CurrentFilterItem)
            : null;
    }

    /// <summary>Binds the template of the filter item that shows the current filter again.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnCurrentFilterTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RibbonGallery)d).SetTemplateBindingForCurrentFilterItem();

    /// <summary>Selects the styles of the filter items again.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnFilterItemContainerStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gallery = (RibbonGallery)d;
        gallery.CoerceValue(FilterItemContainerStyleSelectorProperty);
        gallery.CoerceValue(CurrentFilterStyleProperty);
        gallery.SetHeaderBindingForCurrentFilterItem();
    }

    /// <summary>Selects the style of the filter item that shows the current filter again.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnFilterItemContainerStyleSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gallery = (RibbonGallery)d;
        gallery.CoerceValue(CurrentFilterStyleProperty);
        gallery.SetHeaderBindingForCurrentFilterItem();
    }

    /// <summary>
    /// Replaces the selector of the styles with one that honors the styles of the filter items: a style that is specified is not
    /// affected by the selector the user set, and the style of the filter item for all the categories is separate from the others.
    /// </summary>
    /// <param name="d">The gallery.</param>
    /// <param name="baseValue">The selector.</param>
    /// <returns>The selector, or the one that honors the styles.</returns>
    private static object OnCoerceFilterItemContainerStyleSelector(DependencyObject d, object baseValue)
    {
        var gallery = (RibbonGallery)d;
        return baseValue is null || gallery.FilterItemContainerStyle is not null || gallery.AllFilterItemContainerStyle is not null
            ? new RibbonGalleryDefaultFilterItemContainerStyleSelector(gallery)
            : baseValue;
    }

    /// <summary>Selects the templates of the filter items again.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnFilterItemTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gallery = (RibbonGallery)d;
        gallery.CoerceValue(FilterItemTemplateSelectorProperty);
        gallery.CoerceValue(CurrentFilterTemplateProperty);
    }

    /// <summary>Selects the template of the filter item that shows the current filter again.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnFilterItemTemplateSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RibbonGallery)d).CoerceValue(CurrentFilterTemplateProperty);

    /// <summary>
    /// Replaces the selector of the templates with one that honors the templates of the filter items: a template that is specified is not
    /// affected by the selector the user set, and the template of the filter item for all the categories is separate from the others.
    /// </summary>
    /// <param name="d">The gallery.</param>
    /// <param name="baseValue">The selector.</param>
    /// <returns>The selector, or the one that honors the templates.</returns>
    private static object OnCoerceFilterItemTemplateSelector(DependencyObject d, object baseValue)
    {
        var gallery = (RibbonGallery)d;
        return baseValue is null || gallery.FilterItemTemplate is not null || gallery.AllFilterItemTemplate is not null
            ? new RibbonGalleryDefaultFilterItemTemplateSelector(gallery)
            : baseValue;
    }

    /// <summary>Runs the filter command only for a gallery that filters automatically: with the filter menu button and without a filter pane.</summary>
    /// <param name="sender">The gallery.</param>
    /// <param name="args">The event data.</param>
    private static void FilterCanExecute(object sender, CanExecuteRoutedEventArgs args)
    {
        if (sender is not RibbonGallery { CanUserFilter: true, _filterMenuButton: not null, FilterPaneContent: null, FilterPaneContentTemplate: null })
        {
            return;
        }

        args.CanExecute = true;
    }

    /// <summary>Makes the parameter of the command the current filter.</summary>
    /// <param name="sender">The gallery.</param>
    /// <param name="args">The event data.</param>
    private static void FilterExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        ((RibbonGallery)sender).CurrentFilter = args.Parameter;
        args.Handled = true;
    }

    /// <summary>Takes the filter menu button and the filter pane from the template.</summary>
    private void ApplyFilterTemplateParts()
    {
        // The handler of the old button goes.
        if (_filterMenuButton is not null)
        {
            _filterMenuButton.ItemContainerGenerator.StatusChanged -= OnFilterButtonItemContainerGeneratorStatusChanged;
        }

        _filterMenuButton = Template?.FindName(FilterMenuButtonTemplatePartName, this) as RibbonFilterMenuButton;
        _filterContentPane = GetTemplateChild(FilterContentPaneTemplatePartName) as ContentPresenter;
        if (_filterMenuButton is not { } button)
        {
            return;
        }

        button.ItemContainerGenerator.StatusChanged += OnFilterButtonItemContainerGeneratorStatusChanged;
        _ = button.SetBinding(ItemsSourceProperty, new Binding { Source = _categoryFilters });
    }

    /// <summary>Tells whether the template of the current filter has to be bound to the item that shows it.</summary>
    /// <returns>True when a template is specified for the filter items.</returns>
    private bool ShouldBindCurrentFilterTemplate()
    {
        // A selector other than the default one that is used with a template is the one the user set, and the item gets the template it selects.
        if (FilterItemTemplateSelector is not RibbonGalleryDefaultFilterItemTemplateSelector)
        {
            return true;
        }

        return ReferenceEquals(CurrentFilter, AllFilterItem) ? AllFilterItemTemplate is not null : FilterItemTemplate is not null;
    }

    /// <summary>Gets the category an item of the gallery is shown in: the item itself, or the container generated for it.</summary>
    /// <param name="index">The index of the item.</param>
    /// <returns>The category; null when there is none.</returns>
    private RibbonGalleryCategory GetCategoryAt(int index) => Items[index] as RibbonGalleryCategory ?? ItemContainerGenerator.ContainerFromIndex(index) as RibbonGalleryCategory;

    /// <summary>Makes the filter for all the categories the current one and one filter for each category that has a header.</summary>
    private void RepopulateCategoryFilters()
    {
        _categoryFilters.Clear();
        _categoryFilters.Add(AllFilter);
        for (var index = 0; index < Items.Count; index++)
        {
            // The filter of a category is its header; for an item that is no category, it is the item. Categories without a header have no filter.
            if (GetCategoryAt(index) is not { Header: not null } category)
            {
                continue;
            }

            _categoryFilters.Add(Items[index] is RibbonGalleryCategory ? category.Header : Items[index]);
        }

        CurrentFilter = AllFilter;
    }

    /// <summary>Binds the check mark and the command of each filter item once the containers of the menu are generated.</summary>
    /// <param name="sender">The generator.</param>
    /// <param name="e">The event data.</param>
    private void OnFilterButtonItemContainerGeneratorStatusChanged(object sender, EventArgs e)
    {
        var generator = _filterMenuButton.ItemContainerGenerator;
        if (generator.Status != GeneratorStatus.ContainersGenerated)
        {
            return;
        }

        foreach (var filter in _categoryFilters)
        {
            if (generator.ContainerFromItem(filter) is not RibbonMenuItem filterItem)
            {
                continue;
            }

            // A filter item is checked when it is the current filter.
            var isCheckedBinding = new MultiBinding { Converter = new ReferentialEqualityConverter() };
            isCheckedBinding.Bindings.Add(new Binding("CurrentFilter") { Source = this });
            isCheckedBinding.Bindings.Add(new Binding("DataContext") { Source = filterItem });
            _ = filterItem.SetBinding(MenuItem.IsCheckedProperty, isCheckedBinding);
            filterItem.Command = FilterCommand;
            _ = filterItem.SetBinding(MenuItem.CommandParameterProperty, new Binding("DataContext") { RelativeSource = new(RelativeSourceMode.Self) });
        }
    }

    /// <summary>Selects the style of a filter item: the style the gallery has for it, otherwise the one of the base selector.</summary>
    /// <param name="gallery">The gallery.</param>
    private sealed class RibbonGalleryDefaultFilterItemContainerStyleSelector(RibbonGallery gallery) : StyleSelector
    {
        /// <summary>Selects the style of a filter item.</summary>
        /// <param name="item">The filter.</param>
        /// <param name="container">The container.</param>
        /// <returns>The style of the filter item for all the categories, or the one of the filter items, when the gallery has it; else the default style.</returns>
        public override Style SelectStyle(object item, DependencyObject container)
        {
            var style = ReferenceEquals(item, AllFilter) ? gallery.AllFilterItemContainerStyle : gallery.FilterItemContainerStyle;
            return style ?? base.SelectStyle(item, container);
        }
    }

    /// <summary>Selects the template of a filter item: the template the gallery has for it, otherwise the one of the base selector.</summary>
    /// <param name="gallery">The gallery.</param>
    private sealed class RibbonGalleryDefaultFilterItemTemplateSelector(RibbonGallery gallery) : DataTemplateSelector
    {
        /// <summary>Selects the template of a filter item.</summary>
        /// <param name="item">The filter.</param>
        /// <param name="container">The container.</param>
        /// <returns>The template of the filter item for all the categories, or the one of the filter items, when the gallery has it; else the default template.</returns>
        public override DataTemplate SelectTemplate(object item, DependencyObject container)
        {
            var template = ReferenceEquals(item, AllFilter) ? gallery.AllFilterItemTemplate : gallery.FilterItemTemplate;
            return template ?? base.SelectTemplate(item, container);
        }
    }
}
