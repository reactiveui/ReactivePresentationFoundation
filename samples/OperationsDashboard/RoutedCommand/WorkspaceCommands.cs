// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;

namespace RoutedCommandParitySample;

/// <summary>Defines the shared commands used by every composed workspace.</summary>
public static class WorkspaceCommands
{
    /// <summary>Gets the command that saves the current editor through its nearest workspace.</summary>
    public static RoutedUICommand Save { get; } = new(
        "Save document",
        nameof(Save),
        typeof(WorkspaceCommands),
        new InputGestureCollection { new KeyGesture(Key.S, ModifierKeys.Control, "Ctrl+S") });

    /// <summary>Gets the command that promotes editor text to uppercase through an explicit target.</summary>
    public static RoutedUICommand Promote { get; } = new(
        "Promote text",
        nameof(Promote),
        typeof(WorkspaceCommands),
        new InputGestureCollection { new KeyGesture(Key.P, ModifierKeys.Control, "Ctrl+P") });

    /// <summary>Gets the command that clears text through the editor's nearest command binding.</summary>
    public static RoutedUICommand Clear { get; } = new("Clear editor", nameof(Clear), typeof(WorkspaceCommands));

    /// <summary>Gets the fallback command used to demonstrate a retained shortcut context.</summary>
    public static RoutedCommand Context { get; } = new(nameof(Context), typeof(WorkspaceCommands), new InputGestureCollection { new KeyGesture(Key.F7) });
}
