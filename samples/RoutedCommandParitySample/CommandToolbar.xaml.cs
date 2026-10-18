// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RoutedCommandParitySample;

/// <summary>Composes menu and button command sources over one explicit target.</summary>
public partial class CommandToolbar : System.Windows.Controls.UserControl
{
    /// <summary>Initializes a new instance of the <see cref="CommandToolbar"/> class.</summary>
    public CommandToolbar() => InitializeComponent();

    /// <summary>Targets every source at the supplied nested editor.</summary>
    /// <param name="target">The shared route origin.</param>
    public void SetTarget(System.Windows.IInputElement target)
    {
        SaveMenuItem.CommandTarget = target;
        PromoteMenuItem.CommandTarget = target;
        ClearMenuItem.CommandTarget = target;
        SaveButton.CommandTarget = target;
        PromoteButton.CommandTarget = target;
        ClearButton.CommandTarget = target;
        ToolbarState.Text = $"Explicit target: {target.GetType().Name}";
    }
}
