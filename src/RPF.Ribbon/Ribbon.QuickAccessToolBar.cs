// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Ribbon.cs.
using System.Windows.Input;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>The commands of the context menu of the ribbon: they add controls to the quick access toolbar and remove them, move the toolbar and minimize the ribbon.</content>
public partial class Ribbon
{
    /// <summary>Binds the commands of the context menu of the ribbon for its class.</summary>
    /// <param name="ownerType">The type of the ribbon.</param>
    private static void RegisterCommandBindings(Type ownerType)
    {
        CommandManager.RegisterClassCommandBinding(ownerType, new(RibbonCommands.AddToQuickAccessToolBarCommand, AddToQATExecuted, AddToQATCanExecute));
        CommandManager.RegisterClassCommandBinding(ownerType, new(RibbonCommands.MaximizeRibbonCommand, MaximizeRibbonExecuted, MaximizeRibbonCanExecute));
        CommandManager.RegisterClassCommandBinding(ownerType, new(RibbonCommands.MinimizeRibbonCommand, MinimizeRibbonExecuted, MinimizeRibbonCanExecute));
        CommandManager.RegisterClassCommandBinding(ownerType, new(RibbonCommands.RemoveFromQuickAccessToolBarCommand, RemoveFromQATExecuted, RemoveFromQATCanExecute));
        CommandManager.RegisterClassCommandBinding(ownerType, new(RibbonCommands.ShowQuickAccessToolBarAboveRibbonCommand, ShowQATAboveExecuted, ShowQATAboveCanExecute));
        CommandManager.RegisterClassCommandBinding(ownerType, new(RibbonCommands.ShowQuickAccessToolBarBelowRibbonCommand, ShowQATBelowExecuted, ShowQATBelowCanExecute));
    }

    /// <summary>Finds the element, from an element up, that can be added to the quick access toolbar directly.</summary>
    /// <param name="obj">The element to start from.</param>
    /// <returns>The nearest such element; null when there is none.</returns>
    private static DependencyObject FindElementThatCanBeAddedToQAT(DependencyObject obj)
    {
        while (obj is not null && !RibbonControlService.GetCanAddToQuickAccessToolBarDirectly(obj))
        {
            obj = TreeHelper.GetParent(obj);
        }

        return obj;
    }

    /// <summary>Gets the ribbon of the source of a command.</summary>
    /// <param name="originalSource">The source of the command.</param>
    /// <returns>The ribbon; null when the source is no element or has no ribbon.</returns>
    private static Ribbon GetRibbonOfSource(object originalSource) => originalSource is DependencyObject source ? RibbonControlService.GetRibbon(source) : null;

    /// <summary>Tells that the control can be added to the toolbar when it has an id and is not in the toolbar yet.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="args">The event data.</param>
    private static void AddToQATCanExecute(object sender, CanExecuteRoutedEventArgs args)
    {
        // Find the nearest element that can be added to the toolbar directly.
        var obj = FindElementThatCanBeAddedToQAT(args.OriginalSource as DependencyObject);
        args.CanExecute = obj is not null && RibbonControlService.GetQuickAccessToolBarId(obj) is not null && !RibbonHelper.ExistsInQAT(obj);
    }

    /// <summary>Adds a clone of the control to the toolbar.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="args">The event data.</param>
    private static void AddToQATExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        // Find the nearest element that can be added to the toolbar directly.
        if (FindElementThatCanBeAddedToQAT(args.OriginalSource as DependencyObject) is not UIElement originalSource)
        {
            return;
        }

        RibbonQuickAccessToolBarCloneEventArgs e = new(originalSource);
        originalSource.RaiseEvent(e);
        if (RibbonControlService.GetRibbon(originalSource)?.QuickAccessToolBar is not { } toolBar || e.CloneInstance is null)
        {
            return;
        }

        _ = toolBar.Items.Add(e.CloneInstance);
        args.Handled = true;
    }

    /// <summary>Tells that the ribbon can be maximized while it is minimized.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="args">The event data.</param>
    private static void MaximizeRibbonCanExecute(object sender, CanExecuteRoutedEventArgs args)
    {
        args.CanExecute = GetRibbonOfSource(args.OriginalSource) is { IsMinimized: true };
    }

    /// <summary>Maximizes the ribbon.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="args">The event data.</param>
    private static void MaximizeRibbonExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        if (GetRibbonOfSource(args.OriginalSource) is not { } ribbon)
        {
            return;
        }

        ribbon.IsMinimized = false;
        args.Handled = true;
    }

    /// <summary>Tells that the ribbon can be minimized while it is not.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="args">The event data.</param>
    private static void MinimizeRibbonCanExecute(object sender, CanExecuteRoutedEventArgs args)
    {
        args.CanExecute = GetRibbonOfSource(args.OriginalSource) is { IsMinimized: false };
    }

    /// <summary>Minimizes the ribbon.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="args">The event data.</param>
    private static void MinimizeRibbonExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        if (GetRibbonOfSource(args.OriginalSource) is not { } ribbon)
        {
            return;
        }

        ribbon.IsMinimized = true;
        args.Handled = true;
    }

    /// <summary>Tells that the control can be removed from the toolbar while it is in it.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="args">The event data.</param>
    private static void RemoveFromQATCanExecute(object sender, CanExecuteRoutedEventArgs args)
    {
        args.CanExecute = args.OriginalSource is DependencyObject obj && RibbonControlService.GetIsInQuickAccessToolBar(obj);
    }

    /// <summary>Removes the control from the toolbar.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="args">The event data.</param>
    private static void RemoveFromQATExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        if (args.OriginalSource is not UIElement originalSource || RibbonControlService.GetRibbon(originalSource)?.QuickAccessToolBar is not { } toolBar)
        {
            return;
        }

        if (!toolBar.Items.Contains(originalSource))
        {
            return;
        }

        toolBar.Items.Remove(originalSource);
        args.Handled = true;
    }

    /// <summary>Tells that the toolbar can be shown above the ribbon while it is below it.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="args">The event data.</param>
    private static void ShowQATAboveCanExecute(object sender, CanExecuteRoutedEventArgs args)
    {
        args.CanExecute = GetRibbonOfSource(args.OriginalSource) is { QuickAccessToolBar: not null, ShowQuickAccessToolBarOnTop: false };
    }

    /// <summary>Shows the toolbar above the ribbon.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="args">The event data.</param>
    private static void ShowQATAboveExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        if (GetRibbonOfSource(args.OriginalSource) is not { } ribbon)
        {
            return;
        }

        ribbon.ShowQuickAccessToolBarOnTop = true;
        args.Handled = true;
    }

    /// <summary>Tells that the toolbar can be shown below the ribbon while it is above it.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="args">The event data.</param>
    private static void ShowQATBelowCanExecute(object sender, CanExecuteRoutedEventArgs args)
    {
        args.CanExecute = GetRibbonOfSource(args.OriginalSource) is { QuickAccessToolBar: not null, ShowQuickAccessToolBarOnTop: true };
    }

    /// <summary>Shows the toolbar below the ribbon.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="args">The event data.</param>
    private static void ShowQATBelowExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        if (GetRibbonOfSource(args.OriginalSource) is not { } ribbon)
        {
            return;
        }

        ribbon.ShowQuickAccessToolBarOnTop = false;
        args.Handled = true;
    }

    /// <summary>Creates the clone of a control when no handler has, which takes the properties that are set locally or by its template, and wraps a gallery.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private static void OnCloneThunk(object sender, RibbonQuickAccessToolBarCloneEventArgs e)
    {
        // If the cloning has not yet been performed (for example by a handler that was supplied by the user), then perform the cloning here.
        if (e.CloneInstance is not null)
        {
            return;
        }

        e.CloneInstance = (UIElement)RibbonHelper.CreateClone(e.InstanceToBeCloned, true);
        e.Handled = true;
    }
}
