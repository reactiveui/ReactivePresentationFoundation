// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/VisualStateGroup.cs.
using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace System.Windows;

/// <summary>Holds a set of mutually exclusive visual states and the transitions between them.</summary>
[ContentProperty("States")]
[RuntimeNameProperty("Name")]
public class VisualStateGroup : DependencyObject
{
    /// <summary>The storyboards of the state change that is running or last ran.</summary>
    private readonly List<Storyboard> _currentStoryboards = [];

    /// <summary>Raised after the current state changes.</summary>
    public event EventHandler<VisualStateChangedEventArgs>? CurrentStateChanged;

    /// <summary>Raised before the current state changes.</summary>
    public event EventHandler<VisualStateChangedEventArgs>? CurrentStateChanging;

    /// <summary>Gets the state the group is in, or null before any state is applied.</summary>
    public VisualState? CurrentState { get; internal set; }

    /// <summary>Gets or sets the name of the group.</summary>
    public string? Name { get; set; }

    /// <summary>Gets the states of the group.</summary>
    public IList States { get; } = new ObservableCollection<VisualState>();

    /// <summary>Gets the transitions of the group.</summary>
    public IList Transitions { get; } = new ObservableCollection<VisualTransition>();

    /// <summary>Gets the storyboards of the running state change.</summary>
    internal IReadOnlyList<Storyboard> CurrentStoryboards => _currentStoryboards;

    /// <summary>Finds a state of the group by name.</summary>
    /// <param name="stateName">The state name.</param>
    /// <returns>The state, or null when the group has none of that name.</returns>
    internal VisualState? GetState(string? stateName)
    {
        for (var index = 0; index < States.Count; index++)
        {
            if (States[index] is VisualState state && state.Name == stateName)
            {
                return state;
            }
        }

        return null;
    }

    /// <summary>Removes the storyboards of the previous change and begins the new ones, so the new ones hand off from the values the old ones produced.</summary>
    /// <param name="element">The element that holds the state groups.</param>
    /// <param name="newStoryboards">The storyboards to begin; null entries are skipped.</param>
    internal void StartNewThenStopOld(FrameworkElement element, params ReadOnlySpan<Storyboard?> newStoryboards)
    {
        // Removal is queued until the next timing tick, so the handoff to the new storyboards is unaffected.
        for (var index = 0; index < _currentStoryboards.Count; index++)
        {
            _currentStoryboards[index].Remove(element);
        }

        _currentStoryboards.Clear();
        foreach (var newStoryboard in newStoryboards)
        {
            if (newStoryboard is null)
            {
                continue;
            }

            newStoryboard.Begin(element, HandoffBehavior.SnapshotAndReplace, true);
            _currentStoryboards.Add(newStoryboard);
        }
    }

    /// <summary>Raises the changing event for the group.</summary>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    /// <param name="oldState">The state before the change.</param>
    /// <param name="newState">The state after the change.</param>
    /// <param name="control">The control, or null when the change was requested for the element.</param>
    internal void RaiseCurrentStateChanging(FrameworkElement stateGroupsRoot, VisualState? oldState, VisualState newState, FrameworkElement? control) =>
        CurrentStateChanging?.Invoke(stateGroupsRoot, new(control, stateGroupsRoot, oldState, newState));

    /// <summary>Raises the changed event for the group.</summary>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    /// <param name="oldState">The state before the change.</param>
    /// <param name="newState">The state after the change.</param>
    /// <param name="control">The control, or null when the change was requested for the element.</param>
    internal void RaiseCurrentStateChanged(FrameworkElement stateGroupsRoot, VisualState? oldState, VisualState newState, FrameworkElement? control) =>
        CurrentStateChanged?.Invoke(stateGroupsRoot, new(control, stateGroupsRoot, oldState, newState));
}
