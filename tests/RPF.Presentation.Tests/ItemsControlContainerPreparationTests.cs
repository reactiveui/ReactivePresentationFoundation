// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies how an items control prepares and clears the container kinds it generates.</summary>
[NotInParallel]
public sealed class ItemsControlContainerPreparationTests
{
    /// <summary>The text of the single item of the fixtures.</summary>
    private const string ItemText = "item";

    /// <summary>The word whose length is shown through the display member path.</summary>
    private const string Word = "abc";

    /// <summary>The header that an application sets on a container.</summary>
    private const string OwnHeader = "own header";

    /// <summary>The composite format of the items.</summary>
    private const string Format = "<{0}>";

    /// <summary>The alternation count of the items control.</summary>
    private const int ParentAlternation = 3;

    /// <summary>The alternation count that an application sets on a container.</summary>
    private const int OwnAlternation = 5;

    /// <summary>The measure extent.</summary>
    private const double Extent = 300;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A headered content container gets the item as content and header with the item settings as header settings.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HeaderedContentContainerGetsItemAsContentAndHeader()
    {
        var template = new DataTemplate { Factory = static _ => new TextBlock() };
        var items = new HeaderedContentItems { ItemsSource = new[] { ItemText }, ItemTemplate = template, ItemStringFormat = Format };
        items.Measure(new(Extent, Extent));

        var container = (HeaderedContentControl)items.ItemContainerGenerator.ContainerFromIndex(0)!;
        await Assert.That(container.Content).IsEqualTo(ItemText);
        await Assert.That(container.Header).IsEqualTo(ItemText);
        await Assert.That(container.HeaderTemplate).IsEqualTo(template);
        await Assert.That(container.HeaderStringFormat).IsEqualTo(Format);
        await Assert.That(container.ContentStringFormat).IsNull();
    }

    /// <summary>A header that an application set on a headered content container is kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HeaderedContentContainerKeepsExplicitHeader()
    {
        var style = new Style(typeof(HeaderedContentControl));
        style.Setters.Add(new Setter(HeaderedContentControl.HeaderProperty, OwnHeader));
        var items = new HeaderedContentItems { ItemsSource = new[] { ItemText }, ItemContainerStyle = style };
        items.Measure(new(Extent, Extent));

        var container = (HeaderedContentControl)items.ItemContainerGenerator.ContainerFromIndex(0)!;
        await Assert.That(container.Header).IsEqualTo(OwnHeader);
        await Assert.That(container.Content).IsEqualTo(ItemText);
    }

    /// <summary>A visual item becomes the content of a headered content container, not its header.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VisualItemIsNotUsedAsHeader()
    {
        var items = new HeaderedContentItems();
        var visual = new Border();
        _ = items.Items.Add(visual);

        var container = (HeaderedContentControl)items.ItemContainerGenerator.ContainerFromIndex(0)!;
        await Assert.That(container.Content).IsEqualTo(visual);
        await Assert.That(container.Header).IsNull();
    }

    /// <summary>The header of a container that was assigned from the item is cleared when the item leaves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HeaderIsClearedWhenItemIsRemoved()
    {
        var items = new HeaderedContentItems { ItemsSource = new ObservableCollection<string> { ItemText } };
        items.Measure(new(Extent, Extent));
        var container = (HeaderedContentControl)items.ItemContainerGenerator.ContainerFromIndex(0)!;
        await Assert.That(container.Header).IsEqualTo(ItemText);

        ((ObservableCollection<string>)items.ItemsSource).Clear();
        items.Measure(new(Extent, Extent));

        await Assert.That(container.Header).IsNull();
    }

    /// <summary>A content presenter container shows the item with the item template.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContentPresenterContainerShowsItem()
    {
        var template = new DataTemplate { Factory = static _ => new TextBlock() };
        var items = new ItemsControl { ItemsSource = new[] { ItemText }, ItemTemplate = template };
        items.Measure(new(Extent, Extent));

        var container = (ContentPresenter)items.ItemContainerGenerator.ContainerFromIndex(0)!;
        await Assert.That(container.Content).IsEqualTo(ItemText);
        await Assert.That(container.ContentTemplate).IsEqualTo(template);
    }

    /// <summary>A headered items control that is a container takes the item as its header and the item settings of its parent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HeaderedItemsContainerTakesItemSettingsOfParent()
    {
        var template = new DataTemplate { Factory = static _ => new TextBlock() };
        var style = new Style(typeof(HeaderedItemsControl));
        var items = new HeaderedItems
        {
            ItemsSource = new[] { ItemText },
            ItemTemplate = template,
            ItemStringFormat = Format,
            ItemContainerStyle = style,
            AlternationCount = ParentAlternation,
        };
        items.Measure(new(Extent, Extent));

        var container = (HeaderedItemsControl)items.ItemContainerGenerator.ContainerFromIndex(0)!;
        await Assert.That(container.Header).IsEqualTo(ItemText);
        await Assert.That(container.HeaderTemplate).IsEqualTo(template);
        await Assert.That(container.HeaderStringFormat).IsEqualTo(Format);
        await Assert.That(container.ItemTemplate).IsEqualTo(template);
        await Assert.That(container.ItemStringFormat).IsEqualTo(Format);
        await Assert.That(container.ItemContainerStyle).IsEqualTo(style);
        await Assert.That(container.AlternationCount).IsEqualTo(ParentAlternation);
    }

    /// <summary>Values that an application set on a headered items container are not replaced by the settings of the parent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HeaderedItemsContainerKeepsExplicitValues()
    {
        var style = new Style(typeof(HeaderedItemsControl));
        style.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, OwnHeader));
        style.Setters.Add(new Setter(ItemsControl.AlternationCountProperty, OwnAlternation));
        var items = new HeaderedItems { ItemsSource = new[] { ItemText }, ItemContainerStyle = style, AlternationCount = ParentAlternation };
        items.Measure(new(Extent, Extent));

        var container = (HeaderedItemsControl)items.ItemContainerGenerator.ContainerFromIndex(0)!;
        await Assert.That(container.Header).IsEqualTo(OwnHeader);
        await Assert.That(container.AlternationCount).IsEqualTo(OwnAlternation);
    }

    /// <summary>The header assigned from the item is cleared when a headered items container is released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HeaderedItemsContainerIsClearedOnRemoval()
    {
        var template = new DataTemplate { Factory = static _ => new TextBlock() };
        var source = new ObservableCollection<string> { ItemText };
        var items = new HeaderedItems { ItemsSource = source, ItemTemplate = template };
        items.Measure(new(Extent, Extent));
        var container = (HeaderedItemsControl)items.ItemContainerGenerator.ContainerFromIndex(0)!;

        source.Clear();
        items.Measure(new(Extent, Extent));

        await Assert.That(container.Header).IsNull();
        await Assert.That(container.HeaderTemplate).IsNull();
    }

    /// <summary>A plain items control that is a container takes the item settings of its parent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NestedItemsControlContainerTakesItemSettingsOfParent()
    {
        var template = new DataTemplate { Factory = static _ => new TextBlock() };
        var items = new NestedItems { ItemsSource = new[] { ItemText }, ItemTemplate = template, AlternationCount = ParentAlternation };
        items.Measure(new(Extent, Extent));

        var container = (ItemsControl)items.ItemContainerGenerator.ContainerFromIndex(0)!;
        await Assert.That(container.ItemTemplate).IsEqualTo(template);
        await Assert.That(container.AlternationCount).IsEqualTo(ParentAlternation);
    }

    /// <summary>The display member path of a tree view gives the header of the containers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisplayMemberPathGivesHeaderOfTreeViewItems()
    {
        var tree = new TreeView { ItemsSource = new[] { Word }, DisplayMemberPath = nameof(string.Length) };
        tree.Measure(new(Extent, Extent));

        await Assert.That(((TreeViewItem)tree.ItemContainerGenerator.ContainerFromIndex(0)!).Header).IsEqualTo(Word.Length);
    }

    /// <summary>The item container style selector of a tree view chooses the style of the containers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemContainerStyleSelectorAppliesToTreeViewItems()
    {
        var style = new Style(typeof(TreeViewItem));
        style.Setters.Add(new Setter(FrameworkElement.TagProperty, OwnHeader));
        var tree = new TreeView { ItemsSource = new[] { ItemText }, ItemContainerStyleSelector = new FixedStyleSelector(style) };
        tree.Measure(new(Extent, Extent));

        await Assert.That(((TreeViewItem)tree.ItemContainerGenerator.ContainerFromIndex(0)!).Tag).IsEqualTo(OwnHeader);
    }

    /// <summary>An items control whose containers are headered content controls.</summary>
    private sealed class HeaderedContentItems : ItemsControl
    {
        /// <inheritdoc/>
        protected override DependencyObject GetContainerForItemOverride() => new HeaderedContentControl();

        /// <inheritdoc/>
        protected override bool IsItemItsOwnContainerOverride(object item) => item is HeaderedContentControl;
    }

    /// <summary>An items control whose containers are headered items controls.</summary>
    private sealed class HeaderedItems : ItemsControl
    {
        /// <inheritdoc/>
        protected override DependencyObject GetContainerForItemOverride() => new HeaderedItemsControl();

        /// <inheritdoc/>
        protected override bool IsItemItsOwnContainerOverride(object item) => item is HeaderedItemsControl;
    }

    /// <summary>An items control whose containers are items controls.</summary>
    private sealed class NestedItems : ItemsControl
    {
        /// <inheritdoc/>
        protected override DependencyObject GetContainerForItemOverride() => new ItemsControl();

        /// <inheritdoc/>
        protected override bool IsItemItsOwnContainerOverride(object item) => item is ItemsControl;
    }

    /// <summary>A style selector that always chooses one style.</summary>
    /// <param name="style">The style.</param>
    private sealed class FixedStyleSelector(Style style) : StyleSelector
    {
        /// <inheritdoc/>
        public override Style SelectStyle(object item, DependencyObject container) => style;
    }
}
