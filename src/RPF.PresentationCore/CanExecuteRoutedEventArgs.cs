// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Contains a routed command's eligibility and input-routing state.</summary>
public sealed class CanExecuteRoutedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="CanExecuteRoutedEventArgs"/> class.</summary>
    /// <param name="command">The queried command.</param>
    /// <param name="parameter">The command parameter.</param>
    internal CanExecuteRoutedEventArgs(ICommand command, object? parameter)
    {
        Command = command;
        Parameter = parameter;
    }

    /// <summary>Gets the queried command.</summary>
    public ICommand Command { get; }

    /// <summary>Gets the command parameter.</summary>
    public object? Parameter { get; }

    /// <summary>Gets or sets a value indicating whether the command can execute.</summary>
    public bool CanExecute { get; set; }

    /// <summary>Gets or sets a value indicating whether the initiating input should continue routing.</summary>
    public bool ContinueRouting { get; set; }

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget) =>
        ((CanExecuteRoutedEventHandler)genericHandler)(genericTarget, this);
}
