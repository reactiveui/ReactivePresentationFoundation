// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the gallery of the ribbon: its properties, its default style and template, its categories and its filter.</summary>
public sealed class RibbonGalleryTests
{
    /// <summary>The width of the gallery.</summary>
    private const double GalleryWidth = 190;

    /// <summary>The height of the gallery.</summary>
    private const double GalleryHeight = 400;

    /// <summary>The number of items of a category.</summary>
    private const int ItemCount = 3;

    /// <summary>The number of categories.</summary>
    private const int CategoryCount = 3;

    /// <summary>The key tip of the gallery.</summary>
    private const string Title = "Styles";

    /// <summary>The description of the gallery.</summary>
    private const string Description = "Pick a style.";

    /// <summary>The number of children of the grid of the filter, and of the canvas of the background, and of the categories in the gallery that is filtered.</summary>
    private const int Pair = 2;

    /// <summary>The name of the outer border of the template.</summary>
    private const string BorderName = "Border";

    /// <summary>The name of the inner border of the template.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the grid that holds the filter.</summary>
    private const string FilterHostName = "FilterHost";

    /// <summary>The name of the filter pane.</summary>
    private const string FilterPaneName = "PART_FilterContentPane";

    /// <summary>The name of the filter menu button.</summary>
    private const string FilterButtonName = "PART_FilterMenuButton";

    /// <summary>The name of the scroll viewer.</summary>
    private const string ScrollViewerName = "PART_ScrollViewer";

    /// <summary>The name of the canvas that keeps the background in place.</summary>
    private const string BackgroundCanvasName = "BackgroundCanvas";

    /// <summary>The name of the presenter of the categories.</summary>
    private const string ItemsPresenterName = "ItemsPresenter";

    /// <summary>The width of the border above and below the gallery.</summary>
    private const double BorderSize = 1;

    /// <summary>Verifies the properties are the properties of the ribbon control service where WPF shares them, with the defaults of WPF.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesHaveTheDefaultsOfWpf()
    {
        var gallery = new RibbonGallery();

        await Assert.That(RibbonGallery.SmallImageSourceProperty).IsSameReferenceAs(RibbonControlService.SmallImageSourceProperty);
        await Assert.That(RibbonGallery.ToolTipTitleProperty).IsSameReferenceAs(RibbonControlService.ToolTipTitleProperty);
        await Assert.That(RibbonGallery.ToolTipFooterImageSourceProperty).IsSameReferenceAs(RibbonControlService.ToolTipFooterImageSourceProperty);
        await Assert.That(RibbonGallery.QuickAccessToolBarIdProperty).IsSameReferenceAs(RibbonControlService.QuickAccessToolBarIdProperty);
        await Assert.That(RibbonGallery.CanAddToQuickAccessToolBarDirectlyProperty).IsSameReferenceAs(RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty);
        await Assert.That(RibbonGallery.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
        await Assert.That(gallery.MinColumnCount).IsEqualTo(1);
        await Assert.That(gallery.MaxColumnCount).IsEqualTo(int.MaxValue);
        await Assert.That(gallery.ColumnsStretchToFill).IsFalse();
        await Assert.That(gallery.IsSharedColumnSizeScope).IsTrue();
        await Assert.That(gallery.CanUserFilter).IsFalse();
        await Assert.That(gallery.SelectedValuePath).IsEqualTo(string.Empty);
        await Assert.That(gallery.IsSynchronizedWithCurrentItem).IsNull();
        await Assert.That(gallery.SelectedItem).IsNull();
        await Assert.That(gallery.SelectedValue).IsNull();
        await Assert.That(gallery.HighlightedItem).IsNull();
        await Assert.That(gallery.CanAddToQuickAccessToolBarDirectly).IsTrue();
        await Assert.That(gallery.Ribbon).IsNull();
        await Assert.That(gallery.Command).IsNull();
        await Assert.That(RibbonGallery.HighlightedItemProperty.ReadOnly).IsTrue();
        await Assert.That(ToolTipService.GetShowOnDisabled(gallery)).IsTrue();
        await Assert.That(RibbonGallery.AllFilterItem).IsEqualTo("All");
        await Assert.That(RibbonGallery.FilterCommand.Name).IsEqualTo("Filter");
    }

    /// <summary>Verifies the numbers of columns must be above zero, and the largest is never below the smallest.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ColumnCountsAreValidatedAndCoerced()
    {
        var gallery = new RibbonGallery { MaxColumnCount = 1 };

        gallery.MinColumnCount = ItemCount;
        gallery.CoerceValue(RibbonGallery.MaxColumnCountProperty);

        await Assert.That(() => gallery.MinColumnCount = 0).Throws<ArgumentException>();
        await Assert.That(() => gallery.MaxColumnCount = -1).Throws<ArgumentException>();
        await Assert.That(gallery.MaxColumnCount).IsEqualTo(ItemCount);
    }

    /// <summary>Verifies the default style: the colors come from the ribbon, categories are stacked, and the commands follow the selection and the highlight.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var ribbon = new System.Windows.Controls.Ribbon.Ribbon { Background = Brushes.Orange, BorderBrush = Brushes.Brown };
        var gallery = Create(new());
        _ = typeof(RibbonControlService).GetMethod("SetRibbon", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [gallery, ribbon]);
        var panel = gallery.ItemsPanel.LoadContent();

        await Assert.That(gallery.Background).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(gallery.BorderBrush).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(gallery.BorderThickness).IsEqualTo(new(0, BorderSize, 0, BorderSize));
        await Assert.That(gallery.Focusable).IsFalse();
        await Assert.That(gallery.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Stretch);
        await Assert.That(gallery.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(ScrollViewer.GetHorizontalScrollBarVisibility(gallery)).IsEqualTo(ScrollBarVisibility.Disabled);
        await Assert.That(ScrollViewer.GetVerticalScrollBarVisibility(gallery)).IsEqualTo(ScrollBarVisibility.Visible);
        await Assert.That(ScrollViewer.GetCanContentScroll(gallery)).IsTrue();
        await Assert.That(panel).IsTypeOf<RibbonGalleryCategoriesPanel>();
        await Assert.That(ToolTipService.GetInitialShowDelay(gallery)).IsNotEqualTo(0);
    }

    /// <summary>Verifies the template has the parts of the theme: the filter above a scroll viewer that holds the categories.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateHasTheNamedParts()
    {
        var gallery = Create(new() { Background = Brushes.Red });
        var border = Find<Border>(gallery, BorderName);
        var inner = Find<Border>(gallery, InnerBorderName);
        var host = Find<Grid>(gallery, FilterHostName);
        var pane = Find<ContentPresenter>(gallery, FilterPaneName);
        var button = Find<RibbonFilterMenuButton>(gallery, FilterButtonName);
        var viewer = Find<ScrollViewer>(gallery, ScrollViewerName);
        var canvas = Find<Canvas>(gallery, BackgroundCanvasName);
        var presenter = Find<ItemsPresenter>(gallery, ItemsPresenterName);

        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(border.BorderThickness).IsEqualTo(gallery.BorderThickness);
        await Assert.That(((SolidColorBrush)inner.Background!).Color).IsEqualTo(Color.FromArgb(0xF0, 0xFF, 0xFF, 0xFF));
        await Assert.That(host.Children.Count).IsEqualTo(Pair);
        await Assert.That(pane.Parent).IsSameReferenceAs(host);
        await Assert.That(button.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(viewer.Focusable).IsFalse();
        await Assert.That(Grid.GetRow(viewer)).IsEqualTo(1);
        await Assert.That((canvas.Width, canvas.Height)).IsEqualTo((0.0, 0.0));
        await Assert.That(canvas.Children.Count).IsEqualTo(Pair);
        await Assert.That(KeyboardNavigation.GetDirectionalNavigation(presenter)).IsEqualTo(KeyboardNavigationMode.Continue);
    }

    /// <summary>Verifies a disabled gallery takes the window background.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledGalleryTakesTheWindowBackground()
    {
        var gallery = Create(new() { Background = Brushes.Red });
        var border = Find<Border>(gallery, BorderName);

        gallery.IsEnabled = false;
        var disabled = border.Background;
        gallery.IsEnabled = true;

        await Assert.That(disabled).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>Verifies the filter is shown only for a gallery that can be filtered, with the menu button unless the user supplies a filter pane.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FilterIsShownOnlyWhenTheGalleryCanBeFiltered()
    {
        var gallery = Create(new());
        var host = Find<Grid>(gallery, FilterHostName);
        var pane = Find<ContentPresenter>(gallery, FilterPaneName);
        var button = Find<RibbonFilterMenuButton>(gallery, FilterButtonName);
        var hidden = host.Visibility;

        gallery.CanUserFilter = true;
        var withButton = (host.Visibility, button.Visibility, pane.Visibility);
        gallery.FilterPaneContent = Title;
        var withPane = (button.Visibility, pane.Visibility);
        gallery.FilterPaneContent = null;
        gallery.FilterPaneContentTemplate = new();
        var withPaneTemplate = button.Visibility;

        await Assert.That(hidden).IsEqualTo(Visibility.Collapsed);
        await Assert.That(withButton).IsEqualTo((Visibility.Visible, Visibility.Visible, Visibility.Collapsed));
        await Assert.That(withPane).IsEqualTo((Visibility.Collapsed, Visibility.Visible));
        await Assert.That(withPaneTemplate).IsEqualTo(Visibility.Collapsed);
        await Assert.That(pane.Content).IsNull();
    }

    /// <summary>Verifies the filter pane shows the content the gallery is given for it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FilterPaneShowsItsContent()
    {
        var gallery = Create(new() { FilterPaneContent = Title });
        var pane = Find<ContentPresenter>(gallery, FilterPaneName);
        var template = new DataTemplate();

        gallery.FilterPaneContentTemplate = template;

        await Assert.That(pane.Content).IsEqualTo(Title);
        await Assert.That(pane.ContentTemplate).IsSameReferenceAs(template);
    }

    /// <summary>Verifies the category template and the category style take the place of the item template and the item container style.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CategoryTemplateAndStyleReplaceTheItemOnes()
    {
        var gallery = new RibbonGallery();
        var itemTemplate = new DataTemplate();
        var itemStyle = new Style(typeof(RibbonGalleryCategory));
        gallery.ItemTemplate = itemTemplate;
        gallery.ItemContainerStyle = itemStyle;
        var templateBefore = gallery.ItemTemplate;
        var styleBefore = gallery.ItemContainerStyle;
        var categoryTemplate = new DataTemplate();
        var categoryStyle = new Style(typeof(RibbonGalleryCategory));

        gallery.CategoryTemplate = categoryTemplate;
        gallery.CategoryStyle = categoryStyle;

        await Assert.That(templateBefore).IsSameReferenceAs(itemTemplate);
        await Assert.That(styleBefore).IsSameReferenceAs(itemStyle);
        await Assert.That(gallery.ItemTemplate).IsSameReferenceAs(categoryTemplate);
        await Assert.That(gallery.ItemContainerStyle).IsSameReferenceAs(categoryStyle);
    }

    /// <summary>Verifies the gallery uses the categories it is given as they are, and makes a category for any other item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CategoriesAreTheContainersOfTheGallery()
    {
        var gallery = new RibbonGallery();
        var own = new RibbonGalleryCategory();
        gallery.ItemsSource = new object[] { own, Title };
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);

        await Assert.That(gallery.ItemContainerGenerator.ContainerFromIndex(0)).IsSameReferenceAs(own);
        await Assert.That(gallery.ItemContainerGenerator.ContainerFromIndex(1)).IsTypeOf<RibbonGalleryCategory>();
        await Assert.That(RibbonGalleryScene.Read<RibbonGallery>(own, nameof(RibbonGallery))).IsSameReferenceAs(gallery);
    }

    /// <summary>Verifies the filter lists all the categories and one filter for each category with a header, and choosing a filter shows only its category.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FilterListsTheCategoriesAndHidesTheOthers()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount, ItemCount, ItemCount);
        ((RibbonGalleryCategory)gallery.Items[CategoryCount - 1]).Header = null;
        gallery.CanUserFilter = true;
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var button = Find<RibbonFilterMenuButton>(gallery, FilterButtonName);
        var filters = new List<object>();
        foreach (var filter in button.Items)
        {
            filters.Add(filter);
        }

        var first = RibbonGalleryScene.CategoryAt(gallery, 0);
        var second = RibbonGalleryScene.CategoryAt(gallery, 1);
        var third = RibbonGalleryScene.CategoryAt(gallery, CategoryCount - 1);
        var canFilter = RibbonGallery.FilterCommand.CanExecute(second.Header, gallery);

        RibbonGallery.FilterCommand.Execute(second.Header, gallery);
        var filtered = (first.Visibility, second.Visibility, third.Visibility);
        RibbonGallery.FilterCommand.Execute(RibbonGallery.AllFilterItem, gallery);
        var all = (first.Visibility, second.Visibility, third.Visibility);

        await Assert.That(filters.Count).IsEqualTo(CategoryCount);
        await Assert.That(filters[0]).IsSameReferenceAs(RibbonGallery.AllFilterItem);
        await Assert.That(filters[1]).IsEqualTo(first.Header);
        await Assert.That(canFilter).IsTrue();
        await Assert.That(filtered).IsEqualTo((Visibility.Collapsed, Visibility.Visible, Visibility.Collapsed));
        await Assert.That(all).IsEqualTo((Visibility.Visible, Visibility.Visible, Visibility.Visible));
    }

    /// <summary>Verifies the filter command can run only for a gallery that can be filtered with its menu button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FilterCommandNeedsAFilterableGalleryWithoutAFilterPane()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var cannot = RibbonGallery.FilterCommand.CanExecute(null, gallery);

        gallery.CanUserFilter = true;
        var can = RibbonGallery.FilterCommand.CanExecute(null, gallery);
        gallery.FilterPaneContent = Title;
        var withPane = RibbonGallery.FilterCommand.CanExecute(null, gallery);

        await Assert.That(cannot).IsFalse();
        await Assert.That(can).IsTrue();
        await Assert.That(withPane).IsFalse();
    }

    /// <summary>Verifies the selectors of the filter items give the templates and the styles that are specified, and the default selection otherwise.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FilterItemSelectorsHonorTheirTemplatesAndStyles()
    {
        var gallery = new RibbonGallery();
        var templateWithoutAnything = gallery.FilterItemTemplateSelector.SelectTemplate(Title, null);
        var styleWithoutAnything = gallery.FilterItemContainerStyleSelector.SelectStyle(Title, null);
        var template = new DataTemplate();
        var allTemplate = new DataTemplate();
        var style = new Style(typeof(RibbonMenuItem));
        var allStyle = new Style(typeof(RibbonMenuItem));
        gallery.FilterItemTemplate = template;
        gallery.AllFilterItemTemplate = allTemplate;
        gallery.FilterItemContainerStyle = style;
        gallery.AllFilterItemContainerStyle = allStyle;

        await Assert.That(templateWithoutAnything).IsNull();
        await Assert.That(styleWithoutAnything).IsNull();
        await Assert.That(gallery.FilterItemTemplateSelector.SelectTemplate(Title, null)).IsSameReferenceAs(template);
        await Assert.That(gallery.FilterItemTemplateSelector.SelectTemplate(RibbonGallery.AllFilterItem, null)).IsSameReferenceAs(allTemplate);
        await Assert.That(gallery.FilterItemContainerStyleSelector.SelectStyle(Title, null)).IsSameReferenceAs(style);
        await Assert.That(gallery.FilterItemContainerStyleSelector.SelectStyle(RibbonGallery.AllFilterItem, null)).IsSameReferenceAs(allStyle);
    }

    /// <summary>Verifies the tooltip properties build a ribbon tooltip.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToolTipPropertiesBuildARibbonToolTip()
    {
        var gallery = new RibbonGallery();
        var without = gallery.ToolTip;

        gallery.ToolTipTitle = Title;
        gallery.ToolTipDescription = Description;
        var built = gallery.ToolTip as RibbonToolTip;

        await Assert.That(without).IsNull();
        await Assert.That(built).IsNotNull();
        await Assert.That((built!.Title, built.Description)).IsEqualTo((Title, Description));
    }

    /// <summary>Verifies the gallery has the default context menu of the ribbon controls once its template is applied.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GalleryHasTheDefaultContextMenu()
    {
        var gallery = Create(new());

        await Assert.That(gallery.ContextMenu).IsTypeOf<RibbonContextMenu>();
        await Assert.That(ContextMenuService.GetShowOnDisabled(gallery)).IsTrue();
    }

    /// <summary>Verifies the peer of the gallery is a list that supports selection, with the selected containers as its selection.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerDescribesTheGallery()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        gallery.ToolTipDescription = Description;
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var peer = (RibbonGalleryAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(gallery)!;
        var selection = (ISelectionProvider)peer;
        var none = selection.GetSelection();
        gallery.SelectedItem = ((RibbonGalleryCategory)gallery.Items[0]).Items[1];
        var selected = selection.GetSelection();

        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonGallery));
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.List);
        await Assert.That(peer.GetPattern(PatternInterface.Selection)).IsSameReferenceAs(peer);
        await Assert.That(peer.GetHelpText()).IsEqualTo(Description);
        await Assert.That(selection.CanSelectMultiple).IsFalse();
        await Assert.That(selection.IsSelectionRequired).IsFalse();
        await Assert.That(none.Length).IsEqualTo(0);
        await Assert.That(selected.Length).IsEqualTo(1);
    }

    /// <summary>Verifies the peer of the gallery lists the filter first when the gallery can be filtered.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerListsTheFilterFirst()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount, ItemCount);
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var peer = (RibbonGalleryAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(gallery)!;
        var without = peer.GetChildren();

        gallery.CanUserFilter = true;
        peer.InvalidatePeer();
        var with = peer.GetChildren();

        await Assert.That(without.Count).IsEqualTo(Pair);
        await Assert.That(with.Count).IsEqualTo(CategoryCount);
        await Assert.That(with[0]).IsNotTypeOf<RibbonGalleryCategoryDataAutomationPeer>();
        await Assert.That(without[0]).IsTypeOf<RibbonGalleryCategoryDataAutomationPeer>();
    }

    /// <summary>Activates the default style of a gallery and applies its template.</summary>
    /// <param name="gallery">The gallery to prepare.</param>
    /// <returns>The same gallery, with its template applied.</returns>
    private static RibbonGallery Create(RibbonGallery gallery)
    {
        gallery.UpdateDefaultStyle();
        _ = gallery.ApplyTemplate();
        return gallery;
    }

    /// <summary>Finds a named element of the template of a gallery.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="gallery">The gallery.</param>
    /// <param name="name">The name of the element.</param>
    /// <returns>The element.</returns>
    private static T Find<T>(RibbonGallery gallery, string name)
        where T : FrameworkElement => (T)gallery.Template!.FindName(name, gallery)!;
}
