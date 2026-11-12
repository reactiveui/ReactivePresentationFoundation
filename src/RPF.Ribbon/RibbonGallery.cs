// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Windows.Input;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon gallery.</summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonGallery : ItemsControl, IPreviewCommandSource, IWeakEventListener
{
    /// <summary>Identifies the all filter item container style dependency property.</summary>
    public static readonly DependencyProperty AllFilterItemContainerStyleProperty =
        DependencyProperty.Register(nameof(AllFilterItemContainerStyle), typeof(Style), typeof(RibbonGallery));

    /// <summary>Identifies the all filter item template dependency property.</summary>
    public static readonly DependencyProperty AllFilterItemTemplateProperty =
        DependencyProperty.Register(nameof(AllFilterItemTemplate), typeof(DataTemplate), typeof(RibbonGallery));

    /// <summary>Identifies the can add to quick access tool bar directly dependency property.</summary>
    public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty =
        DependencyProperty.Register(nameof(CanAddToQuickAccessToolBarDirectly), typeof(bool), typeof(RibbonGallery));

    /// <summary>Identifies the can user filter dependency property.</summary>
    public static readonly DependencyProperty CanUserFilterProperty = DependencyProperty.Register(nameof(CanUserFilter), typeof(bool), typeof(RibbonGallery));

    /// <summary>Identifies the category style dependency property.</summary>
    public static readonly DependencyProperty CategoryStyleProperty = DependencyProperty.Register(nameof(CategoryStyle), typeof(Style), typeof(RibbonGallery));

    /// <summary>Identifies the category template dependency property.</summary>
    public static readonly DependencyProperty CategoryTemplateProperty = DependencyProperty.Register(nameof(CategoryTemplate), typeof(DataTemplate), typeof(RibbonGallery));

    /// <summary>Identifies the columns stretch to fill dependency property.</summary>
    public static readonly DependencyProperty ColumnsStretchToFillProperty = DependencyProperty.Register(nameof(ColumnsStretchToFill), typeof(bool), typeof(RibbonGallery));

    /// <summary>Identifies the command parameter dependency property.</summary>
    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(RibbonGallery));

    /// <summary>Identifies the command dependency property.</summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(RibbonGallery));

    /// <summary>Identifies the command target dependency property.</summary>
    public static readonly DependencyProperty CommandTargetProperty = DependencyProperty.Register(nameof(CommandTarget), typeof(IInputElement), typeof(RibbonGallery));

    /// <summary>Identifies the filter item container style dependency property.</summary>
    public static readonly DependencyProperty FilterItemContainerStyleProperty =
        DependencyProperty.Register(nameof(FilterItemContainerStyle), typeof(Style), typeof(RibbonGallery));

    /// <summary>Identifies the filter item container style selector dependency property.</summary>
    public static readonly DependencyProperty FilterItemContainerStyleSelectorProperty =
        DependencyProperty.Register(nameof(FilterItemContainerStyleSelector), typeof(StyleSelector), typeof(RibbonGallery));

    /// <summary>Identifies the filter item template dependency property.</summary>
    public static readonly DependencyProperty FilterItemTemplateProperty = DependencyProperty.Register(nameof(FilterItemTemplate), typeof(DataTemplate), typeof(RibbonGallery));

    /// <summary>Identifies the filter item template selector dependency property.</summary>
    public static readonly DependencyProperty FilterItemTemplateSelectorProperty =
        DependencyProperty.Register(nameof(FilterItemTemplateSelector), typeof(DataTemplateSelector), typeof(RibbonGallery));

    /// <summary>Identifies the filter menu button style dependency property.</summary>
    public static readonly DependencyProperty FilterMenuButtonStyleProperty = DependencyProperty.Register(nameof(FilterMenuButtonStyle), typeof(Style), typeof(RibbonGallery));

    /// <summary>Identifies the filter pane content dependency property.</summary>
    public static readonly DependencyProperty FilterPaneContentProperty = DependencyProperty.Register(nameof(FilterPaneContent), typeof(object), typeof(RibbonGallery));

    /// <summary>Identifies the filter pane content template dependency property.</summary>
    public static readonly DependencyProperty FilterPaneContentTemplateProperty =
        DependencyProperty.Register(nameof(FilterPaneContentTemplate), typeof(DataTemplate), typeof(RibbonGallery));

    /// <summary>Identifies the gallery item style dependency property.</summary>
    public static readonly DependencyProperty GalleryItemStyleProperty = DependencyProperty.Register(nameof(GalleryItemStyle), typeof(Style), typeof(RibbonGallery));

    /// <summary>Identifies the gallery item template dependency property.</summary>
    public static readonly DependencyProperty GalleryItemTemplateProperty = DependencyProperty.Register(nameof(GalleryItemTemplate), typeof(DataTemplate), typeof(RibbonGallery));

    /// <summary>Identifies the highlighted item dependency property.</summary>
    public static readonly DependencyProperty HighlightedItemProperty;

    /// <summary>Identifies the is shared column size scope dependency property.</summary>
    public static readonly DependencyProperty IsSharedColumnSizeScopeProperty = DependencyProperty.Register(nameof(IsSharedColumnSizeScope), typeof(bool), typeof(RibbonGallery));

    /// <summary>Identifies the is synchronized with current item dependency property.</summary>
    public static readonly DependencyProperty IsSynchronizedWithCurrentItemProperty =
        DependencyProperty.Register(nameof(IsSynchronizedWithCurrentItem), typeof(bool?), typeof(RibbonGallery));

    /// <summary>Identifies the max column count dependency property.</summary>
    public static readonly DependencyProperty MaxColumnCountProperty = DependencyProperty.Register(nameof(MaxColumnCount), typeof(int), typeof(RibbonGallery));

    /// <summary>Identifies the min column count dependency property.</summary>
    public static readonly DependencyProperty MinColumnCountProperty = DependencyProperty.Register(nameof(MinColumnCount), typeof(int), typeof(RibbonGallery));

    /// <summary>Identifies the preview command parameter dependency property.</summary>
    public static readonly DependencyProperty PreviewCommandParameterProperty = DependencyProperty.Register(nameof(PreviewCommandParameter), typeof(object), typeof(RibbonGallery));

    /// <summary>Identifies the quick access tool bar id dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarIdProperty = DependencyProperty.Register(nameof(QuickAccessToolBarId), typeof(object), typeof(RibbonGallery));

    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Identifies the selected item dependency property.</summary>
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(RibbonGallery));

    /// <summary>Identifies the selected value path dependency property.</summary>
    public static readonly DependencyProperty SelectedValuePathProperty = DependencyProperty.Register(nameof(SelectedValuePath), typeof(string), typeof(RibbonGallery));

    /// <summary>Identifies the selected value dependency property.</summary>
    public static readonly DependencyProperty SelectedValueProperty = DependencyProperty.Register(nameof(SelectedValue), typeof(object), typeof(RibbonGallery));

    /// <summary>Identifies the selection changed routed event.</summary>
    public static readonly RoutedEvent SelectionChangedEvent =
        EventManager.RegisterRoutedEvent(nameof(SelectionChanged), RoutingStrategy.Bubble, typeof(RoutedPropertyChangedEventHandler<object>), typeof(RibbonGallery));

    /// <summary>Identifies the small image source dependency property.</summary>
    public static readonly DependencyProperty SmallImageSourceProperty = DependencyProperty.Register(nameof(SmallImageSource), typeof(ImageSource), typeof(RibbonGallery));

    /// <summary>Identifies the tool tip description dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty = DependencyProperty.Register(nameof(ToolTipDescription), typeof(string), typeof(RibbonGallery));

    /// <summary>Identifies the tool tip footer description dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
        DependencyProperty.Register(nameof(ToolTipFooterDescription), typeof(string), typeof(RibbonGallery));

    /// <summary>Identifies the tool tip footer image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        DependencyProperty.Register(nameof(ToolTipFooterImageSource), typeof(ImageSource), typeof(RibbonGallery));

    /// <summary>Identifies the tool tip footer title dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty = DependencyProperty.Register(nameof(ToolTipFooterTitle), typeof(string), typeof(RibbonGallery));

    /// <summary>Identifies the tool tip image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty = DependencyProperty.Register(nameof(ToolTipImageSource), typeof(ImageSource), typeof(RibbonGallery));

    /// <summary>Identifies the tool tip title dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty = DependencyProperty.Register(nameof(ToolTipTitle), typeof(string), typeof(RibbonGallery));

    /// <summary>Stores the key that writes the highlighted item dependency property.</summary>
    private static readonly DependencyPropertyKey HighlightedItemPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HighlightedItem), typeof(object), typeof(RibbonGallery), new(default(object)));

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonGallery), new(default(Ribbon)));

    /// <summary>Initializes static members of the <see cref="RibbonGallery"/> class.</summary>
    static RibbonGallery()
    {
        HighlightedItemProperty = HighlightedItemPropertyKey.DependencyProperty;
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
    }

    /// <summary>Occurs when the selection changed event is raised.</summary>
    public event RoutedPropertyChangedEventHandler<object> SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <summary>Gets the all filter item.</summary>
    public static object AllFilterItem { get; } = new();

    /// <summary>Gets the filter command.</summary>
    public static RoutedCommand FilterCommand { get; } = new();

    /// <summary>Gets or sets the all filter item container style.</summary>
    public Style AllFilterItemContainerStyle
    {
        get => (Style)GetValue(AllFilterItemContainerStyleProperty);
        set => SetValue(AllFilterItemContainerStyleProperty, value);
    }

    /// <summary>Gets or sets the all filter item template.</summary>
    public DataTemplate AllFilterItemTemplate
    {
        get => (DataTemplate)GetValue(AllFilterItemTemplateProperty);
        set => SetValue(AllFilterItemTemplateProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether can add to quick access tool bar directly applies.</summary>
    public bool CanAddToQuickAccessToolBarDirectly
    {
        get => (bool)GetValue(CanAddToQuickAccessToolBarDirectlyProperty);
        set => SetValue(CanAddToQuickAccessToolBarDirectlyProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether can user filter applies.</summary>
    public bool CanUserFilter
    {
        get => (bool)GetValue(CanUserFilterProperty);
        set => SetValue(CanUserFilterProperty, value);
    }

    /// <summary>Gets or sets the category style.</summary>
    public Style CategoryStyle
    {
        get => (Style)GetValue(CategoryStyleProperty);
        set => SetValue(CategoryStyleProperty, value);
    }

    /// <summary>Gets or sets the category template.</summary>
    public DataTemplate CategoryTemplate
    {
        get => (DataTemplate)GetValue(CategoryTemplateProperty);
        set => SetValue(CategoryTemplateProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether columns stretch to fill applies.</summary>
    public bool ColumnsStretchToFill
    {
        get => (bool)GetValue(ColumnsStretchToFillProperty);
        set => SetValue(ColumnsStretchToFillProperty, value);
    }

    /// <summary>Gets or sets the command.</summary>
    public ICommand Command
    {
        get => (ICommand)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Gets or sets the command parameter.</summary>
    public object CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>Gets or sets the command target.</summary>
    public IInputElement CommandTarget
    {
        get => (IInputElement)GetValue(CommandTargetProperty);
        set => SetValue(CommandTargetProperty, value);
    }

    /// <summary>Gets or sets the filter item container style.</summary>
    public Style FilterItemContainerStyle
    {
        get => (Style)GetValue(FilterItemContainerStyleProperty);
        set => SetValue(FilterItemContainerStyleProperty, value);
    }

    /// <summary>Gets or sets the filter item container style selector.</summary>
    public StyleSelector FilterItemContainerStyleSelector
    {
        get => (StyleSelector)GetValue(FilterItemContainerStyleSelectorProperty);
        set => SetValue(FilterItemContainerStyleSelectorProperty, value);
    }

    /// <summary>Gets or sets the filter item template.</summary>
    public DataTemplate FilterItemTemplate
    {
        get => (DataTemplate)GetValue(FilterItemTemplateProperty);
        set => SetValue(FilterItemTemplateProperty, value);
    }

    /// <summary>Gets or sets the filter item template selector.</summary>
    public DataTemplateSelector FilterItemTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(FilterItemTemplateSelectorProperty);
        set => SetValue(FilterItemTemplateSelectorProperty, value);
    }

    /// <summary>Gets or sets the filter menu button style.</summary>
    public Style FilterMenuButtonStyle
    {
        get => (Style)GetValue(FilterMenuButtonStyleProperty);
        set => SetValue(FilterMenuButtonStyleProperty, value);
    }

    /// <summary>Gets or sets the filter pane content.</summary>
    public object FilterPaneContent
    {
        get => GetValue(FilterPaneContentProperty);
        set => SetValue(FilterPaneContentProperty, value);
    }

    /// <summary>Gets or sets the filter pane content template.</summary>
    public DataTemplate FilterPaneContentTemplate
    {
        get => (DataTemplate)GetValue(FilterPaneContentTemplateProperty);
        set => SetValue(FilterPaneContentTemplateProperty, value);
    }

    /// <summary>Gets or sets the gallery item style.</summary>
    public Style GalleryItemStyle
    {
        get => (Style)GetValue(GalleryItemStyleProperty);
        set => SetValue(GalleryItemStyleProperty, value);
    }

    /// <summary>Gets or sets the gallery item template.</summary>
    public DataTemplate GalleryItemTemplate
    {
        get => (DataTemplate)GetValue(GalleryItemTemplateProperty);
        set => SetValue(GalleryItemTemplateProperty, value);
    }

    /// <summary>Gets the highlighted item.</summary>
    public object HighlightedItem
    {
        get => GetValue(HighlightedItemProperty);
    }

    /// <summary>Gets or sets a value indicating whether is shared column size scope applies.</summary>
    public bool IsSharedColumnSizeScope
    {
        get => (bool)GetValue(IsSharedColumnSizeScopeProperty);
        set => SetValue(IsSharedColumnSizeScopeProperty, value);
    }

    /// <summary>Gets or sets the is synchronized with current item.</summary>
    public bool? IsSynchronizedWithCurrentItem
    {
        get => (bool?)GetValue(IsSynchronizedWithCurrentItemProperty);
        set => SetValue(IsSynchronizedWithCurrentItemProperty, value);
    }

    /// <summary>Gets or sets the max column count.</summary>
    public int MaxColumnCount
    {
        get => (int)GetValue(MaxColumnCountProperty);
        set => SetValue(MaxColumnCountProperty, value);
    }

    /// <summary>Gets or sets the min column count.</summary>
    public int MinColumnCount
    {
        get => (int)GetValue(MinColumnCountProperty);
        set => SetValue(MinColumnCountProperty, value);
    }

    /// <summary>Gets or sets the preview command parameter.</summary>
    public object PreviewCommandParameter
    {
        get => GetValue(PreviewCommandParameterProperty);
        set => SetValue(PreviewCommandParameterProperty, value);
    }

    /// <summary>Gets or sets the quick access tool bar id.</summary>
    public object QuickAccessToolBarId
    {
        get => GetValue(QuickAccessToolBarIdProperty);
        set => SetValue(QuickAccessToolBarIdProperty, value);
    }

    /// <summary>Gets the ribbon.</summary>
    public Ribbon Ribbon
    {
        get => (Ribbon)GetValue(RibbonProperty);
    }

    /// <summary>Gets or sets the selected item.</summary>
    public object SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>Gets or sets the selected value.</summary>
    public object SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <summary>Gets or sets the selected value path.</summary>
    public string SelectedValuePath
    {
        get => (string)GetValue(SelectedValuePathProperty);
        set => SetValue(SelectedValuePathProperty, value);
    }

    /// <summary>Gets or sets the small image source.</summary>
    public ImageSource SmallImageSource
    {
        get => (ImageSource)GetValue(SmallImageSourceProperty);
        set => SetValue(SmallImageSourceProperty, value);
    }

    /// <summary>Gets or sets the tool tip description.</summary>
    public string ToolTipDescription
    {
        get => (string)GetValue(ToolTipDescriptionProperty);
        set => SetValue(ToolTipDescriptionProperty, value);
    }

    /// <summary>Gets or sets the tool tip footer description.</summary>
    public string ToolTipFooterDescription
    {
        get => (string)GetValue(ToolTipFooterDescriptionProperty);
        set => SetValue(ToolTipFooterDescriptionProperty, value);
    }

    /// <summary>Gets or sets the tool tip footer image source.</summary>
    public ImageSource ToolTipFooterImageSource
    {
        get => (ImageSource)GetValue(ToolTipFooterImageSourceProperty);
        set => SetValue(ToolTipFooterImageSourceProperty, value);
    }

    /// <summary>Gets or sets the tool tip footer title.</summary>
    public string ToolTipFooterTitle
    {
        get => (string)GetValue(ToolTipFooterTitleProperty);
        set => SetValue(ToolTipFooterTitleProperty, value);
    }

    /// <summary>Gets or sets the tool tip image source.</summary>
    public ImageSource ToolTipImageSource
    {
        get => (ImageSource)GetValue(ToolTipImageSourceProperty);
        set => SetValue(ToolTipImageSourceProperty, value);
    }

    /// <summary>Gets or sets the tool tip title.</summary>
    public string ToolTipTitle
    {
        get => (string)GetValue(ToolTipTitleProperty);
        set => SetValue(ToolTipTitleProperty, value);
    }

    /// <summary>Performs the scroll into view operation.</summary>
    /// <param name="item">The item.</param>
    public void ScrollIntoView(object item) => throw new NotSupportedException("RibbonGallery.ScrollIntoView is not implemented by RPF yet.");

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonGalleryAutomationPeer(this);

    /// <summary>Responds to the highlighted item changed notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnHighlightedItemChanged(DependencyPropertyChangedEventArgs e) =>
        throw new NotSupportedException("RibbonGallery.OnHighlightedItemChanged is not implemented by RPF yet.");

    /// <summary>Responds to the selection changed notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnSelectionChanged(RoutedPropertyChangedEventArgs<object> e) => RaiseEvent(e);

    /// <inheritdoc/>
    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e) =>
        throw new NotSupportedException("RibbonGallery.ReceiveWeakEvent is not implemented by RPF yet.");
}
