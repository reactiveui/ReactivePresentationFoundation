// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonWindow.cs.
using System.Windows.Input;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>A window that lets the ribbon draw onto its non-client area, to overdraw the application menu and the contextual tab groups.</summary>
[TemplatePart(Name = ClientAreaBorderTemplateName, Type = typeof(Border))]
[TemplatePart(Name = IconTemplateName, Type = typeof(Image))]
public partial class RibbonWindow : Window
{
    /// <summary>The name of the image that shows the icon of the window.</summary>
    private const string IconTemplateName = "PART_Icon";

    /// <summary>The name of the border that hosts the client content of the window and positions the system menu.</summary>
    private const string ClientAreaBorderTemplateName = "PART_ClientAreaBorder";

    /// <summary>The click count of a click that shows the system menu.</summary>
    private const int SingleClick = 1;

    /// <summary>The click count of a click that closes the window.</summary>
    private const int DoubleClick = 2;

    /// <summary>The image that shows the icon of the window.</summary>
    private Image _icon;

    /// <summary>The border that hosts the client content of the window.</summary>
    private Border _clientAreaBorder;

    /// <summary>Initializes static members of the <see cref="RibbonWindow"/> class.</summary>
    static RibbonWindow()
    {
        var ownerType = typeof(RibbonWindow);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));

        // The title metadata is overridden to receive change notifications, which the ribbon of the window coerces its own title from.
        TitleProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(string.Empty, OnTitleChangedCallback));

        CommandManager.RegisterClassCommandBinding(ownerType, new(SystemCommands.MinimizeWindowCommand, MinimizeWindowExecuted, MinimizeWindowCanExecute));
        CommandManager.RegisterClassCommandBinding(ownerType, new(SystemCommands.MaximizeWindowCommand, MaximizeWindowExecuted, MaximizeWindowCanExecute));
        CommandManager.RegisterClassCommandBinding(ownerType, new(SystemCommands.RestoreWindowCommand, RestoreWindowExecuted, RestoreWindowCanExecute));
        CommandManager.RegisterClassCommandBinding(ownerType, new(SystemCommands.CloseWindowCommand, CloseWindowExecuted, AlwaysCanExecute));
        CommandManager.RegisterClassCommandBinding(ownerType, new(SystemCommands.ShowSystemMenuCommand, SystemMenuExecuted, AlwaysCanExecute));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Occurs when the title of the window changes.</summary>
    internal event EventHandler TitleChanged;

    /// <summary>Finds the image of the icon and the border of the client area in the template, and hooks up the clicks on the icon.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        UnhookIcon();
        _icon = GetTemplateChild(IconTemplateName) as Image;
        HookIcon();
        _clientAreaBorder = GetTemplateChild(ClientAreaBorderTemplateName) as Border;
    }

    /// <summary>Lets the ribbon of the window propagate its window icon visibility to the icon of the window.</summary>
    /// <param name="newVisibility">The visibility of the icon.</param>
    internal void ChangeIconVisibility(Visibility newVisibility)
    {
        _icon?.Visibility = newVisibility;
    }

    /// <summary>Raises <see cref="TitleChanged"/> when the title of a ribbon window changed.</summary>
    /// <param name="d">The window.</param>
    /// <param name="e">The change.</param>
    private static void OnTitleChangedCallback(DependencyObject d, DependencyPropertyChangedEventArgs e) => (d as RibbonWindow)?.OnTitleChanged(null);

    /// <summary>Allows the minimize command while the window is not minimized.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="args">The event data.</param>
    private static void MinimizeWindowCanExecute(object sender, CanExecuteRoutedEventArgs args) =>
        args.CanExecute |= sender is RibbonWindow { WindowState: not WindowState.Minimized };

    /// <summary>Minimizes the window.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="args">The event data.</param>
    private static void MinimizeWindowExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        if (sender is not RibbonWindow window)
        {
            return;
        }

        SystemCommands.MinimizeWindow(window);
        args.Handled = true;
    }

    /// <summary>Allows the maximize command while the window is not maximized.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="args">The event data.</param>
    private static void MaximizeWindowCanExecute(object sender, CanExecuteRoutedEventArgs args) =>
        args.CanExecute |= sender is RibbonWindow { WindowState: not WindowState.Maximized };

    /// <summary>Maximizes the window.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="args">The event data.</param>
    private static void MaximizeWindowExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        if (sender is not RibbonWindow window)
        {
            return;
        }

        SystemCommands.MaximizeWindow(window);
        args.Handled = true;
    }

    /// <summary>Allows the restore command while the window is not in its normal state.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="args">The event data.</param>
    private static void RestoreWindowCanExecute(object sender, CanExecuteRoutedEventArgs args) =>
        args.CanExecute |= sender is RibbonWindow { WindowState: not WindowState.Normal };

    /// <summary>Restores the window.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="args">The event data.</param>
    private static void RestoreWindowExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        if (sender is not RibbonWindow window)
        {
            return;
        }

        SystemCommands.RestoreWindow(window);
        args.Handled = true;
    }

    /// <summary>Always allows the close command and the command that shows the system menu.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="args">The event data.</param>
    private static void AlwaysCanExecute(object sender, CanExecuteRoutedEventArgs args) => args.CanExecute = true;

    /// <summary>Closes the window.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="args">The event data.</param>
    private static void CloseWindowExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        if (sender is not RibbonWindow window)
        {
            return;
        }

        SystemCommands.CloseWindow(window);
        args.Handled = true;
    }

    /// <summary>
    /// Shows the system menu at the pointer for a right click, whose mouse event is the parameter of the command, and in the top left
    /// corner of the client area for a left click.
    /// </summary>
    /// <param name="sender">The window.</param>
    /// <param name="args">The event data.</param>
    private static void SystemMenuExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        if (sender is not RibbonWindow window)
        {
            return;
        }

        Point devicePoint;
        if (args.Parameter is MouseButtonEventArgs e)
        {
            devicePoint = window.PointToScreen(e.GetPosition(window));
        }
        else if (window._clientAreaBorder is not null)
        {
            // A left click can only be handled where the template defines the border, because the menu is positioned at it.
            devicePoint = window._clientAreaBorder.PointToScreen(default);
        }
        else
        {
            return;
        }

        if (PresentationSource.FromVisual(window)?.CompositionTarget is not { } compositionTarget)
        {
            return;
        }

        SystemCommands.ShowSystemMenu(window, compositionTarget.TransformFromDevice.Transform(devicePoint));
        args.Handled = true;
    }

    /// <summary>Tells the title of the window changed.</summary>
    /// <param name="e">The event data.</param>
    private void OnTitleChanged(EventArgs e) => TitleChanged?.Invoke(this, e);

    /// <summary>Stops listening to the clicks on the icon of the previous template.</summary>
    private void UnhookIcon()
    {
        if (_icon is null)
        {
            return;
        }

        _icon.MouseLeftButtonDown -= IconMouseLeftButtonDown;
        _icon.MouseRightButtonDown -= IconMouseRightButtonDown;
    }

    /// <summary>Starts listening to the clicks on the icon of the template.</summary>
    private void HookIcon()
    {
        if (_icon is null)
        {
            return;
        }

        _icon.MouseLeftButtonDown += IconMouseLeftButtonDown;
        _icon.MouseRightButtonDown += IconMouseRightButtonDown;
    }

    /// <summary>Shows the system menu for a click on the icon, and closes the window for a double click.</summary>
    /// <param name="sender">The icon.</param>
    /// <param name="e">The event data.</param>
    private void IconMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == SingleClick)
        {
            ExecuteIfPossible(SystemCommands.ShowSystemMenuCommand, null);
        }
        else if (e.ClickCount == DoubleClick)
        {
            ExecuteIfPossible(SystemCommands.CloseWindowCommand, null);
        }
    }

    /// <summary>Shows the system menu from the point of a right click on the icon, which is passed as the parameter of the command.</summary>
    /// <param name="sender">The icon.</param>
    /// <param name="e">The event data.</param>
    private void IconMouseRightButtonDown(object sender, MouseButtonEventArgs e) => ExecuteIfPossible(SystemCommands.ShowSystemMenuCommand, e);

    /// <summary>Runs a command on the window when it can run.</summary>
    /// <param name="command">The command.</param>
    /// <param name="parameter">The parameter of the command.</param>
    private void ExecuteIfPossible(RoutedCommand command, object parameter)
    {
        if (!command.CanExecute(parameter, this))
        {
            return;
        }

        command.Execute(parameter, this);
    }
}
