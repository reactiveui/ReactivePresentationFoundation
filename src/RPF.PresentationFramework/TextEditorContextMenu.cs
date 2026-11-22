// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorContextMenu.cs.
using System.Windows.Input;

namespace System.Windows.Documents;

/// <summary>Builds and shows the default context menu of the text editing controls.</summary>
internal static class TextEditorContextMenu
{
    /// <summary>Gets whether the menu was requested with the keyboard, which reports a negative cursor position.</summary>
    /// <param name="e">The opening request.</param>
    /// <returns>Whether the request came from the keyboard.</returns>
    internal static bool IsKeyboardInvoked(ContextMenuEventArgs e) => e.CursorLeft < 0;

    /// <summary>Checks whether the default menu should be shown instead of a menu of the application.</summary>
    /// <param name="scope">The text control.</param>
    /// <param name="e">The opening request.</param>
    /// <returns>Whether the default menu applies.</returns>
    internal static bool UsesDefaultMenu(FrameworkElement scope, ContextMenuEventArgs e)
    {
        // A menu that an element inside the text or the text control itself provides is left to the context menu service, and a menu that
        // was explicitly set to null means that the control shows none.
        return !e.Handled && e.TargetElement is null && ContextMenuService.GetContextMenu(scope) is null
            && scope.ReadLocalValue(FrameworkElement.ContextMenuProperty) == DependencyProperty.UnsetValue;
    }

    /// <summary>Creates the default menu of a text control.</summary>
    /// <param name="scope">The text control, which is the target of the commands of the menu.</param>
    /// <returns>The menu.</returns>
    internal static ContextMenu Create(UIElement scope)
    {
        var menu = new ContextMenu();
        RPF.Presentation.Spelling.SpellingMenuItems.AddTo(menu, scope);
        _ = menu.Items.Add(CreateItem("Cu_t", ApplicationCommands.Cut, scope));
        _ = menu.Items.Add(CreateItem("_Copy", ApplicationCommands.Copy, scope));
        _ = menu.Items.Add(CreateItem("_Paste", ApplicationCommands.Paste, scope));
        return menu;
    }

    /// <summary>Opens the default menu of a text control and marks the request as handled.</summary>
    /// <param name="scope">The text control.</param>
    /// <param name="e">The opening request.</param>
    internal static void Open(UIElement scope, ContextMenuEventArgs e)
    {
        Create(scope).OpenForOwner(scope, IsKeyboardInvoked(e));
        e.Handled = true;
    }

    /// <summary>Creates one item of the menu.</summary>
    /// <param name="header">The text of the item.</param>
    /// <param name="command">The command the item runs.</param>
    /// <param name="scope">The target of the command.</param>
    /// <returns>The item.</returns>
    private static MenuItem CreateItem(string header, RoutedUICommand command, UIElement scope) => new()
    {
        Header = header,
        Command = command,
        CommandTarget = scope,
    };
}
