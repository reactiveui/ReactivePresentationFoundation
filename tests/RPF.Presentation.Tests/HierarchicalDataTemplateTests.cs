// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies that tree views and menus show hierarchies from data through hierarchical data templates.</summary>
[NotInParallel]
public sealed class HierarchicalDataTemplateTests
{
    /// <summary>The name of the child items property.</summary>
    private const string ChildrenPath = "Children";

    /// <summary>The name of the child node of the fixtures.</summary>
    private const string ChildName = "child";

    /// <summary>The name of the first node of the fixtures.</summary>
    private const string FirstName = "first";

    /// <summary>The name of the middle node of the fixtures.</summary>
    private const string BranchName = "branch";

    /// <summary>The tag that the style of the template gives to the containers.</summary>
    private const string StyledTag = "styled";

    /// <summary>The measure extent.</summary>
    private const double Extent = 400;

    /// <summary>The number of alternating containers the template asks for.</summary>
    private const int TemplateAlternation = 2;

    /// <summary>The number of children of the nodes that have two.</summary>
    private const int Pair = 2;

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

    /// <summary>An explicit template on the tree view builds the containers of three levels.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExplicitTemplateBuildsThreeLevels()
    {
        var leaf = new Node("leaf");
        var branch = new Node(BranchName, leaf);
        var root = new Node("root", branch);
        var tree = new TreeView { ItemsSource = new[] { root }, ItemTemplate = CreateTemplate(null) };
        tree.Measure(new(Extent, Extent));

        var rootContainer = TreeContainer(tree, 0);
        await Assert.That(rootContainer.Header).IsEqualTo(root);
        await Assert.That(rootContainer.Items.Count).IsEqualTo(1);

        var branchContainer = TreeContainer(rootContainer, 0);
        await Assert.That(branchContainer.Header).IsEqualTo(branch);
        await Assert.That(branchContainer.Items.Count).IsEqualTo(1);

        var leafContainer = TreeContainer(branchContainer, 0);
        await Assert.That(leafContainer.Header).IsEqualTo(leaf);
        await Assert.That(leafContainer.HasItems).IsFalse();
        await Assert.That(leafContainer.HeaderTemplate).IsNotNull();
    }

    /// <summary>A template found in the resources by the type of the item builds the containers as well.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ImplicitTemplateFoundByTypeBuildsThreeLevels()
    {
        var leaf = new Node("leaf");
        var root = new Node("root", new Node(BranchName, leaf));
        var tree = new TreeView { ItemsSource = new[] { root } };
        var template = CreateTemplate(typeof(Node));
        tree.Resources.Add(template.DataTemplateKey, template);
        tree.Measure(new(Extent, Extent));

        var rootContainer = TreeContainer(tree, 0);
        await Assert.That(rootContainer.Items.Count).IsEqualTo(1);
        var branchContainer = TreeContainer(rootContainer, 0);
        await Assert.That(branchContainer.Header).IsEqualTo(root.Children[0]);
        await Assert.That(branchContainer.Items.Count).IsEqualTo(1);
        await Assert.That(TreeContainer(branchContainer, 0).Header).IsEqualTo(leaf);
    }

    /// <summary>The headers of an expanded hierarchy show the content of the template, for an explicit and an implicit template.</summary>
    /// <param name="implicitTemplate">Whether the template comes from the resources.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HeadersShowTemplatedContent(bool implicitTemplate)
    {
        var root = new Node("root", new Node(ChildName));
        var tree = new TreeView { ItemsSource = new[] { root } };
        var template = CreateTemplate(implicitTemplate ? typeof(Node) : null);
        if (implicitTemplate)
        {
            tree.Resources.Add(template.DataTemplateKey, template);
        }
        else
        {
            tree.ItemTemplate = template;
        }

        tree.Measure(new(Extent, Extent));
        var rootContainer = TreeContainer(tree, 0);
        await Assert.That(HasText(rootContainer, "root")).IsTrue();

        rootContainer.IsExpanded = true;
        tree.InvalidateMeasure();
        tree.Measure(new(Extent, Extent));
        await Assert.That(HasText(TreeContainer(rootContainer, 0), ChildName)).IsTrue();
    }

    /// <summary>The item container style of the template applies to the containers of its children only.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemContainerStyleOfTemplateAppliesToChildren()
    {
        var root = new Node("root", new Node(ChildName));
        var style = new Style(typeof(TreeViewItem));
        style.Setters.Add(new Setter(FrameworkElement.TagProperty, StyledTag));
        var template = CreateTemplate(null);
        template.ItemContainerStyle = style;
        var tree = new TreeView { ItemsSource = new[] { root }, ItemTemplate = template };
        tree.Measure(new(Extent, Extent));

        var rootContainer = TreeContainer(tree, 0);
        await Assert.That(rootContainer.Tag).IsNull();
        await Assert.That(TreeContainer(rootContainer, 0).Tag).IsEqualTo(StyledTag);
    }

    /// <summary>The item container style of the tree view applies to the root containers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemContainerStyleOfTreeViewAppliesToRootContainers()
    {
        var style = new Style(typeof(TreeViewItem));
        style.Setters.Add(new Setter(FrameworkElement.TagProperty, StyledTag));
        var tree = new TreeView { ItemsSource = new[] { new Node("root") }, ItemTemplate = CreateTemplate(null), ItemContainerStyle = style };
        tree.Measure(new(Extent, Extent));

        await Assert.That(TreeContainer(tree, 0).Tag).IsEqualTo(StyledTag);
    }

    /// <summary>The item container style of the tree view passes to the nested levels when the template has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemContainerStylePassesDownWhenTemplateHasNone()
    {
        var style = new Style(typeof(TreeViewItem));
        style.Setters.Add(new Setter(FrameworkElement.TagProperty, StyledTag));
        var tree = new TreeView { ItemsSource = new[] { new Node("root", new Node(ChildName)) }, ItemTemplate = CreateTemplate(null), ItemContainerStyle = style };
        tree.Measure(new(Extent, Extent));

        await Assert.That(TreeContainer(TreeContainer(tree, 0), 0).Tag).IsEqualTo(StyledTag);
    }

    /// <summary>The alternation count and the item string format of the template reach the children.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AlternationCountAndStringFormatOfTemplateReachChildren()
    {
        var root = new Node("root", new Node(FirstName), new Node("second"));
        var template = CreateTemplate(null);
        template.AlternationCount = TemplateAlternation;
        template.ItemStringFormat = "{0}!";
        var tree = new TreeView { ItemsSource = new[] { root }, ItemTemplate = template };
        tree.Measure(new(Extent, Extent));

        var rootContainer = TreeContainer(tree, 0);
        await Assert.That(rootContainer.AlternationCount).IsEqualTo(TemplateAlternation);
        await Assert.That(rootContainer.ItemStringFormat).IsEqualTo("{0}!");
        await Assert.That(ItemsControl.GetAlternationIndex(TreeContainer(rootContainer, 1))).IsEqualTo(1);
    }

    /// <summary>The template of the children replaces the template that the container took from its parent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemTemplateOfTemplateIsForwarded()
    {
        var childTemplate = new DataTemplate { Factory = static _ => new TextBlock() };
        var template = CreateTemplate(null);
        template.ItemTemplate = childTemplate;
        var tree = new TreeView { ItemsSource = new[] { new Node("root", new Node(ChildName)) }, ItemTemplate = template };
        tree.Measure(new(Extent, Extent));

        var rootContainer = TreeContainer(tree, 0);
        await Assert.That(rootContainer.ItemTemplate).IsEqualTo(childTemplate);
        await Assert.That(TreeContainer(rootContainer, 0).HeaderTemplate).IsEqualTo(childTemplate);
    }

    /// <summary>Items that an application put into a container are not replaced by the source of the template.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExplicitItemsSourceOfContainerWins()
    {
        var own = new[] { "own" };
        var style = new Style(typeof(TreeViewItem));
        style.Setters.Add(new Setter(ItemsControl.ItemsSourceProperty, own));
        var tree = new TreeView { ItemsSource = new[] { new Node("root", new Node(ChildName)) }, ItemTemplate = CreateTemplate(null), ItemContainerStyleSelector = new RootOnlyStyleSelector(style) };
        tree.Measure(new(Extent, Extent));

        var rootContainer = TreeContainer(tree, 0);
        await Assert.That(rootContainer.Items.Count).IsEqualTo(1);
        await Assert.That(rootContainer.Items[0]).IsEqualTo("own");
    }

    /// <summary>A child added to the source collection of a node shows up in the tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddingChildUpdatesTree()
    {
        var root = new Node("root", new Node(FirstName));
        var tree = new TreeView { ItemsSource = new[] { root }, ItemTemplate = CreateTemplate(null) };
        tree.Measure(new(Extent, Extent));
        var rootContainer = TreeContainer(tree, 0);
        var added = new Node("second");

        root.Children.Add(added);
        tree.Measure(new(Extent, Extent));

        await Assert.That(rootContainer.Items.Count).IsEqualTo(Pair);
        await Assert.That(TreeContainer(rootContainer, 1).Header).IsEqualTo(added);

        root.Children.RemoveAt(0);
        tree.Measure(new(Extent, Extent));
        await Assert.That(rootContainer.Items.Count).IsEqualTo(1);
        await Assert.That(TreeContainer(rootContainer, 0).Header).IsEqualTo(added);
    }

    /// <summary>A child added to a node of the third level shows up in the tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddingChildAtThirdLevelUpdatesTree()
    {
        var branch = new Node(BranchName);
        var root = new Node("root", branch);
        var tree = new TreeView { ItemsSource = new[] { root }, ItemTemplate = CreateTemplate(null) };
        tree.Measure(new(Extent, Extent));
        var branchContainer = TreeContainer(TreeContainer(tree, 0), 0);
        await Assert.That(branchContainer.HasItems).IsFalse();

        branch.Children.Add(new("leaf"));
        tree.Measure(new(Extent, Extent));

        await Assert.That(branchContainer.HasItems).IsTrue();
        await Assert.That(TreeContainer(branchContainer, 0).Header).IsEqualTo(branch.Children[0]);
    }

    /// <summary>A menu bound to a hierarchy builds its submenus from the template.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuBuildsSubmenusFromTemplate()
    {
        var save = new Node("save");
        var file = new Node("file", save, new Node("close"));
        var menu = new Menu { ItemsSource = new[] { file, new Node("edit") }, ItemTemplate = CreateTemplate(null) };
        menu.Measure(new(Extent, Extent));

        var fileItem = (MenuItem)menu.ItemContainerGenerator.ContainerFromIndex(0)!;
        await Assert.That(fileItem.Header).IsEqualTo(file);
        await Assert.That(fileItem.Items.Count).IsEqualTo(Pair);
        var saveItem = (MenuItem)fileItem.ItemContainerGenerator.ContainerFromIndex(0)!;
        await Assert.That(saveItem.Header).IsEqualTo(save);
        await Assert.That(saveItem.HasItems).IsFalse();
        await Assert.That(((MenuItem)menu.ItemContainerGenerator.ContainerFromIndex(1)!).HasItems).IsFalse();
    }

    /// <summary>A node added to a menu hierarchy shows up in the submenu.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuUpdatesWhenChildIsAdded()
    {
        var file = new Node("file", new Node("open"));
        var menu = new Menu { ItemsSource = new[] { file }, ItemTemplate = CreateTemplate(null) };
        menu.Measure(new(Extent, Extent));
        var fileItem = (MenuItem)menu.ItemContainerGenerator.ContainerFromIndex(0)!;

        file.Children.Add(new("save"));

        await Assert.That(fileItem.Items.Count).IsEqualTo(Pair);
        await Assert.That(((MenuItem)fileItem.ItemContainerGenerator.ContainerFromIndex(1)!).Header).IsEqualTo(file.Children[1]);
    }

    /// <summary>The item container style of the menu reaches its menu items.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuItemContainerStyleApplies()
    {
        var style = new Style(typeof(MenuItem));
        style.Setters.Add(new Setter(FrameworkElement.TagProperty, StyledTag));
        var menu = new Menu { ItemsSource = new[] { new Node("file") }, ItemContainerStyle = style };
        menu.Measure(new(Extent, Extent));

        await Assert.That(((MenuItem)menu.ItemContainerGenerator.ContainerFromIndex(0)!).Tag).IsEqualTo(StyledTag);
    }

    /// <summary>A container that is given another item does not keep the children of its former item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReusedContainerDoesNotKeepChildrenOfFormerItem()
    {
        var first = new Node(FirstName, new Node(ChildName));
        var plain = new Node("plain");
        var source = new ObservableCollection<Node> { first };
        var tree = new TreeView { ItemsSource = source, ItemTemplate = CreateTemplate(null) };
        tree.Measure(new(Extent, Extent));
        var container = TreeContainer(tree, 0);
        await Assert.That(container.Items.Count).IsEqualTo(1);

        source[0] = plain;
        tree.Measure(new(Extent, Extent));

        await Assert.That(TreeContainer(tree, 0).Header).IsEqualTo(plain);
        await Assert.That(TreeContainer(tree, 0).Items.Count).IsEqualTo(0);
    }

    /// <summary>Creates a hierarchical data template whose items source is the children of a node.</summary>
    /// <param name="dataType">The data type of the template; null for an explicit template.</param>
    /// <returns>The template.</returns>
    private static HierarchicalDataTemplate CreateTemplate(Type? dataType)
    {
        var template = dataType is null ? new HierarchicalDataTemplate() : new HierarchicalDataTemplate(dataType);
        template.ItemsSource = new Binding(ChildrenPath);
        template.Factory = static item => new TextBlock { Text = (item as Node)?.Name ?? string.Empty };
        return template;
    }

    /// <summary>Reports whether a text block with a text is somewhere below an element.</summary>
    /// <param name="root">The element.</param>
    /// <param name="text">The text.</param>
    /// <returns>Whether the text is shown.</returns>
    private static bool HasText(DependencyObject root, string text)
    {
        if (root is TextBlock block && block.Text == text)
        {
            return true;
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            if (HasText(VisualTreeHelper.GetChild(root, index), text))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the container of an item of an items control as a tree view item.</summary>
    /// <param name="owner">The items control.</param>
    /// <param name="index">The index of the item.</param>
    /// <returns>The container.</returns>
    private static TreeViewItem TreeContainer(ItemsControl owner, int index) => (TreeViewItem)owner.ItemContainerGenerator.ContainerFromIndex(index)!;

    /// <summary>A node of the test hierarchy.</summary>
    public sealed class Node
    {
        /// <summary>Initializes a new instance of the <see cref="Node"/> class.</summary>
        /// <param name="name">The name.</param>
        /// <param name="children">The children.</param>
        public Node(string name, params Node[] children)
        {
            Name = name;
            Children = new(children);
        }

        /// <summary>Gets the name.</summary>
        public string Name { get; }

        /// <summary>Gets the children.</summary>
        public ObservableCollection<Node> Children { get; }
    }

    /// <summary>A style selector that gives one style to the root node only.</summary>
    /// <param name="style">The style.</param>
    private sealed class RootOnlyStyleSelector(Style style) : StyleSelector
    {
        /// <inheritdoc/>
        public override Style SelectStyle(object item, DependencyObject container) => item is Node { Name: "root" } ? style : null!;
    }
}
