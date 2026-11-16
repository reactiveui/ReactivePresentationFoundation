// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Markup;

namespace System.Windows;

/// <summary>Holds a set of mutually exclusive visual states and the transitions between them.</summary>
[ContentProperty("States")]
[RuntimeNameProperty("Name")]
public class VisualStateGroup : DependencyObject
{
    /// <summary>Raised after the current state changes.</summary>
    public event EventHandler<VisualStateChangedEventArgs>? CurrentStateChanged;

    /// <summary>Raised before the current state changes.</summary>
    public event EventHandler<VisualStateChangedEventArgs>? CurrentStateChanging;

    /// <summary>Gets the state the group is in, or null before any state is applied.</summary>
    public VisualState? CurrentState { get; private set; }

    /// <summary>Gets or sets the name of the group.</summary>
    public string? Name { get; set; }

    /// <summary>Gets the states of the group.</summary>
    public IList States { get; } = new ObservableCollection<VisualState>();

    /// <summary>Gets the transitions of the group.</summary>
    public IList Transitions { get; } = new ObservableCollection<VisualTransition>();

    /// <summary>Records the state the group is now in.</summary>
    /// <param name="state">The new state.</param>
    internal void SetCurrentState(VisualState state) => CurrentState = state;

    /// <summary>Raises the changing event for the group.</summary>
    /// <param name="args">The change.</param>
    internal void OnCurrentStateChanging(VisualStateChangedEventArgs args) => CurrentStateChanging?.Invoke(this, args);

    /// <summary>Raises the changed event for the group.</summary>
    /// <param name="args">The change.</param>
    internal void OnCurrentStateChanged(VisualStateChangedEventArgs args) => CurrentStateChanged?.Invoke(this, args);
}
