// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies an items control hosts its item containers in the panel its items panel template describes.</summary>
public sealed class ItemsPanelHostTests
{
    /// <summary>The side of the area the controls are laid out in.</summary>
    private const double Available = 300;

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
        await Assert.That(VisualTreeHelper.GetParent(host)).IsSameReferenceAs(control);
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

    /// <summary>Verifies a list box, which lays out and scrolls its default host itself, keeps that host when an items panel is set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListBoxKeepsItsOwnHost()
    {
        var item = new ListBoxItem();
        var list = new ListBox { ItemsPanel = CreatePanelTemplate<WrapPanel>() };
        _ = list.Items.Add(item);
        list.Measure(new(Available, Available));
        list.Arrange(new(0, 0, Available, Available));

        await Assert.That(VisualTreeHelper.GetParent(item)).IsTypeOf<StackPanel>();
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
    }
}
