// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the item container templates of menus and menu items.</summary>
[NotInParallel]
public sealed class MenuItemContainerTemplateTests
{
    /// <summary>The item that the fixture selector turns into a separator.</summary>
    private const string SeparatorItem = "-";

    /// <summary>The tag that the container template gives to a menu item.</summary>
    private const string TemplatedTag = "templated";

    /// <summary>The measure extent.</summary>
    private const double Extent = 300;

    /// <summary>The index of the last of three items.</summary>
    private const int Last = 2;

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

    /// <summary>Menus and menu items have a default selector and do not use container templates by default.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        await Assert.That(new Menu().ItemContainerTemplateSelector).IsNotNull();
        await Assert.That(new Menu().UsesItemContainerTemplate).IsFalse();
        await Assert.That(new MenuItem().ItemContainerTemplateSelector).IsNotNull();
        await Assert.That(new MenuItem().UsesItemContainerTemplate).IsFalse();
        await Assert.That(new ContextMenu().ItemContainerTemplateSelector).IsNotNull();
    }

    /// <summary>The selector is not asked while the menu does not use container templates.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectorIsIgnoredWhenTemplatesAreNotUsed()
    {
        var menu = new Menu { ItemsSource = new[] { SeparatorItem }, ItemContainerTemplateSelector = new SeparatorSelector() };
        menu.Measure(new(Extent, Extent));

        await Assert.That(menu.ItemContainerGenerator.ContainerFromIndex(0)).IsTypeOf<MenuItem>();
    }

    /// <summary>The container that the selected template builds is the container of the item, in a menu.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuUsesSelectedContainerTemplate()
    {
        var menu = new Menu { ItemsSource = new[] { "file", SeparatorItem, "edit" }, UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new SeparatorSelector() };
        menu.Measure(new(Extent, Extent));

        await Assert.That(menu.ItemContainerGenerator.ContainerFromIndex(0)).IsTypeOf<MenuItem>();
        await Assert.That(menu.ItemContainerGenerator.ContainerFromIndex(1)).IsTypeOf<Separator>();
        await Assert.That(menu.ItemContainerGenerator.ContainerFromIndex(Last)).IsTypeOf<MenuItem>();
    }

    /// <summary>A menu item builds the containers of its submenu from the selected templates.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuItemUsesSelectedContainerTemplate()
    {
        var item = new MenuItem { ItemsSource = new[] { "open", SeparatorItem }, UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new SeparatorSelector() };

        await Assert.That(item.ItemContainerGenerator.ContainerFromIndex(0)).IsTypeOf<MenuItem>();
        await Assert.That(item.ItemContainerGenerator.ContainerFromIndex(1)).IsTypeOf<Separator>();
    }

    /// <summary>The default selector finds an item container template in the resources by the type of the item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultSelectorFindsTemplateByItemType()
    {
        var template = new ItemContainerTemplate { DataType = typeof(string), Factory = static _ => new MenuItem { Tag = TemplatedTag } };
        var menu = new Menu { ItemsSource = new[] { "file" }, UsesItemContainerTemplate = true };
        menu.Resources.Add(template.ItemContainerTemplateKey, template);
        menu.Measure(new(Extent, Extent));

        await Assert.That(((MenuItem)menu.ItemContainerGenerator.ContainerFromIndex(0)!).Tag).IsEqualTo(TemplatedTag);
    }

    /// <summary>An item without a template gets a plain menu item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemWithoutTemplateGetsMenuItem()
    {
        var menu = new Menu { ItemsSource = new[] { "file" }, UsesItemContainerTemplate = true };
        menu.Measure(new(Extent, Extent));

        var container = (MenuItem)menu.ItemContainerGenerator.ContainerFromIndex(0)!;
        await Assert.That(container.Header).IsEqualTo("file");
        await Assert.That(container.Tag).IsNull();
    }

    /// <summary>A template that builds anything but a menu item or a separator is rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TemplateWithInvalidContainerIsRejected()
    {
        var template = new ItemContainerTemplate { Factory = static _ => new Button() };
        var menu = new Menu { ItemsSource = new[] { "file" }, UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(template) };

        InvalidOperationException? failure = null;
        try
        {
            menu.Measure(new(Extent, Extent));
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        // The menu goes on to be measured by the layout queue, which must not meet the invalid template again.
        menu.UsesItemContainerTemplate = false;
        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.Message).Contains(nameof(Button));
    }

    /// <summary>A data item whose container is a templated menu item is prepared like any other container.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TemplatedContainerIsPrepared()
    {
        var template = new ItemContainerTemplate { Factory = static _ => new MenuItem { Tag = TemplatedTag } };
        var menu = new Menu { ItemsSource = new[] { "file" }, UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(template) };
        menu.Measure(new(Extent, Extent));

        var container = (MenuItem)menu.ItemContainerGenerator.ContainerFromIndex(0)!;
        await Assert.That(container.Tag).IsEqualTo(TemplatedTag);
        await Assert.That(container.Header).IsEqualTo("file");
    }

    /// <summary>A selector that turns the separator item into a separator.</summary>
    private sealed class SeparatorSelector : ItemContainerTemplateSelector
    {
        /// <summary>Stores the template that builds a separator.</summary>
        private readonly ItemContainerTemplate _template = new() { Factory = static _ => new Separator() };

        /// <inheritdoc/>
        public override DataTemplate SelectTemplate(object item, ItemsControl parentItemsControl) => Equals(item, SeparatorItem) ? _template : null!;
    }

    /// <summary>A selector that always chooses one template.</summary>
    /// <param name="template">The template.</param>
    private sealed class FixedSelector(DataTemplate template) : ItemContainerTemplateSelector
    {
        /// <inheritdoc/>
        public override DataTemplate SelectTemplate(object item, ItemsControl parentItemsControl) => template;
    }
}
