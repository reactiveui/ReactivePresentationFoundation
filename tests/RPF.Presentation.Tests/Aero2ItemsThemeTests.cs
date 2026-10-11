// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Collections.ObjectModel;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="ContentControl"/>, <see cref="HeaderedContentControl"/>, <see cref="ItemsControl"/> and
/// <see cref="GroupItem"/>, the data template of a group, and the default style keys of the controls that derive from them.
/// </summary>
[NotInParallel]
public sealed class Aero2ItemsThemeTests
{
    /// <summary>The side of the content of the probes.</summary>
    private const double ContentSize = 20;

    /// <summary>The side of the space the probes are laid out in.</summary>
    private const double ArrangeSize = 100;

    /// <summary>The padding and border thickness of the items control probe.</summary>
    private const double Inset = 3;

    /// <summary>The indentation of the items of a group.</summary>
    private const double GroupIndent = 5;

    /// <summary>The name of the header presenter of a group item.</summary>
    private const string HeaderPartName = "PART_Header";

    /// <summary>The name of the items presenter of a group item.</summary>
    private const string ItemsPresenterName = "ItemsPresenter";

    /// <summary>The name of the group of the grouping test.</summary>
    private const string GroupName = "group";

    /// <summary>The number of presenters of a headered content control.</summary>
    private const int PresenterCount = 2;

    /// <summary>The offset of the items: the border thickness and the padding.</summary>
    private const double ItemsOffset = 2 * Inset;

    /// <summary>A content control has a content presenter alone, which ignores the content alignments and draws nothing.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContentControlHasAPresenterAlone()
    {
        var content = CreateContent();
        var control = Aero2ButtonThemeTests.Host(new ContentControl { Content = content, HorizontalContentAlignment = HorizontalAlignment.Right });
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(control, 0);
        using var drawing = new DrawingRecorder();
        control.RenderDrawing(drawing);

        await Assert.That(DependencyPropertyHelper.GetValueSource(control, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(VisualTreeHelper.GetChildrenCount(control)).IsEqualTo(1);
        await Assert.That(presenter.Content).IsSameReferenceAs(content);
        await Assert.That(presenter.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Stretch);
        await Assert.That(VisualTreeHelper.GetParent(content)).IsSameReferenceAs(presenter);
        await Assert.That(drawing.Commands.Count).IsEqualTo(0);
    }

    /// <summary>A headered content control stacks a presenter of its header above a presenter of its content.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeaderedContentControlStacksTheHeaderAboveTheContent()
    {
        var header = CreateContent();
        var content = CreateContent();
        var control = Aero2ButtonThemeTests.Host(new HeaderedContentControl { Header = header, Content = content });
        var panel = (StackPanel)VisualTreeHelper.GetChild(control, 0);
        var headerPresenter = (ContentPresenter)VisualTreeHelper.GetChild(panel, 0);
        var contentPresenter = (ContentPresenter)VisualTreeHelper.GetChild(panel, 1);

        await Assert.That(VisualTreeHelper.GetChildrenCount(panel)).IsEqualTo(PresenterCount);
        await Assert.That(headerPresenter.ContentSource).IsEqualTo(nameof(HeaderedContentControl.Header));
        await Assert.That(headerPresenter.Content).IsSameReferenceAs(header);
        await Assert.That(contentPresenter.Content).IsSameReferenceAs(content);
        await Assert.That(content.TranslatePoint(default, control)).IsEqualTo(new(0, ContentSize));
    }

    /// <summary>An items control has a border that takes its background, border and padding, around an items presenter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemsControlHasABorderAroundTheItemsPresenter()
    {
        var item = CreateContent();
        var control = new ItemsControl { Background = Brushes.Red, BorderBrush = Brushes.Blue, BorderThickness = new(Inset), Padding = new(Inset) };
        _ = control.Items.Add(item);
        _ = Aero2ButtonThemeTests.Host(control);
        var border = (Border)VisualTreeHelper.GetChild(control, 0);
        var presenter = (ItemsPresenter)VisualTreeHelper.GetChild(border, 0);

        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(border.BorderThickness).IsEqualTo(new(Inset));
        await Assert.That(border.Padding).IsEqualTo(new(Inset));
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(presenter.SnapsToDevicePixels).IsFalse();
        await Assert.That(VisualTreeHelper.GetParent(VisualTreeHelper.GetParent(item)!)).IsSameReferenceAs(presenter);
        await Assert.That(item.TranslatePoint(default, control)).IsEqualTo(new(ItemsOffset, ItemsOffset));
    }

    /// <summary>An items control draws only what the border of its template draws; changing the background redraws the border.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemsControlRendersTheBorderOfItsTemplate()
    {
        var control = Aero2ButtonThemeTests.Host(new ItemsControl { Background = Brushes.Red });
        var border = (Border)VisualTreeHelper.GetChild(control, 0);
        using var own = new DrawingRecorder();
        control.RenderDrawing(own);
        var normal = Aero2ButtonThemeTests.Record(border);
        control.Background = Brushes.Green;
        var changed = Aero2ButtonThemeTests.Record(border);

        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(normal.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.Red));
        await Assert.That(changed.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.Green));
    }

    /// <summary>A group item stacks the header presenter above the items presenter, which indents the items.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GroupItemStacksTheHeaderAboveTheIndentedItems()
    {
        var (control, item) = CreateGrouping();
        var group = ThemeTemplateTree.FindDescendant<GroupItem>(control)!;
        var panel = (StackPanel)VisualTreeHelper.GetChild(group, 0);
        var header = (ContentPresenter)VisualTreeHelper.GetChild(panel, 0);
        var items = (ItemsPresenter)VisualTreeHelper.GetChild(panel, 1);

        await Assert.That(header.Name).IsEqualTo(HeaderPartName);
        await Assert.That(items.Name).IsEqualTo(ItemsPresenterName);
        await Assert.That(items.Margin).IsEqualTo(new(GroupIndent, 0, 0, 0));
        await Assert.That(header.Content).IsSameReferenceAs(group.Content);
        await Assert.That(item.TranslatePoint(default, items).X).IsEqualTo(0);
        await Assert.That(item.TranslatePoint(default, group).X).IsEqualTo(GroupIndent);
    }

    /// <summary>The header of a group without a header template shows the name of the group through the data template of the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GroupHeaderShowsTheNameThroughTheThemeDataTemplate()
    {
        var template = new Border().TryFindResource(new DataTemplateKey(typeof(CollectionViewGroup))) as DataTemplate;
        var (control, _) = CreateGrouping();
        var group = ThemeTemplateTree.FindDescendant<GroupItem>(control)!;
        var header = (ContentPresenter)group.Template!.FindName(HeaderPartName, group)!;
        var name = (ContentPresenter)VisualTreeHelper.GetChild(header, 0);

        await Assert.That(template).IsNotNull();
        await Assert.That(template!.DataType).IsEqualTo(typeof(CollectionViewGroup));
        await Assert.That(name.TemplatedParent).IsSameReferenceAs(header);
        await Assert.That(name.Content).IsEqualTo(GroupName);
    }

    /// <summary>
    /// An items presenter that is the content a template gives a content control of the template belongs to the templated items control, also when
    /// the content control presents it through the content presenter of its own theme template, as the ribbon template does.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateContentOfAThemedContentControlBelongsToTheTemplate()
    {
        var item = CreateContent();
        var control = new ItemsControl
        {
            Template = new()
            {
                Factory = static _ =>
                {
                    var host = new ContentControl();
                    host.SetTemplateValue(ContentControl.ContentProperty, new Border { Child = new ItemsPresenter() });
                    return host;
                },
            },
        };
        _ = control.Items.Add(item);
        _ = Aero2ButtonThemeTests.Host(control);
        var presenter = ThemeTemplateTree.FindDescendant<ItemsPresenter>(control)!;

        await Assert.That(VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(control, 0), 0)).IsTypeOf<ContentPresenter>();
        await Assert.That(presenter.TemplatedParent).IsSameReferenceAs(control);
        await Assert.That(VisualTreeHelper.GetParent(VisualTreeHelper.GetParent(item)!)).IsSameReferenceAs(presenter);
    }

    /// <summary>The implicit data template of content is the one keyed by its type, else by its nearest base type, as in WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ImplicitDataTemplateMatchesTheNearestBaseType()
    {
        var baseTemplate = new DataTemplate { Factory = static _ => new Border() };
        var derivedTemplate = new DataTemplate { Factory = static _ => new Canvas() };
        var presenter = new ContentPresenter { Content = new DerivedData() };
        presenter.Resources.Add(new DataTemplateKey(typeof(BaseData)), baseTemplate);
        presenter.Measure(new(ArrangeSize, ArrangeSize));
        var fromBase = VisualTreeHelper.GetChild(presenter, 0);
        presenter.Resources.Add(new DataTemplateKey(typeof(DerivedData)), derivedTemplate);
        presenter.Content = new DerivedData();
        presenter.Measure(new(ArrangeSize, ArrangeSize));
        var fromType = VisualTreeHelper.GetChild(presenter, 0);

        await Assert.That(fromBase).IsTypeOf<Border>();
        await Assert.That(fromType).IsTypeOf<Canvas>();
    }

    /// <summary>The controls that derive from the content and items controls have the default style keys WPF gives them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ControlsHaveTheDefaultStyleKeysOfWpf()
    {
        var own = new FrameworkElement[]
        {
            new ContentControl(), new HeaderedContentControl(), new ItemsControl(), new GroupItem(), new ListBox(), new ListBoxItem(),
            new ComboBox(), new ComboBoxItem(), new TabControl(), new TabItem(), new TreeView(), new TreeViewItem(), new Menu(),
            new MenuItem(), new ContextMenu(), new StatusBar(), new StatusBarItem(), new ToolBar(), new ToolTip(), new Expander(),
            new GroupBox(), new Frame(), new DataGrid(), new DataGridCell(), new DataGridCellsPresenter(), new DataGridColumnHeader(),
            new DataGridColumnHeadersPresenter(), new DataGridRowHeader(), new GridViewColumnHeader(),
        };
        var failures = new List<string>();
        foreach (var element in own)
        {
            if (!Equals(KeyOf(element), element.GetType()))
            {
                failures.Add(element.GetType().Name);
            }
        }

        await Assert.That(failures).IsEmpty();
        await Assert.That(KeyOf(new HeaderedItemsControl())).IsEqualTo(typeof(ItemsControl));
        await Assert.That(KeyOf(new ListView())).IsEqualTo(typeof(ListBox));
        await Assert.That(KeyOf(new ContentPresenter())).IsNull();
        await Assert.That(KeyOf(new ScrollContentPresenter())).IsNull();
        await Assert.That(KeyOf(new StyleKeyReader())).IsNull();
    }

    /// <summary>Reads the default style key that the type of an element gives it.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The key.</returns>
    private static object? KeyOf(FrameworkElement element) => StyleKeyReader.Read(element);

    /// <summary>Creates an items control that groups one item into a group, laid out with its theme template.</summary>
    /// <returns>The control and the container of the item.</returns>
    private static (ItemsControl Control, UIElement Item) CreateGrouping()
    {
        var item = CreateContent();
        var source = new ObservableCollection<UIElement> { item };
        var view = new ListCollectionView(source);
        view.GroupDescriptions.Add(new GroupNameDescription());
        var control = new ItemsControl { ItemsSource = view };
        control.GroupStyle.Add(new());
        var previous = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
        try
        {
            _ = Aero2ButtonThemeTests.Host(control);
            control.UpdateLayout();
        }
        finally
        {
            TextServices.Measurer = previous;
        }

        return (control, item);
    }

    /// <summary>Creates sized content at the top left of its slot, which needs no text measurement.</summary>
    /// <returns>The content.</returns>
    private static Border CreateContent() =>
        new() { Width = ContentSize, Height = ContentSize, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };

    /// <summary>Data whose implicit template is keyed by its base type.</summary>
    private class BaseData
    {
        /// <summary>Gets the title of the data.</summary>
        public string Title { get; } = nameof(BaseData);
    }

    /// <summary>Data that derives from <see cref="BaseData"/>.</summary>
    private sealed class DerivedData : BaseData
    {
        /// <summary>Gets the detail of the data.</summary>
        public string Detail { get; } = nameof(DerivedData);
    }

    /// <summary>Puts every item into one group of a fixed name.</summary>
    private sealed class GroupNameDescription : GroupDescription
    {
        /// <inheritdoc/>
        public override object GroupNameFromItem(object item, int level, System.Globalization.CultureInfo culture) => GroupName;
    }

    /// <summary>Reads the protected default style key of any element.</summary>
    private sealed class StyleKeyReader : FrameworkElement
    {
        /// <summary>Reads the default style key of an element.</summary>
        /// <param name="element">The element.</param>
        /// <returns>The key.</returns>
        internal static object? Read(FrameworkElement element) => element.GetValue(DefaultStyleKeyProperty);
    }
}
#endif
