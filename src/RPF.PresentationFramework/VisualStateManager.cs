// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Media.Animation;

namespace System.Windows;

/// <summary>Moves a control between its visual states and plays the storyboards that apply them.</summary>
public class VisualStateManager : DependencyObject
{
    /// <summary>Identifies the attached custom state manager of an element.</summary>
    public static readonly DependencyProperty CustomVisualStateManagerProperty = DependencyProperty.RegisterAttached(
        "CustomVisualStateManager",
        typeof(VisualStateManager),
        typeof(VisualStateManager));

    /// <summary>Identifies the attached state groups of an element.</summary>
    public static readonly DependencyProperty VisualStateGroupsProperty = DependencyProperty.RegisterAttached(
        "VisualStateGroups",
        typeof(IList),
        typeof(VisualStateManager));

    /// <summary>The manager used when an element has no custom manager.</summary>
    private static readonly VisualStateManager DefaultManager = new();

    /// <summary>Gets the custom state manager of an element.</summary>
    /// <param name="obj">The element.</param>
    /// <returns>The custom manager, or null when the element uses the default.</returns>
    public static VisualStateManager? GetCustomVisualStateManager(FrameworkElement obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        return (VisualStateManager?)obj.GetValue(CustomVisualStateManagerProperty);
    }

    /// <summary>Sets the custom state manager of an element.</summary>
    /// <param name="obj">The element.</param>
    /// <param name="value">The custom manager.</param>
    public static void SetCustomVisualStateManager(FrameworkElement obj, VisualStateManager? value)
    {
        ArgumentNullException.ThrowIfNull(obj);
        obj.SetValue(CustomVisualStateManagerProperty, value);
    }

    /// <summary>Gets the state groups of an element, creating an empty list on first use.</summary>
    /// <param name="obj">The element.</param>
    /// <returns>The state groups.</returns>
    public static IList GetVisualStateGroups(FrameworkElement obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        if (obj.GetValue(VisualStateGroupsProperty) is IList groups)
        {
            return groups;
        }

        var created = new ObservableCollection<VisualStateGroup>();
        obj.SetValue(VisualStateGroupsProperty, created);
        return created;
    }

    /// <summary>Moves a control to a named state, playing the transition and the state storyboard.</summary>
    /// <param name="control">The control.</param>
    /// <param name="stateName">The state to move to.</param>
    /// <param name="useTransitions">Whether a matching transition plays first.</param>
    /// <returns>Whether the state exists.</returns>
    public static bool GoToState(FrameworkElement control, string stateName, bool useTransitions)
    {
        ArgumentNullException.ThrowIfNull(control);
        var manager = GetCustomVisualStateManager(control) ?? DefaultManager;
        return manager.GoToStateCore(control, GetStateGroupsRoot(control), stateName, null, null, useTransitions);
    }

    /// <summary>Moves an element that holds state groups to a named state.</summary>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    /// <param name="stateName">The state to move to.</param>
    /// <param name="useTransitions">Whether a matching transition plays first.</param>
    /// <returns>Whether the state exists.</returns>
    public static bool GoToElementState(FrameworkElement stateGroupsRoot, string stateName, bool useTransitions)
    {
        ArgumentNullException.ThrowIfNull(stateGroupsRoot);
        return DefaultManager.GoToStateCore(stateGroupsRoot, stateGroupsRoot, stateName, null, null, useTransitions);
    }

    /// <summary>Moves a control to a named state, given the state's group and state when they are already known.</summary>
    /// <param name="control">The control.</param>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    /// <param name="stateName">The state to move to.</param>
    /// <param name="group">The group that holds the state, or null to search for it.</param>
    /// <param name="state">The state, or null to search for it.</param>
    /// <param name="useTransitions">Whether a matching transition plays first.</param>
    /// <returns>Whether the state exists.</returns>
    protected virtual bool GoToStateCore(
        FrameworkElement control,
        FrameworkElement stateGroupsRoot,
        string stateName,
        VisualStateGroup? group,
        VisualState? state,
        bool useTransitions)
    {
        if (group is null || state is null)
        {
            if (FindState(stateGroupsRoot, stateName) is not { } found)
            {
                return false;
            }

            (group, state) = found;
        }

        var previous = group.CurrentState;
        if (ReferenceEquals(previous, state))
        {
            return true;
        }

        RaiseCurrentStateChanging(group, previous, state, control, stateGroupsRoot);
        if (useTransitions)
        {
            FindTransition(group, previous?.Name, state.Name)?.Storyboard?.Begin(stateGroupsRoot, HandoffBehavior.SnapshotAndReplace);
        }

        BeginStateStoryboard(stateGroupsRoot, previous, state);

        group.SetCurrentState(state);
        RaiseCurrentStateChanged(group, previous, state, control, stateGroupsRoot);
        return true;
    }

    /// <summary>Raises the changing event for a group.</summary>
    /// <param name="stateGroup">The group.</param>
    /// <param name="oldState">The state before the change.</param>
    /// <param name="newState">The state after the change.</param>
    /// <param name="control">The control.</param>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    protected void RaiseCurrentStateChanging(VisualStateGroup stateGroup, VisualState? oldState, VisualState newState, FrameworkElement control, FrameworkElement stateGroupsRoot) =>
        stateGroup.OnCurrentStateChanging(new(control, stateGroupsRoot, oldState, newState));

    /// <summary>Raises the changed event for a group.</summary>
    /// <param name="stateGroup">The group.</param>
    /// <param name="oldState">The state before the change.</param>
    /// <param name="newState">The state after the change.</param>
    /// <param name="control">The control.</param>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    protected void RaiseCurrentStateChanged(VisualStateGroup stateGroup, VisualState? oldState, VisualState newState, FrameworkElement control, FrameworkElement stateGroupsRoot) =>
        stateGroup.OnCurrentStateChanged(new(control, stateGroupsRoot, oldState, newState));

    /// <summary>Begins the storyboard of a state, and then stops the storyboard of the state the group leaves, as WPF does.</summary>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    /// <param name="previous">The state the group leaves, or null.</param>
    /// <param name="state">The state the group enters.</param>
    private static void BeginStateStoryboard(FrameworkElement stateGroupsRoot, VisualState? previous, VisualState state)
    {
        state.Storyboard?.Begin(stateGroupsRoot, HandoffBehavior.SnapshotAndReplace, true);
        if (previous?.Storyboard is not { } leaving || ReferenceEquals(leaving, state.Storyboard))
        {
            return;
        }

        leaving.Remove(stateGroupsRoot);
    }

    /// <summary>Gets the element that holds a control's state groups: its first visual child, or the control itself.</summary>
    /// <param name="control">The control.</param>
    /// <returns>The state groups root.</returns>
    private static FrameworkElement GetStateGroupsRoot(FrameworkElement control) =>
        control.VisualChildren.Count > 0 && control.VisualChildren[0] is FrameworkElement templateRoot ? templateRoot : control;

    /// <summary>Finds a state by name in the groups of an element.</summary>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    /// <param name="stateName">The state name.</param>
    /// <returns>The group and state, or null when no group holds the state.</returns>
    private static (VisualStateGroup Group, VisualState State)? FindState(FrameworkElement stateGroupsRoot, string stateName)
    {
        foreach (var item in GetVisualStateGroups(stateGroupsRoot))
        {
            if (item is not VisualStateGroup group)
            {
                continue;
            }

            foreach (var candidate in group.States)
            {
                if (candidate is VisualState state && state.Name == stateName)
                {
                    return (group, state);
                }
            }
        }

        return null;
    }

    /// <summary>Finds the transition that matches a change between two states.</summary>
    /// <param name="group">The group.</param>
    /// <param name="from">The state the change starts from.</param>
    /// <param name="to">The state the change ends in.</param>
    /// <returns>The matching transition, preferring the most specific, or null.</returns>
    private static VisualTransition? FindTransition(VisualStateGroup group, string? from, string? to)
    {
        VisualTransition? best = null;
        var bestScore = -1;
        foreach (var candidate in group.Transitions)
        {
            if (candidate is not VisualTransition transition ||
                (transition.From is not null && transition.From != from) ||
                (transition.To is not null && transition.To != to))
            {
                continue;
            }

            var score = (transition.From is null ? 0 : 1) + (transition.To is null ? 0 : 1);
            if (score > bestScore)
            {
                best = transition;
                bestScore = score;
            }
        }

        return best;
    }
}
