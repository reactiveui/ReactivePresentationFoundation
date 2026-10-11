// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Reports a change of the current visual state of a group.</summary>
public sealed class VisualStateChangedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="VisualStateChangedEventArgs"/> class.</summary>
    /// <param name="control">The control whose state changed.</param>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    /// <param name="oldState">The state before the change, or null.</param>
    /// <param name="newState">The state after the change.</param>
    internal VisualStateChangedEventArgs(FrameworkElement? control, FrameworkElement stateGroupsRoot, VisualState? oldState, VisualState newState)
    {
        Control = control;
        StateGroupsRoot = stateGroupsRoot;
        OldState = oldState;
        NewState = newState;
    }

    /// <summary>Gets the control whose state changed, or null when the change was requested for an element.</summary>
    public FrameworkElement? Control { get; }

    /// <summary>Gets the state after the change.</summary>
    public VisualState NewState { get; }

    /// <summary>Gets the state before the change, or null.</summary>
    public VisualState? OldState { get; }

    /// <summary>Gets the element that holds the state groups.</summary>
    public FrameworkElement StateGroupsRoot { get; }
}
