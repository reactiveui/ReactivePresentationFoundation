// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable

/// <summary>Contains a routed command's eligibility and input-routing state.</summary>
public sealed class CanExecuteRoutedEventArgs : RoutedEventArgs
{
    /// <summary>The command being queried.</summary>
    private readonly ICommand _command;

    /// <summary>The original command parameter.</summary>
    private readonly object _parameter;

    /// <summary>Whether the command can execute.</summary>
    private bool _canExecute;

    /// <summary>Whether input routing continues.</summary>
    private bool _continueRouting;

    /// <summary>Initializes a new instance of the <see cref="CanExecuteRoutedEventArgs"/> class.</summary>
    /// <param name="command">The queried command.</param>
    /// <param name="parameter">The command parameter.</param>
    internal CanExecuteRoutedEventArgs(ICommand command, object parameter)
    {
        ArgumentNullException.ThrowIfNull(command);
        _command = command;
        _parameter = parameter;
    }

    /// <summary>Gets the queried command.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "WPF exposes an explicit getter without compiler-generated metadata.")]
    public ICommand Command => _command;

    /// <summary>Gets the command parameter.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "WPF exposes an explicit getter without compiler-generated metadata.")]
    public object Parameter => _parameter;

    /// <summary>Gets or sets a value indicating whether the command can execute.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "WPF exposes explicit accessors without compiler-generated metadata.")]
    public bool CanExecute
    {
        get => _canExecute;
        set => _canExecute = value;
    }

    /// <summary>Gets or sets a value indicating whether the initiating input should continue routing.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "WPF exposes explicit accessors without compiler-generated metadata.")]
    public bool ContinueRouting
    {
        get => _continueRouting;
        set => _continueRouting = value;
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "WPF names the overriding parameter target.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "WPF names the overriding parameter target.")]
    protected override void InvokeEventHandler(Delegate genericHandler, object target) =>
        ((CanExecuteRoutedEventHandler)genericHandler)(target as DependencyObject, this);
}

#nullable restore
