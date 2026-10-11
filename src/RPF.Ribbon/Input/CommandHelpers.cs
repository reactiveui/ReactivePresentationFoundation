// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Input/CommandHelpers.cs.
using System.Windows;
using System.Windows.Input;

namespace Microsoft.Windows.Input;

#nullable disable annotations

/// <summary>Runs the commands of command sources.</summary>
internal static class CommandHelpers
{
    /// <summary>Does an operation with the command of a command source: as a routed command if it is one, otherwise as an ordinary command.</summary>
    /// <param name="parameter">The parameter of the command source.</param>
    /// <param name="previewParameter">The parameter of a preview.</param>
    /// <param name="commandSource">The command source.</param>
    /// <param name="operation">The operation.</param>
    internal static void InvokeCommandSource(object parameter, object previewParameter, ICommandSource commandSource, CommandOperation operation)
    {
        var command = commandSource.Command;
        if (command is RoutedCommand routed)
        {
            // A routed command cannot be previewed.
            var target = commandSource.CommandTarget ?? commandSource as IInputElement;
            if (operation == CommandOperation.Execute && routed.CanExecute(parameter, target))
            {
                routed.Execute(parameter, target);
            }

            return;
        }

        if (command?.CanExecute(parameter) != true)
        {
            return;
        }

        InvokeCommand(command, parameter, previewParameter, operation);
    }

    /// <summary>Asks the command of a command source whether it can run: as a routed command if it is one, otherwise as an ordinary command.</summary>
    /// <param name="parameter">The parameter of the command source.</param>
    /// <param name="commandSource">The command source.</param>
    /// <returns>True when the command can run, or when there is no command.</returns>
    internal static bool CanExecuteCommandSource(object parameter, ICommandSource commandSource)
    {
        var command = commandSource.Command;
        if (command is null)
        {
            return true;
        }

        return command is RoutedCommand routed ? routed.CanExecute(parameter, commandSource.CommandTarget ?? commandSource as IInputElement) : command.CanExecute(parameter);
    }

    /// <summary>Does an operation with an ordinary command that can run.</summary>
    /// <param name="command">The command.</param>
    /// <param name="parameter">The parameter of the command source.</param>
    /// <param name="previewParameter">The parameter of a preview.</param>
    /// <param name="operation">The operation.</param>
    private static void InvokeCommand(ICommand command, object parameter, object previewParameter, CommandOperation operation)
    {
        if (operation == CommandOperation.Preview)
        {
            (command as IPreviewCommand)?.Preview(previewParameter);
        }
        else if (operation == CommandOperation.CancelPreview)
        {
            (command as IPreviewCommand)?.CancelPreview();
        }
        else
        {
            command.Execute(parameter);
        }
    }
}
