// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>A command that can be told whether it can run, and counts how often it ran.</summary>
internal sealed class SwitchableCommand : ICommand
{
    /// <summary>Stores whether the command can run.</summary>
    private bool _canExecute = true;

    /// <inheritdoc/>
    public event EventHandler? CanExecuteChanged;

    /// <summary>Gets how often the command ran.</summary>
    internal int Runs { get; private set; }

    /// <summary>Gets or sets whether the command can run, and raises <see cref="CanExecuteChanged"/> when it changes.</summary>
    internal bool CanRun
    {
        get => _canExecute;
        set
        {
            _canExecute = value;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc/>
    public bool CanExecute(object? parameter) => _canExecute;

    /// <inheritdoc/>
    public void Execute(object? parameter) => Runs++;
}
