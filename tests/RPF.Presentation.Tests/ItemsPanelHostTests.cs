// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies an items control hosts its item containers in the panel its items panel template describes.</summary>
[NotInParallel]
public sealed class ItemsPanelHostTests
{
    /// <summary>The side of the area the controls are laid out in.</summary>
    private const double Available = 300;

    /// <summary>The text measurement service restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text layout for the controls that measure text.</summary>
    [Before(Test)]
    public void InstallTextMeasurer()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void RestoreTextMeasurer() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies the containers are hosted in a vertical stack panel while no items panel is set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultHostIsAStackPanel()
    {
        var item = new Button();
        var control = new ItemsControl();
        _ = control.Items.Add(item);
        Layout(control);
        var host = VisualTreeHelper.GetParent(item) as StackPanel;

        await Assert.That(host).IsNotNull();
        await Assert.That(host!.IsItemsHost).IsTrue();
        await Assert.That(host.Orientation).IsEqualTo(Orientation.Vertical);
    }

    /// <summary>Verifies the panel of the items panel template hosts the containers, in the order of the items.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplatePanelHostsTheContainers()
    {
        var first = new Button();
        var second = new Button();
        var control = new ItemsControl { ItemsPanel = CreatePanelTemplate<WrapPanel>() };
        _ = control.Items.Add(first);
        _ = control.Items.Add(second);
        Layout(control);
        var host = VisualTreeHelper.GetParent(first) as WrapPanel;

        await Assert.That(host).IsNotNull();
        await Assert.That(host!.IsItemsHost).IsTrue();

        // As in WPF, the items presenter of the theme template presents the panel.
        await Assert.That(((ItemsPresenter)VisualTreeHelper.GetParent(host)!).TemplatedParent).IsSameReferenceAs(control);
        await Assert.That(host.Children.Count).IsEqualTo(control.Items.Count);
        await Assert.That(host.Children[1]).IsSameReferenceAs(second);
        await Assert.That(control.ItemContainerGenerator.ContainerFromIndex(0)).IsSameReferenceAs(first);
    }

    /// <summary>Verifies a new items panel takes the containers over, and clearing the property returns them to the default host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangedPanelTakesTheContainersOver()
    {
        var item = new Button();
        var control = new ItemsControl();
        _ = control.Items.Add(item);
        Layout(control);
        var defaultHost = (StackPanel)VisualTreeHelper.GetParent(item)!;

        control.ItemsPanel = CreatePanelTemplate<WrapPanel>();
        Layout(control);
        var wrapHost = VisualTreeHelper.GetParent(item) as WrapPanel;
        var emptied = defaultHost.Children.Count;
        var released = defaultHost.IsItemsHost;
        control.ClearValue(ItemsControl.ItemsPanelProperty);
        Layout(control);

        await Assert.That(wrapHost).IsNotNull();
        await Assert.That(emptied).IsEqualTo(0);
        await Assert.That(released).IsFalse();
        await Assert.That(VisualTreeHelper.GetParent(item)).IsSameReferenceAs(defaultHost);
        await Assert.That(defaultHost.IsItemsHost).IsTrue();
        await Assert.That(wrapHost!.Children.Count).IsEqualTo(0);
        await Assert.That(VisualTreeHelper.GetParent(wrapHost)).IsNull();
    }

    /// <summary>Verifies the panel is placed where the items presenter of a control template is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplatePanelIsPresentedByTheItemsPresenter()
    {
        var presenter = new ItemsPresenter();
        var item = new Button();
        var control = new ItemsControl
        {
            ItemsPanel = CreatePanelTemplate<WrapPanel>(),
            Template = new(typeof(ItemsControl)) { Factory = _ => new Border { Child = presenter } },
        };
        _ = control.Items.Add(item);
        Layout(control);
        var host = VisualTreeHelper.GetParent(item) as WrapPanel;

        await Assert.That(host).IsNotNull();
        await Assert.That(VisualTreeHelper.GetParent(host!)).IsSameReferenceAs(presenter);
    }

    /// <summary>Verifies a template whose root is not a panel is rejected when the containers are generated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateWithoutAPanelIsRejected()
    {
        var control = new ItemsControl();
        _ = control.Items.Add(new Button());

        await Assert.That(() => control.ItemsPanel = CreatePanelTemplate<Border>()).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies the list box, the menu and the status bar host their containers in the panel of their items panel template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectorsMenusAndStatusBarsUseTheTemplatePanel()
    {
        var listItem = new ListBoxItem();
        var list = new ListBox { ItemsPanel = CreatePanelTemplate<WrapPanel>() };
        _ = list.Items.Add(listItem);
        var menuItem = new MenuItem();
        var menu = new Menu { ItemsPanel = CreatePanelTemplate<WrapPanel>() };
        _ = menu.Items.Add(menuItem);
        var statusItem = new StatusBarItem();
        var status = new StatusBar { ItemsPanel = CreatePanelTemplate<DockPanel>() };
        _ = status.Items.Add(statusItem);
        Layout(list);
        Layout(menu);
        Layout(status);

        await Assert.That(VisualTreeHelper.GetParent(listItem)).IsTypeOf<WrapPanel>();
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(0)).IsSameReferenceAs(listItem);
        await Assert.That(VisualTreeHelper.GetParent(menuItem)).IsTypeOf<WrapPanel>();
        await Assert.That(VisualTreeHelper.GetParent(statusItem)).IsTypeOf<DockPanel>();
    }

    /// <summary>Verifies a menu item keeps the panel of its items panel template as the child of its submenu.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuItemKeepsTheTemplatePanelInItsSubmenu()
    {
        var child = new MenuItem();
        var context = new object();
        var parent = new MenuItem { DataContext = context, ItemsPanel = CreatePanelTemplate<WrapPanel>() };
        _ = parent.Items.Add(child);
        var container = parent.ItemContainerGenerator.ContainerFromIndex(0);
        var host = VisualTreeHelper.GetParent(child) as WrapPanel ?? LogicalTreeHelper.GetParent(child) as WrapPanel ?? child.VisualParent as WrapPanel;

        await Assert.That(container).IsSameReferenceAs(child);
        await Assert.That(host).IsNotNull();
        await Assert.That(host!.IsItemsHost).IsTrue();
        await Assert.That(host.DataContext).IsSameReferenceAs(context);
        await Assert.That(VisualTreeHelper.GetParent(host)).IsNotSameReferenceAs(parent);
    }

    /// <summary>
    /// Verifies a tree view and its items host their containers in the panel of their items panel template, and an item shows the panel
    /// only while it is expanded.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TreeViewItemsShowTheTemplatePanelWhileExpanded()
    {
        var leaf = new TreeViewItem();
        var branch = new TreeViewItem { ItemsPanel = CreatePanelTemplate<WrapPanel>() };
        _ = branch.Items.Add(leaf);
        var tree = new TreeView { ItemsPanel = CreatePanelTemplate<WrapPanel>() };
        _ = tree.Items.Add(branch);
        Layout(tree);
        var treeHost = VisualTreeHelper.GetParent(branch) as WrapPanel;
        _ = branch.ItemContainerGenerator.ContainerFromIndex(0);
        var branchHost = leaf.VisualParent as WrapPanel;
        var collapsed = branchHost?.Visibility;

        branch.IsExpanded = true;
        Layout(tree);

        await Assert.That(treeHost).IsNotNull();
        await Assert.That(branchHost).IsNotNull();
        await Assert.That(collapsed).IsEqualTo(Visibility.Collapsed);
        await Assert.That(branchHost!.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(VisualTreeHelper.GetParent(branchHost)).IsTypeOf<ItemsPresenter>();
        await Assert.That(((ItemsPresenter)VisualTreeHelper.GetParent(branchHost)!).TemplatedParent).IsSameReferenceAs(branch);
    }

    /// <summary>Verifies a headered items control places the panel of its items panel template below itself, where its default host was.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HeaderedItemsControlUsesTheTemplatePanel()
    {
        var item = new Button();
        var control = new HeaderedItemsControl { ItemsPanel = CreatePanelTemplate<WrapPanel>() };
        _ = control.Items.Add(item);
        Layout(control);
        var host = VisualTreeHelper.GetParent(item) as WrapPanel;

        await Assert.That(host).IsNotNull();

        // As in WPF, a headered items control takes the theme template of an items control, whose items presenter presents the panel.
        await Assert.That(((ItemsPresenter)VisualTreeHelper.GetParent(host!)!).TemplatedParent).IsSameReferenceAs(control);
        await Assert.That(host.IsArrangeValid).IsTrue();
    }

    /// <summary>Verifies the tab control, which shows its items in its own tab strip, and a closed combo box keep working with an items panel set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabControlAndComboBoxKeepTheirPresentation()
    {
        var tab = new TabItem();
        var tabs = new TabControl { ItemsPanel = CreatePanelTemplate<WrapPanel>() };
        _ = tabs.Items.Add(tab);
        var comboItem = new ComboBoxItem();
        var combo = new ComboBox { ItemsPanel = CreatePanelTemplate<WrapPanel>() };
        _ = combo.Items.Add(comboItem);
        Layout(tabs);
        Layout(combo);
        tabs.SelectedIndex = 0;

        await Assert.That(tabs.SelectedItem).IsSameReferenceAs(tab);
        await Assert.That(combo.ItemContainerGenerator.ContainerFromIndex(0)).IsSameReferenceAs(comboItem);
        await Assert.That(tab.VisualParent is WrapPanel || comboItem.VisualParent is WrapPanel).IsFalse();
    }

    /// <summary>Creates an items panel template whose root is an element of a type.</summary>
    /// <typeparam name="T">The type of the root.</typeparam>
    /// <returns>The template.</returns>
    private static ItemsPanelTemplate CreatePanelTemplate<T>()
        where T : FrameworkElement, new()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(T));
        return new(new(typeof(T)));
    }

    /// <summary>Measures and arranges an items control, which generates its containers.</summary>
    /// <param name="control">The control.</param>
    private static void Layout(ItemsControl control)
    {
        control.Measure(new(Available, Available));
        control.Arrange(new(0, 0, Available, Available));

        // As in WPF, a part of a template whose values changed lays out again in the queued layout pass.
        control.UpdateLayout();
    }
}
