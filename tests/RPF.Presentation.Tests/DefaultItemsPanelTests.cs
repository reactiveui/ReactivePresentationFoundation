// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the menu and the status bar host their items in the panels WPF gives them by default.</summary>
[NotInParallel]
public sealed class DefaultItemsPanelTests
{
    /// <summary>The width of each item.</summary>
    private const double ItemWidth = 60;

    /// <summary>The height of each item.</summary>
    private const double ItemHeight = 20;

    /// <summary>A width in which two items fit in one row and a third does not.</summary>
    private const double NarrowWidth = 150;

    /// <summary>The width the status bar is arranged in.</summary>
    private const double BarWidth = 300;

    /// <summary>The height available to a layout pass.</summary>
    private const double Available = 200;

    /// <summary>The number of items.</summary>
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

    /// <summary>Verifies the items of a menu are in a wrap panel and continue on a second row when one row is too narrow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuWrapsItsItems()
    {
        var menu = new Menu();
        var items = new MenuItem[ItemCount];
        for (var index = 0; index < ItemCount; index++)
        {
            items[index] = new() { Width = ItemWidth, Height = ItemHeight };
            _ = menu.Items.Add(items[index]);
        }

        menu.Measure(new(NarrowWidth, Available));
        menu.Arrange(new(0, 0, NarrowWidth, menu.DesiredSize.Height));
        var host = items[0].VisualParent;
        var first = items[0].TranslatePoint(default, menu);
        var last = items[ItemCount - 1].TranslatePoint(default, menu);
        var isDefault = ReferenceEquals(menu.ItemsPanel, ItemsControl.ItemsPanelProperty.GetMetadata(typeof(Menu)).DefaultValue);

        await Assert.That(host).IsTypeOf<WrapPanel>();
        await Assert.That(isDefault).IsTrue();
        await Assert.That(last.Y - first.Y).IsEqualTo(ItemHeight);
        await Assert.That(last.X).IsEqualTo(first.X);
    }

    /// <summary>Verifies the items of a status bar are docked from the left and the last one fills the room that is left.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StatusBarDocksItsItems()
    {
        var bar = new StatusBar();
        var items = new StatusBarItem[ItemCount];
        for (var index = 0; index < ItemCount; index++)
        {
            items[index] = new() { MinWidth = ItemWidth, Height = ItemHeight };
            _ = bar.Items.Add(items[index]);
        }

        bar.Measure(new(BarWidth, Available));
        bar.Arrange(new(0, 0, BarWidth, bar.DesiredSize.Height));
        var host = items[0].VisualParent as FrameworkElement;
        var hostWidth = host?.ActualWidth ?? 0;
        var widths = (items[0].ActualWidth, items[1].ActualWidth, items[ItemCount - 1].ActualWidth);

        await Assert.That(host).IsTypeOf<DockPanel>();
        await Assert.That(widths.Item1).IsEqualTo(ItemWidth);
        await Assert.That(widths.Item2).IsEqualTo(ItemWidth);
        await Assert.That(widths.Item3).IsEqualTo(hostWidth - (ItemWidth * (ItemCount - 1)));
        await Assert.That(widths.Item3).IsGreaterThan(ItemWidth);
    }

    /// <summary>Verifies an items panel that is set replaces the default panel of both controls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnItemsPanelThatIsSetReplacesTheDefault()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(StackPanel));
        var menuItem = new MenuItem();
        var menu = new Menu { ItemsPanel = new(new(typeof(StackPanel))) };
        _ = menu.Items.Add(menuItem);
        var barItem = new StatusBarItem();
        var bar = new StatusBar { ItemsPanel = new(new(typeof(StackPanel))) };
        _ = bar.Items.Add(barItem);
        menu.Measure(new(Available, Available));
        bar.Measure(new(Available, Available));

        await Assert.That(menuItem.VisualParent).IsTypeOf<StackPanel>();
        await Assert.That(barItem.VisualParent).IsTypeOf<StackPanel>();
    }
}
