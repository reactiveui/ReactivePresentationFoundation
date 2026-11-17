// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies group header composition independently of flat leaf selection and currency.</summary>
[NotInParallel]
public sealed class GroupedItemsPresentationTests
{
    /// <summary>Stores the deterministic layout extent.</summary>
    private const double Extent = 400;

    /// <summary>Stores the number of rows in the standard source.</summary>
    private const int RowCount = 3;

    /// <summary>Stores the number of top-level groups in the standard source.</summary>
    private const int GroupCount = 2;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Group header templates receive the view group while leaf templates retain row data.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeadersBindGroupNameWhileItemsRemainFlatLeaves()
    {
        var source = CreateSource();
        var view = CreateView(source);
        var items = new ItemsControl
        {
            ItemsSource = view,
            ItemTemplate = new() { Factory = static value => new TextBlock { Text = ((Row)value!).Name } },
        };
        items.GroupStyle.Add(new() { HeaderTemplate = NameTemplate() });

        Layout(items);
        var host = (StackPanel)VisualTreeHelper.GetChild(items, 0);
        var group = (GroupItem)host.Children[0];
        var text = Descendants<TextBlock>(items);

        await Assert.That(items.IsGrouping).IsTrue();
        await Assert.That(items.Items.Count).IsEqualTo(RowCount);
        await Assert.That(host.Children.Count).IsEqualTo(GroupCount);
        await Assert.That(group.Content).IsSameReferenceAs(view.Groups![0]);
        await Assert.That(group.DataContext).IsSameReferenceAs(group.Content);
        await Assert.That(TextValues(text)).IsEqualTo("Alpha,first,third,Beta,second");
        await Assert.That(items.Items[0]).IsSameReferenceAs(source[0]);
    }

    /// <summary>Leaf ListBoxItem containers retain selection and currency after grouped source refreshes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GroupedListBoxKeepsLeafSelectionCurrencyAndContainers()
    {
        var source = CreateSource();
        var view = CreateView(source);
        var list = new ListBox { ItemsSource = view, IsSynchronizedWithCurrentItem = true };
        list.GroupStyle.Add(new() { HeaderTemplate = NameTemplate() });
        Layout(list);

        _ = view.MoveCurrentTo(source[2]);
        Layout(list);
        var selected = Descendants<ListBoxItem>(list).Find(static item => item.IsSelected)!;
        var selectedRow = source[2];
        source.Add(new("fourth", "Beta", "open"));
        Layout(list);
        var selectedAfterAdd = Descendants<ListBoxItem>(list).Find(static item => item.IsSelected)!;

        await Assert.That(list.SelectedItem).IsSameReferenceAs(selectedRow);
        await Assert.That(view.CurrentItem).IsSameReferenceAs(selectedRow);
        await Assert.That(selectedAfterAdd).IsSameReferenceAs(selected);
        await Assert.That(selectedAfterAdd.Content).IsSameReferenceAs(selectedRow);
        await Assert.That(list.SelectedIndex).IsEqualTo(1);
        await Assert.That(Descendants<GroupItem>(list).Count).IsEqualTo(GroupCount);
    }

    /// <summary>A grouped source replacement changes its leaf while preserving the unaffected group's occurrences.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GroupedReplacementOnlyChangesTheReplacedLeaf()
    {
        var source = CreateSource();
        var list = new ListBox { ItemsSource = CreateView(source), IsSynchronizedWithCurrentItem = false };
        Layout(list);
        var original = Descendants<ListBoxItem>(list);
        var replaced = source[2];
        var replacement = new Row("replacement", replaced.Team, replaced.Status);

        source[2] = replacement;
        Layout(list);
        var current = Descendants<ListBoxItem>(list);

        await Assert.That(current.Count).IsEqualTo(RowCount);
        await Assert.That(current[0]).IsSameReferenceAs(original[0]);
        await Assert.That(current[1]).IsNotSameReferenceAs(original[1]);
        await Assert.That(current[1].Content).IsSameReferenceAs(replacement);
        await Assert.That(current[2]).IsSameReferenceAs(original[2]);
    }

    /// <summary>Style changes refresh headers while grouping removal restores the ordinary flat leaf host.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderStyleMutationAndGroupingRemovalPreserveLeafContainers()
    {
        var view = CreateView(CreateSource());
        var style = new GroupStyle { HeaderTemplate = NameTemplate() };
        var list = new ListBox { ItemsSource = view, IsSynchronizedWithCurrentItem = false };
        list.GroupStyle.Add(style);
        Layout(list);
        var leaf = Descendants<ListBoxItem>(list)[0];
        var group = Descendants<GroupItem>(list)[0];

        style.HeaderTemplate = new() { Factory = static _ => new TextBlock { Text = "updated" } };
        Layout(list);
        var updatedText = Descendants<TextBlock>(group)[0].Text;
        var retainedGroup = Descendants<GroupItem>(list)[0];
        view.GroupDescriptions.Clear();
        Layout(list);
        var host = (Panel)VisualTreeHelper.GetChild(Descendants<ItemsPresenter>(list)[0], 0);

        await Assert.That(updatedText).IsEqualTo("updated");
        await Assert.That(retainedGroup).IsSameReferenceAs(group);
        await Assert.That(list.IsGrouping).IsFalse();
        await Assert.That(Descendants<GroupItem>(list).Count).IsEqualTo(0);
        await Assert.That(host.Children.Count).IsEqualTo(RowCount);
        await Assert.That(host.Children[0]).IsSameReferenceAs(leaf);
    }

    /// <summary>Level selection receives nested groups and falls back to the last configured style.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedGroupsUseLevelStylesAndSelectorFallback()
    {
        var view = CreateView(CreateSource());
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Status)));
        var levels = new List<int>();
        var items = new ItemsControl { ItemsSource = view };
        items.GroupStyle.Add(new() { HeaderTemplate = NameTemplate() });
        items.GroupStyle.Add(new() { HeaderTemplate = new() { Factory = static _ => new TextBlock { Text = "nested" } } });
        items.GroupStyleSelector = (_, level) =>
        {
            levels.Add(level);
            return null;
        };

        Layout(items);

        await Assert.That(string.Join(",", levels)).IsEqualTo("0,1,1,0,1");
        await Assert.That(Descendants<GroupItem>(items).Count).IsEqualTo(RowCount + GroupCount);
        await Assert.That(Descendants<TextBlock>(items).FindAll(static block => block.Text == "nested").Count).IsEqualTo(RowCount);
        await Assert.That(items.Items.Count).IsEqualTo(RowCount);
    }

    /// <summary>Explicit templates and container styles take precedence over their selectors.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitHeaderAndContainerStyleTakePrecedenceOverSelectors()
    {
        var headerCalls = 0;
        var styleCalls = 0;
        var containerStyle = new Style(typeof(GroupItem));
        containerStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(1)));
        var items = new ItemsControl { ItemsSource = CreateView(CreateSource()) };
        items.GroupStyle.Add(new()
        {
            HeaderTemplate = NameTemplate(),
            HeaderTemplateSelector = new RecordingTemplateSelector(() => headerCalls++),
            ContainerStyle = containerStyle,
            ContainerStyleSelector = new RecordingStyleSelector(() => styleCalls++),
        });

        Layout(items);

        await Assert.That(headerCalls).IsEqualTo(0);
        await Assert.That(styleCalls).IsEqualTo(0);
        await Assert.That(Descendants<GroupItem>(items).TrueForAll(group => ReferenceEquals(group.Style, containerStyle))).IsTrue();
    }

    /// <summary>A container style's header template remains authoritative when GroupStyle does not supply one.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContainerStyleHeaderTemplateIsNotOverwrittenByGroupPreparation()
    {
        var headerTemplate = new DataTemplate { Factory = static _ => new TextBlock { Text = "styled header" } };
        var containerStyle = new Style(typeof(GroupItem));
        containerStyle.Setters.Add(new Setter(ContentControl.ContentTemplateProperty, headerTemplate));
        var items = new ItemsControl { ItemsSource = CreateView(CreateSource()) };
        items.GroupStyle.Add(new() { ContainerStyle = containerStyle });

        Layout(items);

        await Assert.That(Descendants<TextBlock>(items).FindAll(static block => block.Text == "styled header").Count).IsEqualTo(GroupCount);
        await Assert.That(Descendants<GroupItem>(items).TrueForAll(group => ReferenceEquals(group.ContentTemplate, headerTemplate))).IsTrue();
    }

    /// <summary>Explicit empty groups honor HidesIfEmpty and react to style notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyGroupVisibilityTracksGroupStyle()
    {
        var view = CreateView(CreateSource());
        view.GroupDescriptions[0].GroupNames.Add("Empty");
        var style = new GroupStyle { HeaderTemplate = NameTemplate(), HidesIfEmpty = true };
        var items = new ItemsControl { ItemsSource = view };
        items.GroupStyle.Add(style);
        Layout(items);
        var empty = Descendants<GroupItem>(items).Find(static item => ((CollectionViewGroup)item.Content).Name is "Empty")!;
        var hidden = empty.Visibility;

        style.HidesIfEmpty = false;
        Layout(items);

        await Assert.That(hidden).IsEqualTo(Visibility.Collapsed);
        await Assert.That(empty.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(items.Items.Count).IsEqualTo(RowCount);
    }

    /// <summary>GroupItem templates can host the actual nested leaf tree through ItemsPresenter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GroupContainerTemplateItemsPresenterRetainsNestedLeaves()
    {
        var style = new Style(typeof(GroupItem));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate { Factory = static _ => new ItemsPresenter() }));
        var list = new ListBox { ItemsSource = CreateView(CreateSource()) };
        list.GroupStyle.Add(new() { HeaderTemplate = NameTemplate(), ContainerStyle = style });
        Layout(list);

        await Assert.That(Descendants<ItemsPresenter>(list).Count).IsEqualTo(GroupCount + 1);
        await Assert.That(Descendants<ListBoxItem>(list).Count).IsEqualTo(RowCount);
        await Assert.That(list.Items.Count).IsEqualTo(RowCount);
    }

    /// <summary>Header formats are applied to the group object, including its Name binding-compatible shape.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderStringFormatAndStyleNotificationsUseCanonicalContract()
    {
        var names = new List<string?>();
        var style = new GroupStyle();
        ((INotifyPropertyChanged)style).PropertyChanged += (_, args) => names.Add(args.PropertyName);
        style.HeaderStringFormat = "group {0}";
        style.HidesIfEmpty = true;
        var items = new ItemsControl { ItemsSource = CreateView(CreateSource()) };
        items.GroupStyle.Add(style);
        Layout(items);

        await Assert.That(string.Join(",", names)).IsEqualTo("HeaderStringFormat,HidesIfEmpty");
        await Assert.That(Descendants<TextBlock>(items)[0].Text.StartsWith("group ", StringComparison.Ordinal)).IsTrue();
        await Assert.That(GroupStyle.Default).IsSameReferenceAs(GroupStyle.Default);
    }

    /// <summary>Header formatting survives a null selector result and a templated group container.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderStringFormatFlowsThroughTemplatedContentPresenterFallback()
    {
        var calls = 0;
        var containerStyle = new Style(typeof(GroupItem));
        containerStyle.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate
        {
            Factory = static _ => GroupTemplate(),
        }));
        var items = new ItemsControl { ItemsSource = CreateView(CreateSource()) };
        items.GroupStyle.Add(new()
        {
            ContainerStyle = containerStyle,
            HeaderStringFormat = "formatted {0}",
            HeaderTemplateSelector = new RecordingTemplateSelector(() => calls++),
        });

        Layout(items);

        await Assert.That(calls).IsEqualTo(GroupCount);
        await Assert.That(Descendants<TextBlock>(items).FindAll(static block => block.Text.StartsWith("formatted ", StringComparison.Ordinal)).Count).IsEqualTo(GroupCount);
        await Assert.That(Descendants<ItemsPresenter>(items).Count).IsEqualTo(GroupCount);
    }

    /// <summary>Keyboard selection advances through flat leaf occurrences and never selects headers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyboardNavigationSelectsLeavesAcrossGroupHeaders()
    {
        var source = CreateSource();
        var list = new ListBox { ItemsSource = CreateView(source), IsSynchronizedWithCurrentItem = false, SelectedIndex = 0 };
        list.GroupStyle.Add(new() { HeaderTemplate = NameTemplate() });
        Layout(list);
        list.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Down) { RoutedEvent = UIElement.KeyDownEvent });
        list.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Down) { RoutedEvent = UIElement.KeyDownEvent });
        Layout(list);

        await Assert.That(list.SelectedIndex).IsEqualTo(GroupCount);
        await Assert.That(list.SelectedItem).IsSameReferenceAs(source[1]);
        await Assert.That(Descendants<ListBoxItem>(list).Find(static item => item.IsSelected)!.Content).IsSameReferenceAs(source[1]);
    }

    /// <summary>PreviousData bindings resolve only preceding siblings within templated group hosts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreviousDataBindingsStayWithinTemplatedGroupHost()
    {
        var list = new ListBox
        {
            ItemsSource = CreateView(CreateSource()),
            ItemTemplate = new()
            {
                Factory = static value =>
                {
                    var block = new TextBlock();
                    _ = BindingOperations.SetBinding(block, TextBlock.TextProperty, new Binding(nameof(Row.Name))
                    {
                        RelativeSource = RelativeSource.PreviousData,
                        FallbackValue = "none",
                    });
                    return block;
                },
            },
        };
        var containerStyle = new Style(typeof(GroupItem));
        containerStyle.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate { Factory = static _ => new ItemsPresenter() }));
        list.GroupStyle.Add(new() { HeaderTemplate = NameTemplate(), ContainerStyle = containerStyle });
        Layout(list);
        await Assert.That(PreviousTextValues(list)).IsEqualTo("none,first,none");
    }

    /// <summary>Creates a group template that presents both the header contract and nested leaves.</summary>
    /// <returns>The composed template root.</returns>
    private static StackPanel GroupTemplate()
    {
        var panel = new StackPanel();
        _ = panel.Children.Add(new ContentPresenter());
        _ = panel.Children.Add(new ItemsPresenter());
        return panel;
    }

    /// <summary>Constructs source rows with interleaved group membership.</summary>
    /// <returns>The deterministic source.</returns>
    private static ObservableCollection<Row> CreateSource() =>
    [
        new("first", "Alpha", "open"),
        new("second", "Beta", "open"),
        new("third", "Alpha", "closed"),
    ];

    /// <summary>Creates a view grouped by team.</summary>
    /// <param name="source">The row source.</param>
    /// <returns>The grouped collection view.</returns>
    private static ListCollectionView CreateView(ObservableCollection<Row> source)
    {
        var view = new ListCollectionView(source);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Team)));
        return view;
    }

    /// <summary>Creates a real binding from the group header to CollectionViewGroup.Name.</summary>
    /// <returns>The header template.</returns>
    private static DataTemplate NameTemplate() => new()
    {
        Factory = static value =>
        {
            var block = new TextBlock();
            _ = BindingOperations.SetBinding(block, TextBlock.TextProperty, new Binding(nameof(CollectionViewGroup.Name)));
            return block;
        },
    };

    /// <summary>Measures and arranges a deterministic presentation.</summary>
    /// <param name="element">The root element.</param>
    private static void Layout(FrameworkElement element)
    {
        // As in WPF, an element in a tree takes the template of its theme style.
        if (element.Parent is null && element is ListBox)
        {
            _ = new StackPanel().Children.Add(element);
        }

        element.Measure(new(Extent, Extent));
        element.Arrange(new(0, 0, Extent, Extent));

        // As in WPF, a part of a template whose values changed lays out again in the queued layout pass.
        element.UpdateLayout();
    }

    /// <summary>Collects descendants of one visual type in presentation order.</summary>
    /// <typeparam name="T">The descendant type.</typeparam>
    /// <param name="root">The visual root.</param>
    /// <returns>The matching descendants.</returns>
    private static List<T> Descendants<T>(DependencyObject root)
        where T : DependencyObject
    {
        var result = new List<T>();
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T match)
            {
                result.Add(match);
            }

            result.AddRange(Descendants<T>(child));
        }

        return result;
    }

    /// <summary>Joins text values without introducing an enumerator projection.</summary>
    /// <param name="blocks">The blocks in visual order.</param>
    /// <returns>The comma-separated text.</returns>
    private static string TextValues(List<TextBlock> blocks)
    {
        var values = new List<string>(blocks.Count);
        foreach (var block in blocks)
        {
            values.Add(block.Text);
        }

        return string.Join(",", values);
    }

    /// <summary>Reads the single generated text value from each leaf container.</summary>
    /// <param name="root">The grouped list.</param>
    /// <returns>The comma-separated leaf text.</returns>
    private static string PreviousTextValues(DependencyObject root)
    {
        var values = new List<string>();
        foreach (var leaf in Descendants<ListBoxItem>(root))
        {
            values.Add(Descendants<TextBlock>(leaf)[0].Text);
        }

        return string.Join(",", values);
    }

    /// <summary>Represents a leaf row without implementing a visual container.</summary>
    /// <param name="name">The row label.</param>
    /// <param name="team">The top-level group name.</param>
    /// <param name="status">The nested group name.</param>
    private sealed class Row(string name, string team, string status)
    {
        /// <summary>Gets the row label.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the top-level group name.</summary>
        public string Team { get; } = team;

        /// <summary>Gets the nested group name.</summary>
        public string Status { get; } = status;
    }

    /// <summary>Records whether header template selection is invoked.</summary>
    /// <param name="record">The invocation callback.</param>
    private sealed class RecordingTemplateSelector(Action record) : DataTemplateSelector
    {
        /// <inheritdoc/>
        public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
        {
            record();
            return null;
        }
    }

    /// <summary>Records whether container style selection is invoked.</summary>
    /// <param name="record">The invocation callback.</param>
    private sealed class RecordingStyleSelector(Action record) : StyleSelector
    {
        /// <inheritdoc/>
        public override Style? SelectStyle(object? item, DependencyObject container)
        {
            record();
            return null;
        }
    }
}
