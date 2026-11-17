// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies the drop-down of a combo box hosts its items in the panel <see cref="ItemsControl.ItemsPanel"/> describes.</summary>
[NotInParallel]
public sealed class ComboBoxItemsPanelTests
{
    /// <summary>The first data item.</summary>
    private const string First = "First";

    /// <summary>The second data item.</summary>
    private const string Second = "Second";

    /// <summary>The number of items of the combo box.</summary>
    private const int ItemCount = 3;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies generated and explicit containers are hosted in the panel of the template while the drop-down is open.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DropDownHostsItsItemsInThePanelOfTheTemplate()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (combo, explicitItem) = CreateCombo();
            combo.ItemsPanel = CreatePanelTemplate<WrapPanel>();
            var owner = new Window { Content = combo };
            owner.Show();
            var whileClosed = ReferenceEquals(combo.ItemContainerGenerator.ContainerFromIndex(ItemCount - 1), explicitItem);
            combo.IsDropDownOpen = true;
            var generated = combo.ItemContainerGenerator.ContainerFromIndex(0) as ComboBoxItem;
            var host = explicitItem.VisualParent as WrapPanel;
            var open = (owner.OwnedWindows.Count, host?.Children.Count ?? 0, ReferenceEquals(generated?.VisualParent, host));
            combo.SelectedIndex = 1;
            var selected = combo.ItemContainerGenerator.ContainerFromIndex(1) is ComboBoxItem { IsSelected: true };
            combo.IsDropDownOpen = false;
            combo.IsDropDownOpen = true;
            var reopened = ReferenceEquals(explicitItem.VisualParent, host) && host is not null;
            combo.IsDropDownOpen = false;
            var afterClose = ReferenceEquals(combo.ItemContainerGenerator.ContainerFromIndex(ItemCount - 1), explicitItem);
            owner.Close();
            return (open, selected, reopened, whileClosed, afterClose);
        });

        await Assert.That(result.open).IsEqualTo((1, ItemCount, true));
        await Assert.That(result.selected).IsTrue();
        await Assert.That(result.reopened).IsTrue();
        await Assert.That(result.whileClosed).IsTrue();
        await Assert.That(result.afterClose).IsTrue();
    }

    /// <summary>Verifies a combo box without an items panel hosts its items in a stack panel.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DropDownUsesAStackPanelByDefault()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (combo, explicitItem) = CreateCombo();
            var owner = new Window { Content = combo };
            owner.Show();
            combo.IsDropDownOpen = true;
            var host = explicitItem.VisualParent;
            var description = $"{host?.GetType().Name}/{(host as Panel)?.Children.Count}/{combo.IsDropDownOpen}/{owner.OwnedWindows.Count}/{combo.IsLoaded}";
            owner.Close();
            return description;
        });

        await Assert.That(result).IsEqualTo("StackPanel/3/True/1/True");
    }

    /// <summary>Verifies changing the items panel while the drop-down is open moves the items and keeps the drop-down open.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingTheItemsPanelMovesTheItemsOfAnOpenDropDown()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (combo, explicitItem) = CreateCombo();
            var closed = 0;
            combo.DropDownClosed += (_, _) => closed++;
            var owner = new Window { Content = combo };
            owner.Show();
            combo.IsDropDownOpen = true;
            combo.ItemsPanel = CreatePanelTemplate<WrapPanel>();
            var wrapped = (explicitItem.VisualParent is WrapPanel { Children.Count: ItemCount }, combo.IsDropDownOpen, owner.OwnedWindows.Count, closed);
            combo.ItemsPanel = CreatePanelTemplate<DockPanel>();
            var docked = (explicitItem.VisualParent is DockPanel { Children.Count: ItemCount }, combo.IsDropDownOpen, owner.OwnedWindows.Count, closed);
            combo.ClearValue(ItemsControl.ItemsPanelProperty);
            var restored = (explicitItem.VisualParent is StackPanel { Children.Count: ItemCount }, combo.IsDropDownOpen, owner.OwnedWindows.Count, closed);
            owner.Close();
            return (wrapped, docked, restored);
        });

        await Assert.That(result.wrapped).IsEqualTo((true, true, 1, 0));
        await Assert.That(result.docked).IsEqualTo((true, true, 1, 0));
        await Assert.That(result.restored).IsEqualTo((true, true, 1, 0));
    }

    /// <summary>Verifies the panel of the template keeps its background, and has none otherwise: the border of the theme template gives the drop-down its background.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PanelOfTheTemplateKeepsItsBackground()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (combo, explicitItem) = CreateCombo();
            FrameworkElementFactoryTypeRegistry.Register(typeof(WrapPanel));
            var factory = new FrameworkElementFactory(typeof(WrapPanel));
            factory.SetValue(Panel.BackgroundProperty, Brushes.Red);
            combo.ItemsPanel = new(factory);
            var owner = new Window { Content = combo };
            owner.Show();
            combo.IsDropDownOpen = true;
            var templated = ReferenceEquals((explicitItem.VisualParent as Panel)?.Background, Brushes.Red);
            combo.ItemsPanel = CreatePanelTemplate<WrapPanel>();
            var defaulted = (explicitItem.VisualParent as Panel)?.Background is null;
            owner.Close();
            return (templated, defaulted);
        });

        await Assert.That(result.templated).IsTrue();
        await Assert.That(result.defaulted).IsTrue();
    }

    /// <summary>Creates a combo box with two data items and one item that is its own container.</summary>
    /// <returns>The combo box and the explicit container.</returns>
    private static (ComboBox Combo, ComboBoxItem ExplicitItem) CreateCombo()
    {
        var combo = new ComboBox();
        var explicitItem = new ComboBoxItem { Content = "Third" };
        _ = combo.Items.Add(First);
        _ = combo.Items.Add(Second);
        _ = combo.Items.Add(explicitItem);
        return (combo, explicitItem);
    }

    /// <summary>Creates an items panel template whose root is a panel of a type.</summary>
    /// <typeparam name="T">The type of the panel.</typeparam>
    /// <returns>The template.</returns>
    private static ItemsPanelTemplate CreatePanelTemplate<T>()
        where T : Panel, new()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(T));
        return new(new(typeof(T)));
    }
}
