// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the category of a ribbon gallery.</summary>
public sealed class RibbonGalleryCategoryTests
{
    /// <summary>The header of the category.</summary>
    private const string Header = "Recent";

    /// <summary>The width of the gallery.</summary>
    private const double GalleryWidth = 190;

    /// <summary>The height of the gallery.</summary>
    private const double GalleryHeight = 400;

    /// <summary>The number of items.</summary>
    private const int ItemCount = 3;

    /// <summary>The smallest number of columns the gallery asks for.</summary>
    private const int GalleryMinimum = 2;

    /// <summary>The largest number of columns the gallery asks for.</summary>
    private const int GalleryMaximum = 6;

    /// <summary>The smallest number of columns a category asks for.</summary>
    private const int CategoryMinimum = 4;

    /// <summary>The name of the grid around the header and the items.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the border around the header.</summary>
    private const string HeaderBorderName = "HeaderBorder";

    /// <summary>The name of the presenter of the header.</summary>
    private const string HeaderName = "PART_Header";

    /// <summary>The name of the presenter of the items.</summary>
    private const string ItemsHostName = "ItemsHost";

    /// <summary>The number of rows of the template: the header and the items.</summary>
    private const int TwoRows = 2;

    /// <summary>The radius of the corners of the border of the header.</summary>
    private const double Corner = 2;

    /// <summary>Verifies the layout properties are those of the gallery, with the defaults of a category.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesAreThoseOfTheGalleryWithTheirOwnDefaults()
    {
        var category = new RibbonGalleryCategory();

        await Assert.That(RibbonGalleryCategory.MinColumnCountProperty).IsSameReferenceAs(RibbonGallery.MinColumnCountProperty);
        await Assert.That(RibbonGalleryCategory.MaxColumnCountProperty).IsSameReferenceAs(RibbonGallery.MaxColumnCountProperty);
        await Assert.That(RibbonGalleryCategory.ColumnsStretchToFillProperty).IsSameReferenceAs(RibbonGallery.ColumnsStretchToFillProperty);
        await Assert.That(RibbonGalleryCategory.IsSharedColumnSizeScopeProperty).IsSameReferenceAs(RibbonGallery.IsSharedColumnSizeScopeProperty);
        await Assert.That(category.MinColumnCount).IsEqualTo(1);
        await Assert.That(category.MaxColumnCount).IsEqualTo(int.MaxValue);
        await Assert.That(category.ColumnsStretchToFill).IsFalse();
        await Assert.That(category.IsSharedColumnSizeScope).IsFalse();
        await Assert.That(category.HeaderVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(category.Focusable).IsFalse();
    }

    /// <summary>Verifies the default style: a light header background, no border, and the content alignment of the items control above.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var gallery = new RibbonGallery { HorizontalContentAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Top };
        var category = new RibbonGalleryCategory { Header = Header };
        _ = gallery.Items.Add(category);
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);

        await Assert.That(((SolidColorBrush)category.Background!).Color).IsEqualTo(Color.FromArgb(0x0C, 0, 0, 0));
        await Assert.That(category.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(category.BorderThickness.Left).IsEqualTo(0);
        await Assert.That(category.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(category.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Top);
        await Assert.That(category.ItemsPanel.LoadContent()).IsTypeOf<RibbonGalleryItemsPanel>();
    }

    /// <summary>Verifies the template has the parts of the theme and shows the header.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateHasTheNamedPartsAndShowsTheHeader()
    {
        var category = Create(new() { Header = Header });
        var grid = Find<Grid>(category, MainGridName);
        var border = Find<Border>(category, HeaderBorderName);
        var header = Find<ContentPresenter>(category, HeaderName);
        var items = Find<ItemsPresenter>(category, ItemsHostName);

        await Assert.That(grid.RowDefinitions.Count).IsEqualTo(TwoRows);
        await Assert.That(Grid.GetRow(items)).IsEqualTo(1);
        await Assert.That(border.CornerRadius.TopLeft).IsEqualTo(Corner);
        await Assert.That(border.Background).IsSameReferenceAs(category.Background);
        await Assert.That(header.Content).IsEqualTo(Header);
        await Assert.That(RibbonGalleryScene.Read<ContentPresenter>(category, "HeaderPresenter")).IsSameReferenceAs(header);
    }

    /// <summary>Verifies the header is hidden when the visibility of the header says so.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HeaderVisibilityHidesTheHeader()
    {
        var category = Create(new() { Header = Header });
        var border = Find<Border>(category, HeaderBorderName);

        category.HeaderVisibility = Visibility.Collapsed;

        await Assert.That(border.Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Verifies a disabled category takes the gray text color.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledCategoryIsGray()
    {
        var category = Create(new() { Header = Header });
        var grid = Find<Grid>(category, MainGridName);

        category.IsEnabled = false;
        var disabled = ((SolidColorBrush)TextElement.GetForeground(grid)).Color;
        category.IsEnabled = true;

        await Assert.That(disabled).IsEqualTo(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));
    }

    /// <summary>Verifies a category takes the layout properties and the item style and template of its gallery, unless it sets its own.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CategoryTakesTheItemPropertiesOfTheGalleryUnlessItSetsItsOwn()
    {
        var itemStyle = new Style(typeof(RibbonGalleryItem));
        var itemTemplate = new DataTemplate();
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount, ItemCount);
        gallery.MinColumnCount = GalleryMinimum;
        gallery.MaxColumnCount = GalleryMaximum;
        gallery.GalleryItemStyle = itemStyle;
        gallery.GalleryItemTemplate = itemTemplate;
        var second = (RibbonGalleryCategory)gallery.Items[1];
        second.MinColumnCount = CategoryMinimum;
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var first = RibbonGalleryScene.CategoryAt(gallery, 0);

        await Assert.That(first.MinColumnCount).IsEqualTo(GalleryMinimum);
        await Assert.That(first.MaxColumnCount).IsEqualTo(GalleryMaximum);
        await Assert.That(first.ItemContainerStyle).IsSameReferenceAs(itemStyle);
        await Assert.That(first.ItemTemplate).IsSameReferenceAs(itemTemplate);
        await Assert.That(second.MinColumnCount).IsEqualTo(CategoryMinimum);
        await Assert.That(second.MaxColumnCount).IsEqualTo(GalleryMaximum);
    }

    /// <summary>Verifies the largest number of columns of a category is never below its smallest number.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MaximumColumnCountIsNeverBelowTheMinimum()
    {
        var category = new RibbonGalleryCategory { MaxColumnCount = GalleryMinimum };

        category.MinColumnCount = CategoryMinimum;
        category.CoerceValue(RibbonGalleryCategory.MaxColumnCountProperty);

        await Assert.That(category.MaxColumnCount).IsEqualTo(CategoryMinimum);
    }

    /// <summary>Verifies the category creates a gallery item for an item that is no gallery item, and uses a gallery item as it is.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemsGetGalleryItemContainers()
    {
        var own = new RibbonGalleryItem();
        var category = Create(new());
        category.ItemsSource = new object[] { Header, own };
        category.Measure(new(GalleryWidth, GalleryHeight));
        var generated = category.ItemContainerGenerator.ContainerFromIndex(0);
        var kept = category.ItemContainerGenerator.ContainerFromIndex(1);

        await Assert.That(generated).IsTypeOf<RibbonGalleryItem>();
        await Assert.That(kept).IsSameReferenceAs(own);
    }

    /// <summary>Verifies a container selected by the gallery is the one of the selected item, and a selected container becomes the selected item of the gallery.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PreparedContainersFollowTheSelectionOfTheGallery()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        var category = (RibbonGalleryCategory)gallery.Items[0];
        var chosen = (RibbonGalleryItem)category.Items[1];
        gallery.SelectedItem = chosen;
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var withSelectedItem = chosen.IsSelected;

        var other = RibbonGalleryScene.CreateGallery(ItemCount);
        var selected = (RibbonGalleryItem)((RibbonGalleryCategory)other.Items[0]).Items[2];
        selected.IsSelected = true;
        RibbonGalleryScene.Layout(other, GalleryWidth, GalleryHeight);

        await Assert.That(withSelectedItem).IsTrue();
        await Assert.That(other.SelectedItem).IsSameReferenceAs(selected);
    }

    /// <summary>Verifies the gallery selects the container whose value is the selected value, when it is prepared.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PreparedContainerFollowsTheSelectedValueOfTheGallery()
    {
        var gallery = new RibbonGallery { SelectedValuePath = nameof(FrameworkElement.Tag) };
        var category = RibbonGalleryScene.CreateCategory(0, ItemCount);
        _ = gallery.Items.Add(category);
        gallery.SelectedValue = "0.1";
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);

        await Assert.That(gallery.SelectedItem).IsSameReferenceAs(category.Items[1]);
        await Assert.That(((RibbonGalleryItem)category.Items[1]).IsSelected).IsTrue();
    }

    /// <summary>Verifies removing the selected or the highlighted item makes the gallery forget it, and the widest column is worked out again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RemovingItemsKeepsTheGalleryInLine()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        var category = (RibbonGalleryCategory)gallery.Items[0];
        var wide = (RibbonGalleryItem)category.Items[0];
        wide.MinWidth = GalleryWidth / GalleryMinimum;
        var narrow = (RibbonGalleryItem)category.Items[1];
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        gallery.SelectedItem = wide;

        category.Items.Remove(wide);
        RibbonGalleryScene.Relayout(gallery, GalleryWidth, GalleryHeight);

        await Assert.That(gallery.SelectedItem).IsNull();
        await Assert.That(wide.IsSelected).IsFalse();
        await Assert.That(VisualTreeHelper.GetOffset(narrow).X).IsEqualTo(0);
        await Assert.That(VisualTreeHelper.GetOffset((RibbonGalleryItem)category.Items[1]).X).IsEqualTo(RibbonGalleryScene.ItemWidth);
    }

    /// <summary>Verifies the peer of the category is a group, and creates peers for the items that know the peer of the data item of the category.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerDescribesTheCategory()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var category = RibbonGalleryScene.CategoryAt(gallery, 0);
        var peer = (RibbonGalleryCategoryAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(category)!;
        var children = peer.GetChildren();

        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonGalleryCategory));
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Group);
        await Assert.That(children.Count).IsEqualTo(ItemCount);
    }

    /// <summary>Verifies the peer of the data item of the category is a group that scrolls into view and takes its other patterns from the peer of the category.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DataPeerDescribesTheCategoryAsAGroup()
    {
        var gallery = new RibbonGallery();
        var category = RibbonGalleryScene.CreateCategory(0, ItemCount);
        _ = gallery.Items.Add(category);
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var galleryPeer = (ItemsControlAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(gallery)!;
        var peer = new RibbonGalleryCategoryDataAutomationPeer(category, galleryPeer);

        ((IScrollItemProvider)peer).ScrollIntoView();

        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonGalleryCategory));
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Group);
        await Assert.That(peer.GetPattern(PatternInterface.ScrollItem)).IsSameReferenceAs(peer);
        await Assert.That(peer.GetPattern(PatternInterface.Value)).IsNull();
    }

    /// <summary>Activates the default style of a category and applies its template.</summary>
    /// <param name="category">The category to prepare.</param>
    /// <returns>The same category, with its template applied.</returns>
    private static RibbonGalleryCategory Create(RibbonGalleryCategory category)
    {
        category.UpdateDefaultStyle();
        _ = category.ApplyTemplate();
        return category;
    }

    /// <summary>Finds a named element of the template of a category.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="category">The category.</param>
    /// <param name="name">The name of the element.</param>
    /// <returns>The element.</returns>
    private static T Find<T>(RibbonGalleryCategory category, string name)
        where T : FrameworkElement => (T)category.Template!.FindName(name, category)!;
}
