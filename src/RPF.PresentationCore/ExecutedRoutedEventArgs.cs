// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Contains a routed command and its execution parameter.</summary>
public sealed class ExecutedRoutedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ExecutedRoutedEventArgs"/> class.</summary>
    /// <param name="command">The command being executed.</param>
    /// <param name="parameter">The command parameter.</param>
    internal ExecutedRoutedEventArgs(ICommand command, object? parameter)
    {
        Command = command;
        Parameter = parameter;
    }

    /// <summary>Gets the command being executed.</summary>
    public ICommand Command { get; }

    /// <summary>Gets the command parameter.</summary>
    public object? Parameter { get; }

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget) =>
        ((ExecutedRoutedEventHandler)genericHandler)(genericTarget, this);
}
