// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf CommandConverter.cs, licensed under the MIT license.

namespace System.Windows.Input;

/// <summary>Converts command names using standard command lookup.</summary>
public sealed partial class CommandConverter
{
    /// <summary>Looks up a standard Component command.</summary>
    /// <param name="name">The command name.</param>
    /// <returns>The matching command, or null.</returns>
    private static RoutedUICommand? GetComponentCommand(string name) => name switch
    {
        "ScrollPageLeft" => ComponentCommands.ScrollPageLeft,
        "ScrollPageRight" => ComponentCommands.ScrollPageRight,
        "ScrollPageUp" => ComponentCommands.ScrollPageUp,
        "ScrollPageDown" => ComponentCommands.ScrollPageDown,
        "ScrollByLine" => ComponentCommands.ScrollByLine,
        "MoveLeft" => ComponentCommands.MoveLeft,
        "MoveRight" => ComponentCommands.MoveRight,
        "MoveUp" => ComponentCommands.MoveUp,
        "MoveDown" => ComponentCommands.MoveDown,
        "ExtendSelectionUp" => ComponentCommands.ExtendSelectionUp,
        "ExtendSelectionDown" => ComponentCommands.ExtendSelectionDown,
        "ExtendSelectionLeft" => ComponentCommands.ExtendSelectionLeft,
        "ExtendSelectionRight" => ComponentCommands.ExtendSelectionRight,
        "MoveToHome" => ComponentCommands.MoveToHome,
        "MoveToEnd" => ComponentCommands.MoveToEnd,
        "MoveToPageUp" => ComponentCommands.MoveToPageUp,
        "MoveToPageDown" => ComponentCommands.MoveToPageDown,
        "SelectToHome" => ComponentCommands.SelectToHome,
        "SelectToEnd" => ComponentCommands.SelectToEnd,
        "SelectToPageDown" => ComponentCommands.SelectToPageDown,
        "SelectToPageUp" => ComponentCommands.SelectToPageUp,
        "MoveFocusUp" => ComponentCommands.MoveFocusUp,
        "MoveFocusDown" => ComponentCommands.MoveFocusDown,
        "MoveFocusBack" => ComponentCommands.MoveFocusBack,
        "MoveFocusForward" => ComponentCommands.MoveFocusForward,
        "MoveFocusPageUp" => ComponentCommands.MoveFocusPageUp,
        "MoveFocusPageDown" => ComponentCommands.MoveFocusPageDown,
        _ => null
    };
}
