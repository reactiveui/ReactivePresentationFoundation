// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable

/// <summary>Contains a routed command and its execution parameter.</summary>
public sealed class ExecutedRoutedEventArgs : RoutedEventArgs
{
    /// <summary>The command being executed.</summary>
    private readonly ICommand _command;

    /// <summary>The original command parameter.</summary>
    private readonly object _parameter;

    /// <summary>Initializes a new instance of the <see cref="ExecutedRoutedEventArgs"/> class.</summary>
    /// <param name="command">The command being executed.</param>
    /// <param name="parameter">The command parameter.</param>
    internal ExecutedRoutedEventArgs(ICommand command, object parameter)
    {
        ArgumentNullException.ThrowIfNull(command);
        _command = command;
        _parameter = parameter;
    }

    /// <summary>Gets the command being executed.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "WPF exposes an explicit getter without compiler-generated metadata.")]
    public ICommand Command => _command;

    /// <summary>Gets the command parameter.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "WPF exposes an explicit getter without compiler-generated metadata.")]
    public object Parameter => _parameter;

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "WPF names the overriding parameter target.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "WPF names the overriding parameter target.")]
    protected override void InvokeEventHandler(Delegate genericHandler, object target) =>
        ((ExecutedRoutedEventHandler)genericHandler)(target as DependencyObject, this);
}

#nullable restore
