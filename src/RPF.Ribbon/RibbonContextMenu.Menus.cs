// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonContextMenu.cs.
using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the context menus a ribbon control gets when it has none of its own.</content>
public partial class RibbonContextMenu
{
    /// <summary>The path from the menu to a property of the ribbon of its placement target.</summary>
    private const string RibbonOfPlacementTargetPath = "(0).(1).(2)";

    /// <summary>The menu of a gallery, one for each thread.</summary>
    [ThreadStatic]
    private static RibbonContextMenu _galleryContextMenu;

    /// <summary>The menu of a control in the ribbon, one for each thread.</summary>
    [ThreadStatic]
    private static RibbonContextMenu _ribbonControlContextMenu;

    /// <summary>The menu of a control in the quick access toolbar, one for each thread.</summary>
    [ThreadStatic]
    private static RibbonContextMenu _qatControlContextMenu;

    /// <summary>The menu of the ribbon itself, one for each thread.</summary>
    [ThreadStatic]
    private static RibbonContextMenu _defaultRibbonClientAreaContextMenu;

    /// <summary>Chooses the context menu a ribbon control gets when it has none of its own.</summary>
    /// <param name="owner">The control.</param>
    /// <returns>The context menu; null for a control that cannot be added to the quick access toolbar directly.</returns>
    internal static RibbonContextMenu ChooseContextMenu(DependencyObject owner)
    {
        if (owner is Ribbon)
        {
            return GetDefaultRibbonClientAreaContextMenu();
        }

        if (!RibbonControlService.GetCanAddToQuickAccessToolBarDirectly(owner))
        {
            return null;
        }

        if (owner is RibbonGallery)
        {
            return GetGalleryContextMenu();
        }

        return RibbonControlService.GetIsInQuickAccessToolBar(owner) ? GetQATControlContextMenu() : GetRibbonControlContextMenu();
    }

    /// <summary>Gets the menu of the ribbon itself: where the quick access toolbar is shown, and minimizing the ribbon.</summary>
    /// <returns>The menu.</returns>
    private static RibbonContextMenu GetDefaultRibbonClientAreaContextMenu()
    {
        if (_defaultRibbonClientAreaContextMenu is not null)
        {
            return _defaultRibbonClientAreaContextMenu;
        }

        var menu = new RibbonContextMenu();
        _ = menu.Items.Add(GenerateQATPlacementMenuItem(menu));
        _ = menu.Items.Add(new RibbonSeparator());
        _ = menu.Items.Add(GenerateMinimizeTheRibbonItem(menu));
        return _defaultRibbonClientAreaContextMenu = menu;
    }

    /// <summary>Gets the menu of a control in the ribbon, which starts with adding the control to the quick access toolbar.</summary>
    /// <returns>The menu.</returns>
    private static RibbonContextMenu GetRibbonControlContextMenu() => _ribbonControlContextMenu ??= CreateControlContextMenu(false);

    /// <summary>Gets the menu of a control in the quick access toolbar, which starts with removing the control from it.</summary>
    /// <returns>The menu.</returns>
    private static RibbonContextMenu GetQATControlContextMenu() => _qatControlContextMenu ??= CreateControlContextMenu(true);

    /// <summary>Creates the menu of a control: adding it to or removing it from the quick access toolbar, where the toolbar is shown, and minimizing the ribbon.</summary>
    /// <param name="controlIsInQAT">Whether the control is in the quick access toolbar.</param>
    /// <returns>The menu.</returns>
    private static RibbonContextMenu CreateControlContextMenu(bool controlIsInQAT)
    {
        var menu = new RibbonContextMenu();
        _ = menu.Items.Add(GenerateAddToOrRemoveFromQATItem(controlIsInQAT, menu));
        _ = menu.Items.Add(new RibbonSeparator());
        _ = menu.Items.Add(GenerateQATPlacementMenuItem(menu));
        _ = menu.Items.Add(new RibbonSeparator());
        _ = menu.Items.Add(GenerateMinimizeTheRibbonItem(menu));
        return menu;
    }

    /// <summary>Gets the menu of a gallery, which adds the gallery to the quick access toolbar.</summary>
    /// <returns>The menu.</returns>
    private static RibbonContextMenu GetGalleryContextMenu()
    {
        if (_galleryContextMenu is not null)
        {
            return _galleryContextMenu;
        }

        var menu = new RibbonContextMenu();

        // Even for a gallery in the quick access toolbar, the item adds to the toolbar.
        var item = new RibbonMenuItem { Header = RibbonStrings.AddGalleryToQuickAccessToolBar, Command = RibbonCommands.AddToQuickAccessToolBarCommand };
        BindCommandTarget(item, menu);
        _ = menu.Items.Add(item);
        return _galleryContextMenu = menu;
    }

    /// <summary>Creates the item that adds the placement target to the quick access toolbar, or removes it from there.</summary>
    /// <param name="controlIsInQAT">Whether the control is in the quick access toolbar.</param>
    /// <param name="contextMenu">The menu.</param>
    /// <returns>The item.</returns>
    private static RibbonMenuItem GenerateAddToOrRemoveFromQATItem(bool controlIsInQAT, RibbonContextMenu contextMenu)
    {
        var item = new RibbonMenuItem
        {
            CanAddToQuickAccessToolBarDirectly = false,
            Header = controlIsInQAT ? RibbonStrings.RemoveFromQuickAccessToolBar : RibbonStrings.AddToQuickAccessToolBar,
            Command = controlIsInQAT ? RibbonCommands.RemoveFromQuickAccessToolBarCommand : RibbonCommands.AddToQuickAccessToolBarCommand,
        };
        BindCommandTarget(item, contextMenu);
        return item;
    }

    /// <summary>Creates the item that shows the quick access toolbar on the other side of the ribbon.</summary>
    /// <param name="contextMenu">The menu.</param>
    /// <returns>The item.</returns>
    private static RibbonMenuItem GenerateQATPlacementMenuItem(RibbonContextMenu contextMenu)
    {
        var item = new RibbonMenuItem { CanAddToQuickAccessToolBarDirectly = false };
        _ = item.SetBinding(HeaderedItemsControl.HeaderProperty, CreatePlacementTargetBinding(contextMenu, new PlacementTargetToQATPositionConverter(true)));
        _ = item.SetBinding(MenuItem.CommandProperty, CreatePlacementTargetBinding(contextMenu, new PlacementTargetToQATPositionConverter(false)));
        BindCommandTarget(item, contextMenu);
        return item;
    }

    /// <summary>Creates the item that minimizes the ribbon, checked while the ribbon is minimized.</summary>
    /// <param name="contextMenu">The menu.</param>
    /// <returns>The item.</returns>
    private static RibbonMenuItem GenerateMinimizeTheRibbonItem(RibbonContextMenu contextMenu)
    {
        var item = new RibbonMenuItem { CanAddToQuickAccessToolBarDirectly = false, Header = RibbonStrings.MinimizeTheRibbon };
        _ = item.SetBinding(MenuItem.IsCheckedProperty, new Binding { Source = contextMenu, Path = CreateIsMinimizedPath() });
        _ = item.SetBinding(
            MenuItem.CommandProperty,
            new Binding { Source = contextMenu, Path = CreateIsMinimizedPath(), Converter = new IsMinimizedToMinimizeOrMaximizeCommandConverter() });
        BindCommandTarget(item, contextMenu);
        return item;
    }

    /// <summary>Creates the path from the menu to whether the ribbon of its placement target is minimized.</summary>
    /// <returns>The path.</returns>
    private static PropertyPath CreateIsMinimizedPath() =>
        new(RibbonOfPlacementTargetPath, ContextMenuService.PlacementTargetProperty, RibbonControlService.RibbonProperty, Ribbon.IsMinimizedProperty);

    /// <summary>Creates a binding to the placement target of the menu.</summary>
    /// <param name="contextMenu">The menu.</param>
    /// <param name="converter">The converter of the binding, or null.</param>
    /// <returns>The binding.</returns>
    private static Binding CreatePlacementTargetBinding(RibbonContextMenu contextMenu, IValueConverter converter = null) =>
        new() { Source = contextMenu, Path = new(PlacementTargetProperty), Converter = converter };

    /// <summary>Makes the placement target of the menu the target of the command of an item.</summary>
    /// <param name="item">The item.</param>
    /// <param name="contextMenu">The menu.</param>
    private static void BindCommandTarget(RibbonMenuItem item, RibbonContextMenu contextMenu) =>
        _ = item.SetBinding(MenuItem.CommandTargetProperty, CreatePlacementTargetBinding(contextMenu));

    /// <summary>
    /// Tells from the placement target of the menu whether the item for the quick access toolbar shows it above or below the ribbon:
    /// as the header of the item, or as its command.
    /// </summary>
    /// <param name="header">Whether the converter gives the header of the item instead of its command.</param>
    private sealed class PlacementTargetToQATPositionConverter(bool header) : IValueConverter
    {
        /// <summary>Converts the placement target to the header or the command of the item.</summary>
        /// <param name="value">The placement target.</param>
        /// <param name="targetType">The type of the target property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>The header or the command.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var isBelow = value is DependencyObject target && RibbonControlService.GetRibbon(target) is { ShowQuickAccessToolBarOnTop: false };
            if (header)
            {
                return isBelow ? RibbonStrings.ShowQuickAccessToolBarAbove : RibbonStrings.ShowQuickAccessToolBarBelow;
            }

            return isBelow ? RibbonCommands.ShowQuickAccessToolBarAboveRibbonCommand : RibbonCommands.ShowQuickAccessToolBarBelowRibbonCommand;
        }

        /// <summary>Not supported.</summary>
        /// <param name="value">The value.</param>
        /// <param name="targetType">The type of the source property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>Nothing.</returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Gives the command that maximizes a minimized ribbon, and the one that minimizes any other.</summary>
    private sealed class IsMinimizedToMinimizeOrMaximizeCommandConverter : IValueConverter
    {
        /// <summary>Converts whether the ribbon is minimized to the command of the item.</summary>
        /// <param name="value">Whether the ribbon is minimized.</param>
        /// <param name="targetType">The type of the target property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>The command.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is true ? RibbonCommands.MaximizeRibbonCommand : RibbonCommands.MinimizeRibbonCommand;

        /// <summary>Not supported.</summary>
        /// <param name="value">The value.</param>
        /// <param name="targetType">The type of the source property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>Nothing.</returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
