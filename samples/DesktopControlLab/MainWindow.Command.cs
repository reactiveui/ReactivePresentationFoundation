// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace DesktopControlLab;

/// <summary>Supplies commands shared by the lab's interactive controls.</summary>
public partial class MainWindow
{
    /// <summary>Invokes an ordinary WPF command action.</summary>
    private sealed class LabCommand : ICommand
    {
        /// <summary>Stores the action.</summary>
        private readonly Action _execute;

        /// <summary>Provides the standard command event for an always-enabled action.</summary>
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        /// <summary>Initializes a new instance of the <see cref="LabCommand"/> class.</summary>
        /// <param name="execute">The requested action.</param>
        public LabCommand(Action execute) => _execute = execute;

        /// <summary>Determines whether the action is available.</summary>
        /// <param name="parameter">The command argument.</param>
        /// <returns>True for every invocation.</returns>
        public bool CanExecute(object? parameter) => true;

        /// <summary>Executes the action.</summary>
        /// <param name="parameter">The command argument.</param>
        public void Execute(object? parameter) => _execute();
    }
}
