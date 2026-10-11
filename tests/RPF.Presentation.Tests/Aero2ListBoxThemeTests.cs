// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="ListBox"/> and <see cref="ListBoxItem"/> from the Aero2 theme dictionary: the template trees, the
/// values the styles set, the triggers of both templates and the drawing.
/// </summary>
[NotInParallel]
public sealed class Aero2ListBoxThemeTests
{
    /// <summary>The name of the border of both templates.</summary>
    private const string BorderName = "Bd";

    /// <summary>The background of a list box and of a disabled list box.</summary>
    private const string White = "#FFFFFFFF";

    /// <summary>The border of a list box.</summary>
    private const string StaticBorder = "#FFABADB3";

    /// <summary>The border of a disabled list box.</summary>
    private const string DisabledBorder = "#FFD9D9D9";

    /// <summary>The background of an item under the mouse.</summary>
    private const string MouseOverBackground = "#1F26A0DA";

    /// <summary>The border of an item under the mouse.</summary>
    private const string MouseOverBorder = "#A826A0DA";

    /// <summary>The background of a selected item while the selection is active.</summary>
    private const string ActiveBackground = "#3D26A0DA";

    /// <summary>The border of a selected item while the selection is active.</summary>
    private const string ActiveBorder = "#FF26A0DA";

    /// <summary>The background of a selected item while the selection is inactive.</summary>
    private const string InactiveBackground = "#3DDADADA";

    /// <summary>The border of a selected item while the selection is inactive.</summary>
    private const string InactiveBorder = "#FFDADADA";

    /// <summary>The padding of the border of the list box template.</summary>
    private const double BoxPadding = 1;

    /// <summary>The horizontal padding of an item.</summary>
    private const double ItemPaddingX = 4;

    /// <summary>The margin of the focus rectangle of an item.</summary>
    private const double FocusMargin = 2;

    /// <summary>The side of the button that takes the focus away from the list box.</summary>
    private const double ProbeSize = 10;

    /// <summary>The items of the probes.</summary>
    private static readonly string[] Items = ["one", "two", "three"];

    /// <summary>A list box has a border around a scroll viewer that holds the items presenter, from the theme template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ListBoxTemplateIsABorderAroundAScrollViewerOfTheItems()
    {
        var list = CreateList();
        var border = (Border)VisualTreeHelper.GetChild(list, 0);
        var viewer = (ScrollViewer)border.Child;

        await Assert.That(DependencyPropertyHelper.GetValueSource(list, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(border.Name).IsEqualTo(BorderName);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(border.Padding).IsEqualTo(new(BoxPadding));
        await Assert.That(Aero2ButtonThemeTests.ColorOf(border.Background)).IsEqualTo(White);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(border.BorderBrush)).IsEqualTo(StaticBorder);
        await Assert.That(border.BorderThickness).IsEqualTo(new(1));
        await Assert.That(viewer.Focusable).IsFalse();
        await Assert.That(viewer.Content).IsTypeOf<ItemsPresenter>();
        await Assert.That(((ItemsPresenter)viewer.Content).TemplatedParent).IsSameReferenceAs(list);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(0)).IsNotNull();
    }

    /// <summary>The style gives the list box its colors, the scrolling settings and the centered content alignment.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ListBoxStyleSetsTheThemeValues()
    {
        var list = CreateList();
        var viewer = ThemeTemplateTree.FindDescendant<ScrollViewer>(list)!;

        await Assert.That(Aero2ButtonThemeTests.ColorOf(list.Background)).IsEqualTo(White);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(list.BorderBrush)).IsEqualTo(StaticBorder);
        await Assert.That(list.BorderThickness).IsEqualTo(new(1));
        await Assert.That(list.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(ScrollViewer.GetHorizontalScrollBarVisibility(list)).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(ScrollViewer.GetVerticalScrollBarVisibility(list)).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(ScrollViewer.GetCanContentScroll(list)).IsTrue();
        await Assert.That(ScrollViewer.GetPanningMode(list)).IsEqualTo(PanningMode.Both);
        await Assert.That(Stylus.GetIsFlicksEnabled(list)).IsFalse();
        await Assert.That(list.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(viewer.CanContentScroll).IsTrue();
        await Assert.That(viewer.HorizontalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(viewer.VerticalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(viewer.PanningMode).IsEqualTo(PanningMode.Both);
    }

    /// <summary>The template gives the scroll viewer the padding of the list box and the border its own border values.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ListBoxPaddingGoesToTheScrollViewer()
    {
        var list = CreateList();
        list.Padding = new(ItemPaddingX);
        list.BorderBrush = Brushes.Red;
        var border = Aero2ButtonThemeTests.Part<Border>(list, BorderName);
        var viewer = ThemeTemplateTree.FindDescendant<ScrollViewer>(list)!;

        await Assert.That(viewer.Padding).IsEqualTo(new(ItemPaddingX));
        await Assert.That(border.BorderBrush).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>A disabled list box has the white background and the light gray border of the theme; enabling it restores the normal brushes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledListBoxHasTheDisabledBrushes()
    {
        var list = CreateList();
        var border = Aero2ButtonThemeTests.Part<Border>(list, BorderName);
        list.IsEnabled = false;
        var disabled = (Aero2ButtonThemeTests.ColorOf(border.Background), Aero2ButtonThemeTests.ColorOf(border.BorderBrush));
        list.IsEnabled = true;
        var enabled = (Aero2ButtonThemeTests.ColorOf(border.Background), Aero2ButtonThemeTests.ColorOf(border.BorderBrush));

        await Assert.That(disabled).IsEqualTo((White, DisabledBorder));
        await Assert.That(enabled).IsEqualTo((White, StaticBorder));
    }

    /// <summary>A grouped list box that does not virtualize its groups turns content scrolling off; virtualizing them turns it on again.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GroupingWithoutVirtualizationTurnsContentScrollingOff()
    {
        var view = new ListCollectionView(Items);
        var list = new ListBox { ItemsSource = view };
        _ = Aero2ButtonThemeTests.Host(list);
        ItemsLayout.Run(list);
        var viewer = ThemeTemplateTree.FindDescendant<ScrollViewer>(list)!;
        var ungrouped = (ScrollViewer.GetCanContentScroll(list), viewer.CanContentScroll);

        view.GroupDescriptions.Add(new PropertyGroupDescription(string.Empty));
        ItemsLayout.Run(list);
        var grouped = (ScrollViewer.GetCanContentScroll(list), viewer.CanContentScroll);
        VirtualizingPanel.SetIsVirtualizingWhenGrouping(list, true);
        ItemsLayout.Run(list);
        var virtualized = (ScrollViewer.GetCanContentScroll(list), viewer.CanContentScroll);

        await Assert.That(ungrouped).IsEqualTo((true, true));
        await Assert.That(grouped).IsEqualTo((false, false));
        await Assert.That(virtualized).IsEqualTo((true, true));
    }

    /// <summary>A list box item has a border with padding around a content presenter that follows the content alignments of the list box.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemTemplateIsABorderAroundThePresenter()
    {
        var list = CreateList();
        list.HorizontalContentAlignment = HorizontalAlignment.Right;
        ItemsLayout.Run(list);
        var item = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0)!;
        var border = (Border)VisualTreeHelper.GetChild(item, 0);
        var presenter = (ContentPresenter)border.Child;

        await Assert.That(DependencyPropertyHelper.GetValueSource(item, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(border.Name).IsEqualTo(BorderName);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(border.Padding).IsEqualTo(new(ItemPaddingX, 1, ItemPaddingX, 1));
        await Assert.That(border.BorderThickness).IsEqualTo(new(1));
        await Assert.That(item.SnapsToDevicePixels).IsTrue();
        await Assert.That(item.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(item.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That((presenter.HorizontalAlignment, presenter.VerticalAlignment)).IsEqualTo((HorizontalAlignment.Right, VerticalAlignment.Center));
        await Assert.That(presenter.SnapsToDevicePixels).IsTrue();
        await Assert.That(Aero2ButtonThemeTests.FocusRectangleMargin(item.FocusVisualStyle)).IsEqualTo(new(FocusMargin));
    }

    /// <summary>An item under the mouse has the light blue brushes of the theme; leaving restores the transparent ones.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HoveringAnItemGivesItTheMouseOverBrushes()
    {
        var list = CreateList();
        var item = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0)!;
        var border = Aero2ButtonThemeTests.Part<Border>(item, BorderName);
        var inside = new Point(1, 1);
        item.DispatchPointerMoved(inside);
        var hover = (Aero2ButtonThemeTests.ColorOf(border.Background), Aero2ButtonThemeTests.ColorOf(border.BorderBrush));
        item.DispatchPointerExited(new(-1, -1));
        new StackPanel().DispatchPointerMoved(inside);

        await Assert.That(hover).IsEqualTo((MouseOverBackground, MouseOverBorder));
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
    }

    /// <summary>A selected item of a list box that does not have the keyboard focus has the gray brushes of an inactive selection.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectedItemOfAnInactiveSelectionHasTheGrayBrushes()
    {
        var list = CreateList();
        list.SelectedIndex = 0;
        var item = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0)!;
        var border = Aero2ButtonThemeTests.Part<Border>(item, BorderName);

        await Assert.That(item.IsSelected).IsTrue();
        await Assert.That(Selector.GetIsSelectionActive(item)).IsFalse();
        await Assert.That((Aero2ButtonThemeTests.ColorOf(border.Background), Aero2ButtonThemeTests.ColorOf(border.BorderBrush)))
            .IsEqualTo((InactiveBackground, InactiveBorder));
    }

    /// <summary>A selected item of a list box that has the keyboard focus has the blue brushes of an active selection; losing the focus grays them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectedItemOfAnActiveSelectionHasTheBlueBrushes()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var list = new ListBox { ItemsSource = Items };
            list.SelectedIndex = 0;
            var other = new Button { Width = ProbeSize, Height = ProbeSize };
            var panel = new StackPanel();
            _ = panel.Children.Add(list);
            _ = panel.Children.Add(other);
            var owner = new Window { Content = panel };
            owner.Show();
            ItemsLayout.Run(list);
            var item = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0)!;
            var border = Aero2ButtonThemeTests.Part<Border>(item, BorderName);
            var focused = item.Focus();
            var active = (Aero2ButtonThemeTests.ColorOf(border.Background), Aero2ButtonThemeTests.ColorOf(border.BorderBrush), list.IsKeyboardFocusWithin);
            var moved = other.Focus();
            var inactive = (Aero2ButtonThemeTests.ColorOf(border.Background), Aero2ButtonThemeTests.ColorOf(border.BorderBrush), list.IsKeyboardFocusWithin);
            owner.Close();
            return (focused, active, moved, inactive);
        });

        await Assert.That(result.focused).IsTrue();
        await Assert.That(result.active).IsEqualTo((ActiveBackground, ActiveBorder, true));
        await Assert.That(result.moved).IsTrue();
        await Assert.That(result.inactive).IsEqualTo((InactiveBackground, InactiveBorder, false));
    }

    /// <summary>A disabled item has the gray text color of the system on its border, which its content inherits.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledItemHasTheGrayTextBrush()
    {
        var list = CreateList();
        var item = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0)!;
        var border = Aero2ButtonThemeTests.Part<Border>(item, BorderName);
        var enabled = border.GetValue(TextElement.ForegroundProperty);
        item.IsEnabled = false;
        var disabled = border.GetValue(TextElement.ForegroundProperty);
        item.IsEnabled = true;

        await Assert.That(enabled).IsNotSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(disabled).IsSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(border.GetValue(TextElement.ForegroundProperty)).IsNotSameReferenceAs(SystemColors.GrayTextBrush);
    }

    /// <summary>The list box and its item draw only what the borders of their templates draw: the white box and the hover brushes of the item.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ListBoxAndItemRenderTheBordersOfTheirTemplates()
    {
        var list = CreateList();
        var item = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0)!;
        var box = Aero2ButtonThemeTests.Part<Border>(list, BorderName);
        var itemBorder = Aero2ButtonThemeTests.Part<Border>(item, BorderName);
        using var own = new DrawingRecorder();
        list.RenderDrawing(own);
        item.RenderDrawing(own);
        var normalBox = Aero2ButtonThemeTests.Record(box);
        var normalItem = Aero2ButtonThemeTests.Record(itemBorder);
        item.DispatchPointerMoved(new(1, 1));
        var hoverItem = Aero2ButtonThemeTests.Record(itemBorder);
        item.DispatchPointerExited(new(-1, -1));
        new StackPanel().DispatchPointerMoved(new(1, 1));

        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That((normalBox.Background, normalBox.Pen, normalBox.Thickness)).IsEqualTo((White, StaticBorder, 1.0));
        await Assert.That(normalItem.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.Transparent));
        await Assert.That((hoverItem.Background, hoverItem.Pen)).IsEqualTo((MouseOverBackground, MouseOverBorder));
    }

    /// <summary>Creates a list box of three items, laid out so that its containers exist.</summary>
    /// <returns>The list box.</returns>
    private static ListBox CreateList()
    {
        var list = new ListBox { ItemsSource = Items };
        var host = new StackPanel();
        _ = host.Children.Add(list);
        ItemsLayout.Run(list);
        return list;
    }
}
#endif
