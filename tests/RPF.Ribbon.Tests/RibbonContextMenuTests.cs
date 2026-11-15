// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the context menu of ribbon controls: the menus the controls get by default, its containers and its default style.</summary>
[NotInParallel]
public sealed class RibbonContextMenuTests
{
    /// <summary>The number of items in the menu of a control: two commands, where the toolbar is shown, and two separators.</summary>
    private const int ControlMenuItems = 5;

    /// <summary>The index of the item that says where the quick access toolbar is shown, in the menu of a control.</summary>
    private const int PlacementItem = 2;

    /// <summary>The index of the item that minimizes the ribbon, in the menu of a control.</summary>
    private const int MinimizeItem = 4;

    /// <summary>The side of the area a menu is laid out in.</summary>
    private const double MenuSize = 500;

    /// <summary>The space the shadow takes on the right and below the menu.</summary>
    private const double ShadowSize = 5;

    /// <summary>An item that is not its own container.</summary>
    private const string Item = "Paste";

    /// <summary>A label of a separator.</summary>
    private const string Label = "Clipboard";

    /// <summary>Verifies a ribbon button gets the menu of a ribbon control by default, and the menu of a toolbar control in the quick access toolbar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RibbonControlsGetADefaultMenu()
    {
        var button = Prepare(new RibbonButton());
        var menu = button.ContextMenu as RibbonContextMenu;
        var types = ItemTypes(menu);
        var add = menu?.Items[0] as RibbonMenuItem;
        var shared = ReferenceEquals(Prepare(new RibbonButton()).ContextMenu, menu);

        var inToolBar = new RibbonButton();
        SetService(inToolBar, "SetIsInQuickAccessToolBar", true);
        var toolBarMenu = Prepare(inToolBar).ContextMenu as RibbonContextMenu;
        var remove = toolBarMenu?.Items[0] as RibbonMenuItem;

        var own = new ContextMenu();
        var withOwn = Prepare(new RibbonButton { ContextMenu = own });
        var indirect = Prepare(new RibbonButton { CanAddToQuickAccessToolBarDirectly = false });

        await Assert.That(menu).IsNotNull();
        await Assert.That(types).IsEquivalentTo(
            [typeof(RibbonMenuItem), typeof(RibbonSeparator), typeof(RibbonMenuItem), typeof(RibbonSeparator), typeof(RibbonMenuItem)]);
        await Assert.That(add!.Header).IsEqualTo("_Add to Quick Access Toolbar");
        await Assert.That(add.Command).IsSameReferenceAs(RibbonCommands.AddToQuickAccessToolBarCommand);
        await Assert.That(add.CanAddToQuickAccessToolBarDirectly).IsFalse();
        await Assert.That(shared).IsTrue();
        await Assert.That(toolBarMenu).IsNotNull();
        await Assert.That(ReferenceEquals(toolBarMenu, menu)).IsFalse();
        await Assert.That(toolBarMenu!.Items.Count).IsEqualTo(ControlMenuItems);
        await Assert.That(remove!.Header).IsEqualTo("_Remove from Quick Access Toolbar");
        await Assert.That(remove.Command).IsSameReferenceAs(RibbonCommands.RemoveFromQuickAccessToolBarCommand);
        await Assert.That(withOwn.ContextMenu).IsSameReferenceAs(own);
        await Assert.That(indirect.ContextMenu).IsNull();
    }

    /// <summary>Verifies the items of a default menu follow the placement target: it is the target of their commands, and its ribbon decides their text and command.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task DefaultMenuItemsFollowThePlacementTarget() => RibbonTabScene.OnFreshThread(static async () =>
    {
        // A ribbon can be minimized only when its tabs are generated.
        using var scene = RibbonScene.Create(new RibbonTab());
        var ribbon = scene.Ribbon;
        var button = Prepare(new RibbonButton());
        SetService(button, "SetRibbon", ribbon);
        var menu = (RibbonContextMenu)button.ContextMenu!;
        var placement = (RibbonMenuItem)menu.Items[PlacementItem]!;
        var minimize = (RibbonMenuItem)menu.Items[MinimizeItem]!;

        menu.PlacementTarget = button;
        var onTop = (placement.Header, placement.Command, placement.CommandTarget);
        var maximized = (minimize.Header, minimize.IsChecked, minimize.Command, minimize.CommandTarget);
        ribbon.IsMinimized = true;
        var minimized = (minimize.IsChecked, minimize.Command);

        var below = new WpfRibbon { ShowQuickAccessToolBarOnTop = false };
        var other = Prepare(new RibbonButton());
        SetService(other, "SetRibbon", below);
        menu.PlacementTarget = other;
        var atBottom = (placement.Header, placement.Command, placement.CommandTarget);
        var notMinimized = (minimize.IsChecked, minimize.Command);
        menu.PlacementTarget = null;

        await Assert.That(onTop).IsEqualTo(("_Show Quick Access Toolbar below the Ribbon", RibbonCommands.ShowQuickAccessToolBarBelowRibbonCommand, button));
        await Assert.That(maximized).IsEqualTo(("Mi_nimize the Ribbon", false, RibbonCommands.MinimizeRibbonCommand, button));
        await Assert.That(minimized).IsEqualTo((true, RibbonCommands.MaximizeRibbonCommand));
        await Assert.That(atBottom).IsEqualTo(("_Show Quick Access Toolbar above the Ribbon", RibbonCommands.ShowQuickAccessToolBarAboveRibbonCommand, other));
        await Assert.That(notMinimized).IsEqualTo((false, RibbonCommands.MinimizeRibbonCommand));
    });

    /// <summary>Verifies the ribbon itself gets a menu without the quick access toolbar command, and a gallery one that adds the gallery.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RibbonAndGalleryGetTheirOwnMenus()
    {
        var choose = typeof(RibbonContextMenu).GetMethod("ChooseContextMenu", BindingFlags.NonPublic | BindingFlags.Static)!;
        var ribbonMenu = (RibbonContextMenu)choose.Invoke(null, [new WpfRibbon()])!;
        var ribbonTypes = ItemTypes(ribbonMenu);
        var gallery = new RibbonGallery();
        RibbonControlService.SetCanAddToQuickAccessToolBarDirectly(gallery, true);
        var galleryMenu = (RibbonContextMenu)choose.Invoke(null, [gallery])!;
        var addGallery = (RibbonMenuItem)galleryMenu.Items[0]!;
        var none = choose.Invoke(null, [new Button()]);

        await Assert.That(ribbonTypes).IsEquivalentTo([typeof(RibbonMenuItem), typeof(RibbonSeparator), typeof(RibbonMenuItem)]);
        await Assert.That(((RibbonMenuItem)ribbonMenu.Items[^1]!).Header).IsEqualTo("Mi_nimize the Ribbon");
        await Assert.That(galleryMenu.Items.Count).IsEqualTo(1);
        await Assert.That(addGallery.Header).IsEqualTo("_Add gallery to Quick Access Toolbar");
        await Assert.That(addGallery.Command).IsSameReferenceAs(RibbonCommands.AddToQuickAccessToolBarCommand);
        await Assert.That(none).IsNull();
    }

    /// <summary>
    /// Verifies the menu hosts its items in a ribbon menu items panel, shows other items in ribbon menu items, and counts the galleries
    /// among its items.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ContainersAreRibbonMenuItemsInARibbonMenuItemsPanel()
    {
        var own = new RibbonMenuItem();
        var gallery = new RibbonGallery();
        var menu = new RibbonContextMenu();
        _ = menu.Items.Add(Item);
        _ = menu.Items.Add(own);
        _ = menu.Items.Add(gallery);
        _ = Prepare(menu);
        var container = menu.ItemContainerGenerator.ContainerFromIndex(0);
        var ownContainer = menu.ItemContainerGenerator.ContainerFromIndex(1);
        var host = VisualTreeHelper.GetParent(own);
        var hasGallery = menu.HasGallery;
        var scrollBars = Find<ScrollViewer>(menu, "SubMenuScrollViewer").VerticalScrollBarVisibility;
        menu.Items.Remove(gallery);
        _ = menu.ItemContainerGenerator.ContainerFromIndex(0);
        var hasGalleryAfter = menu.HasGallery;

        await Assert.That(container).IsTypeOf<RibbonMenuItem>();
        await Assert.That(ownContainer).IsSameReferenceAs(own);
        await Assert.That(host).IsTypeOf<RibbonMenuItemsPanel>();
        await Assert.That(hasGallery).IsTrue();
        await Assert.That(scrollBars).IsEqualTo(ScrollBarVisibility.Disabled);
        await Assert.That(hasGalleryAfter).IsFalse();
        await Assert.That(RibbonContextMenu.HasGalleryProperty.ReadOnly).IsTrue();
    }

    /// <summary>Verifies a separator in the menu takes the separator style of the menu: a line beside the icon column, or its label on the colors of the ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SeparatorsTakeTheStyleOfTheMenu()
    {
        var ribbon = new WpfRibbon { Background = Brushes.SteelBlue, BorderBrush = Brushes.Navy };
        var target = new Button();
        SetRibbon(target, ribbon);
        var line = new RibbonSeparator();
        var labelled = new RibbonSeparator { Label = Label };
        var menu = new RibbonContextMenu { PlacementTarget = target };
        _ = menu.Items.Add(line);
        _ = menu.Items.Add(labelled);
        _ = Prepare(menu);
        _ = menu.ItemContainerGenerator.ContainerFromIndex(0);
        _ = line.ApplyTemplate();
        _ = labelled.ApplyTemplate();
        var lineStyle = (line.Style is not null, line.OverridesDefaultStyle, line.Focusable, line.BorderBrush, line.Background);
        var lineRoot = line.Template?.FindName(nameof(Line), line) as Line;
        var sideBar = line.Template?.FindName("SideBarBorder", line) as Border;
        var text = labelled.Template?.FindName("Text", labelled) as TextBlock;
        var labelBorder = labelled.Template?.FindName("MainBorder", labelled) as Border;

        await Assert.That(lineStyle).IsEqualTo((true, true, false, (Brush)Brushes.Navy, (Brush)Brushes.SteelBlue));
        await Assert.That(lineRoot).IsNotNull();
        await Assert.That(lineRoot!.Stroke).IsSameReferenceAs(Brushes.Navy);
        await Assert.That(sideBar!.Background).IsSameReferenceAs(Brushes.SteelBlue);
        await Assert.That(text).IsNotNull();
        await Assert.That(text!.Text).IsEqualTo(Label);
        await Assert.That(labelled.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(labelBorder!.BorderBrush).IsSameReferenceAs(Brushes.Navy);
    }

    /// <summary>Verifies the default style: a transparent menu whose template shows the colors of the ribbon of the placement target, with a shadow when asked for.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleShowsTheColorsOfTheRibbon()
    {
        var ribbon = new WpfRibbon { Background = Brushes.SteelBlue, BorderBrush = Brushes.Navy };
        var target = new Button();
        SetRibbon(target, ribbon);
        var menu = Prepare(new RibbonContextMenu { PlacementTarget = target, HasDropShadow = false });

        // The scroll viewer of the menu has a template of its own, which a layout pass applies.
        menu.Measure(new(MenuSize, MenuSize));
        menu.Arrange(new(0, 0, MenuSize, MenuSize));
        var border = Find<Border>(menu, "PART_ResizeBorder");
        var shadow = Find<SystemDropShadowChrome>(menu, "Shadow");
        var plain = (menu.Background, menu.BorderBrush, menu.BorderThickness, shadow.Margin, shadow.Color);
        var colors = (border.Background, border.BorderBrush, border.BorderThickness);
        var opaqueRect = Find<Rectangle>(menu, "OpaqueRect");
        var opaque = opaqueRect.Fill;
        var keptInPlace = Canvas.GetTop(opaqueRect);
        var scrollViewer = Find<ScrollViewer>(menu, "SubMenuScrollViewer");
        var scrollBars = (scrollViewer.HorizontalScrollBarVisibility, scrollViewer.VerticalScrollBarVisibility);
        var scrollsWithButtons = scrollViewer.Template is not null;
        menu.HasDropShadow = true;
        var shadowed = (shadow.Margin, shadow.Color);

        await Assert.That(plain).IsEqualTo(((Brush)Brushes.Transparent, (Brush)Brushes.Transparent, new Thickness(1), default(Thickness), Colors.Transparent));
        await Assert.That(colors).IsEqualTo(((Brush)Brushes.SteelBlue, (Brush)Brushes.Navy, new Thickness(1)));
        await Assert.That(opaque).IsSameReferenceAs(Brushes.SteelBlue);
        await Assert.That(keptInPlace).IsEqualTo(0);
        await Assert.That(scrollBars).IsEqualTo((ScrollBarVisibility.Hidden, ScrollBarVisibility.Auto));
        await Assert.That(scrollsWithButtons).IsTrue();
        await Assert.That(shadowed).IsEqualTo((new Thickness(0, 0, ShadowSize, ShadowSize), Color.FromArgb(0x71, 0x00, 0x00, 0x00)));
    }

    /// <summary>Verifies a container template gives the container of an item, and one whose root cannot be a container of the menu is rejected.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ContainerTemplatesGiveTheContainers()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(RibbonSeparator));
        FrameworkElementFactoryTypeRegistry.Register(typeof(Button));
        var menu = new RibbonContextMenu { UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(typeof(RibbonSeparator)) };
        _ = menu.Items.Add(Item);
        var container = menu.ItemContainerGenerator.ContainerFromIndex(0);
        var rejecting = new RibbonContextMenu { UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(typeof(Button)) };
        _ = rejecting.Items.Add(Item);
        string? message = null;
        try
        {
            _ = rejecting.ItemContainerGenerator.ContainerFromIndex(0);
        }
        catch (InvalidOperationException exception)
        {
            message = exception.Message;
        }

        await Assert.That(container).IsTypeOf<RibbonSeparator>();
        await Assert.That(message).IsNotNull();
        await Assert.That(message!).StartsWith("'RibbonContextMenu' can only host a RibbonMenuItem, RibbonSplitMenuItem, RibbonGallery or RibbonSeparator.");
    }

    /// <summary>Lists the types of the items of a menu.</summary>
    /// <param name="menu">The menu, or null.</param>
    /// <returns>The types, in the order of the items.</returns>
    private static List<Type> ItemTypes(RibbonContextMenu? menu)
    {
        List<Type> types = [];
        if (menu is null)
        {
            return types;
        }

        foreach (var item in menu.Items)
        {
            types.Add(item!.GetType());
        }

        return types;
    }

    /// <summary>Activates the default style of a control and applies its template.</summary>
    /// <typeparam name="T">The type of the control.</typeparam>
    /// <param name="control">The control to prepare.</param>
    /// <returns>The same control, with its template applied.</returns>
    private static T Prepare<T>(T control)
        where T : Control
    {
        control.UpdateDefaultStyle();
        _ = control.ApplyTemplate();
        return control;
    }

    /// <summary>Finds a named element of the template of a control.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="control">The control.</param>
    /// <param name="name">The name of the element.</param>
    /// <returns>The element.</returns>
    private static T Find<T>(Control control, string name)
        where T : FrameworkElement => (T)control.Template!.FindName(name, control)!;

    /// <summary>Sets a read-only property of the ribbon control service.</summary>
    /// <param name="element">The element.</param>
    /// <param name="setter">The name of the setter.</param>
    /// <param name="value">The value.</param>
    private static void SetService(DependencyObject element, string setter, object value) =>
        _ = typeof(RibbonControlService).GetMethod(setter, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element, value]);

    /// <summary>Makes an element part of a ribbon.</summary>
    /// <param name="element">The element.</param>
    /// <param name="ribbon">The ribbon.</param>
    private static void SetRibbon(DependencyObject element, WpfRibbon ribbon) => SetService(element, nameof(SetRibbon), ribbon);

    /// <summary>A selector that gives every item a container template with a root of one type.</summary>
    /// <param name="rootType">The type of the root.</param>
    private sealed class FixedSelector(Type rootType) : ItemContainerTemplateSelector
    {
        /// <inheritdoc/>
        public override DataTemplate SelectTemplate(object item, ItemsControl parentItemsControl)
        {
            var template = new DataTemplate { VisualTree = new(rootType) };
            template.Seal();
            return template;
        }
    }
}
