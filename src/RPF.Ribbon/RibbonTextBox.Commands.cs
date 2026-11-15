// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonTextBox.cs.
using System.Windows.Input;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Runs the command of the text box when the Enter key is pressed, and disables the text box while the command cannot run.</content>
public partial class RibbonTextBox
{
    /// <summary>Whether the command of the text box can run.</summary>
    private bool _canExecute = true;

    /// <summary>The handler of the event that the command can run, or can no longer run.</summary>
    private EventHandler<EventArgs> _canExecuteChanged;

    /// <summary>Gets a value indicating whether the text box takes input: it does while it is enabled and its command can run.</summary>
    protected override bool IsEnabledCore => base.IsEnabledCore && _canExecute;

    /// <summary>Runs the command when it can run.</summary>
    internal void ExecuteCommand()
    {
        var command = Command;
        if (command is RoutedCommand routed)
        {
            ExecuteRoutedCommand(routed);
            return;
        }

        if (command?.CanExecute(CommandParameter) != true)
        {
            return;
        }

        command.Execute(CommandParameter);
    }

    /// <summary>Runs the command and closes the popups the text box is in when the Enter key is pressed.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // WPF passes the event to OnKeyUp of the base class here. The text box of RPF edits in OnKeyDown, so the event goes to OnKeyDown.
        base.OnKeyDown(e);
        if (e.Key != Key.Enter)
        {
            return;
        }

        ExecuteCommand();

        // A command closes the popups the text box is in.
        RaiseEvent(new RibbonDismissPopupEventArgs());
    }

    /// <summary>Follows a command: the text box follows whether it can run.</summary>
    /// <param name="d">The text box.</param>
    /// <param name="e">The change of the command.</param>
    private static void OnCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var textBox = (RibbonTextBox)d;
        if (e.OldValue is ICommand oldCommand)
        {
            textBox.UnhookCommand(oldCommand);
        }

        if (e.NewValue is ICommand newCommand)
        {
            textBox.HookCommand(newCommand);
        }

        RibbonHelper.OnCommandChanged(d, e);
    }

    /// <summary>Asks the command again whether it can run with the new parameter.</summary>
    /// <param name="d">The text box.</param>
    /// <param name="e">The change of the parameter.</param>
    private static void OnCommandParameterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RibbonTextBox)d).UpdateCanExecute();

    /// <summary>Starts to listen for the command to change whether it can run.</summary>
    /// <param name="command">The command.</param>
    private void HookCommand(ICommand command)
    {
        _canExecuteChanged = OnCanExecuteChanged;
        CanExecuteChangedEventManager.AddHandler(command, _canExecuteChanged);
        UpdateCanExecute();
    }

    /// <summary>Stops listening to a command.</summary>
    /// <param name="command">The command.</param>
    private void UnhookCommand(ICommand command)
    {
        if (_canExecuteChanged is not null)
        {
            CanExecuteChangedEventManager.RemoveHandler(command, _canExecuteChanged);
            _canExecuteChanged = null;
        }

        UpdateCanExecute();
    }

    /// <summary>Asks the command again whether it can run.</summary>
    /// <param name="sender">The command.</param>
    /// <param name="e">The event data.</param>
    private void OnCanExecuteChanged(object sender, EventArgs e) => UpdateCanExecute();

    /// <summary>Takes whether the command can run, and enables or disables the text box accordingly.</summary>
    private void UpdateCanExecute()
    {
        _canExecute = Command is null || CanExecuteCommand();
        CoerceValue(IsEnabledProperty);
    }

    /// <summary>Asks the command whether it can run.</summary>
    /// <returns>True when the command can run.</returns>
    private bool CanExecuteCommand() => Command switch
    {
        null => true,
        RoutedCommand routed => routed.CanExecute(CommandParameter, CommandTarget ?? this),
        var command => command.CanExecute(CommandParameter),
    };

    /// <summary>Runs a routed command when it can run.</summary>
    /// <param name="routed">The command.</param>
    private void ExecuteRoutedCommand(RoutedCommand routed)
    {
        var target = CommandTarget ?? this;
        if (!routed.CanExecute(CommandParameter, target))
        {
            return;
        }

        routed.Execute(CommandParameter, target);
    }
}
