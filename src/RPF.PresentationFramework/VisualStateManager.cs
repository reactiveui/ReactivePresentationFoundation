// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/VisualStateManager.cs.
using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Controls;

namespace System.Windows;

/// <summary>Moves a control between its visual states and plays the transitions and storyboards that apply them.</summary>
public partial class VisualStateManager : DependencyObject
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

    /// <summary>Gets the custom state manager of an element.</summary>
    /// <param name="obj">The element.</param>
    /// <returns>The custom manager, or null when the element uses the default.</returns>
    public static VisualStateManager? GetCustomVisualStateManager(FrameworkElement obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        return obj.GetValue(CustomVisualStateManagerProperty) as VisualStateManager;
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
        return GoToStateCommon(control, GetStateGroupsRoot(control), stateName, useTransitions);
    }

    /// <summary>Moves an element that holds state groups to a named state.</summary>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    /// <param name="stateName">The state to move to.</param>
    /// <param name="useTransitions">Whether a matching transition plays first.</param>
    /// <returns>Whether the state exists.</returns>
    public static bool GoToElementState(FrameworkElement stateGroupsRoot, string stateName, bool useTransitions)
    {
        ArgumentNullException.ThrowIfNull(stateGroupsRoot);
        return GoToStateCommon(null, stateGroupsRoot, stateName, useTransitions);
    }

    /// <summary>Finds a state by name in a list of groups.</summary>
    /// <param name="groups">The groups.</param>
    /// <param name="stateName">The state name.</param>
    /// <param name="group">The group that holds the state.</param>
    /// <param name="state">The state.</param>
    /// <returns>Whether a group holds the state.</returns>
    internal static bool TryGetState(IList groups, string stateName, out VisualStateGroup? group, out VisualState? state)
    {
        for (var index = 0; index < groups.Count; index++)
        {
            if (groups[index] is VisualStateGroup candidate && candidate.GetState(stateName) is { } found)
            {
                group = candidate;
                state = found;
                return true;
            }
        }

        group = null;
        state = null;
        return false;
    }

    /// <summary>Moves a control to a named state, given the state's group and state when they are already known.</summary>
    /// <param name="control">The control, or null when the change was requested for an element.</param>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    /// <param name="stateName">The state to move to.</param>
    /// <param name="group">The group that holds the state, or null when no group does.</param>
    /// <param name="state">The state, or null when no group holds it.</param>
    /// <param name="useTransitions">Whether a matching transition plays first.</param>
    /// <returns>Whether the state exists.</returns>
    protected virtual bool GoToStateCore(
        FrameworkElement? control,
        FrameworkElement stateGroupsRoot,
        string stateName,
        VisualStateGroup? group,
        VisualState? state,
        bool useTransitions) =>
        GoToStateInternal(control, stateGroupsRoot, group, state, useTransitions);

    /// <summary>Raises the changing event for a group.</summary>
    /// <param name="stateGroup">The group.</param>
    /// <param name="oldState">The state before the change.</param>
    /// <param name="newState">The state after the change.</param>
    /// <param name="control">The control.</param>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    protected void RaiseCurrentStateChanging(VisualStateGroup stateGroup, VisualState? oldState, VisualState newState, FrameworkElement? control, FrameworkElement stateGroupsRoot)
    {
        ArgumentNullException.ThrowIfNull(stateGroup);
        ArgumentNullException.ThrowIfNull(newState);
        stateGroup.RaiseCurrentStateChanging(stateGroupsRoot, oldState, newState, control);
    }

    /// <summary>Raises the changed event for a group.</summary>
    /// <param name="stateGroup">The group.</param>
    /// <param name="oldState">The state before the change.</param>
    /// <param name="newState">The state after the change.</param>
    /// <param name="control">The control.</param>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    protected void RaiseCurrentStateChanged(VisualStateGroup stateGroup, VisualState? oldState, VisualState newState, FrameworkElement? control, FrameworkElement stateGroupsRoot)
    {
        ArgumentNullException.ThrowIfNull(stateGroup);
        ArgumentNullException.ThrowIfNull(newState);
        stateGroup.RaiseCurrentStateChanged(stateGroupsRoot, oldState, newState, control);
    }

    /// <summary>Moves to a state through the custom manager of the state groups root, or the default behaviour.</summary>
    /// <param name="control">The control, or null when the change was requested for an element.</param>
    /// <param name="stateGroupsRoot">The element that holds the state groups, or null before a template exists.</param>
    /// <param name="stateName">The state to move to.</param>
    /// <param name="useTransitions">Whether a matching transition plays first.</param>
    /// <returns>Whether the state exists.</returns>
    private static bool GoToStateCommon(FrameworkElement? control, FrameworkElement? stateGroupsRoot, string stateName, bool useTransitions)
    {
        ArgumentNullException.ThrowIfNull(stateName);
        if (stateGroupsRoot is null || stateGroupsRoot.GetValue(VisualStateGroupsProperty) is not IList groups)
        {
            return false;
        }

        _ = TryGetState(groups, stateName, out var group, out var state);

        // A custom manager decides even when no state was found, because only it knows what that means.
        return GetCustomVisualStateManager(stateGroupsRoot) is { } custom
            ? custom.GoToStateCore(control, stateGroupsRoot, stateName, group, state, useTransitions)
            : state is not null && GoToStateInternal(control, stateGroupsRoot, group, state, useTransitions);
    }

    /// <summary>Gets the element that holds a control's state groups: the root of its template, or the control itself.</summary>
    /// <param name="control">The control.</param>
    /// <returns>The state groups root.</returns>
    private static FrameworkElement GetStateGroupsRoot(FrameworkElement control) => control switch
    {
        UserControl { Content: FrameworkElement content } => content,
        _ => control.VisualChildren.Count > 0 && control.VisualChildren[0] is FrameworkElement templateRoot ? templateRoot : control,
    };

    /// <summary>Moves a group to a state, running the generated transition first when one applies.</summary>
    /// <param name="control">The control, or null when the change was requested for an element.</param>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    /// <param name="group">The group that holds the state.</param>
    /// <param name="state">The state to move to.</param>
    /// <param name="useTransitions">Whether a matching transition plays first.</param>
    /// <returns>Always true.</returns>
    private static bool GoToStateInternal(FrameworkElement? control, FrameworkElement stateGroupsRoot, VisualStateGroup? group, VisualState? state, bool useTransitions)
    {
        ArgumentNullException.ThrowIfNull(stateGroupsRoot);
        var entering = state ?? throw new ArgumentNullException(nameof(state));
        _ = group ?? throw new InvalidOperationException("A visual state manager must be given the group that holds the state.");

        var lastState = group.CurrentState;
        if (ReferenceEquals(lastState, entering))
        {
            return true;
        }

        var transition = useTransitions ? GetTransition(group, lastState, entering) : null;
        if (transition is null || (transition.GeneratedDuration == DurationZero && (transition.Storyboard is null || transition.Storyboard.Duration == DurationZero)))
        {
            // Without an interstitial storyboard the state storyboard starts at once and both events follow.
            group.StartNewThenStopOld(stateGroupsRoot, transition?.Storyboard, entering.Storyboard);
            group.RaiseCurrentStateChanging(stateGroupsRoot, lastState, entering, control);
            group.RaiseCurrentStateChanged(stateGroupsRoot, lastState, entering, control);
        }
        else
        {
            RunTransition(control, stateGroupsRoot, group, lastState, entering, transition);
        }

        group.CurrentState = entering;
        return true;
    }

    /// <summary>Runs the explicit and generated storyboards of a transition and starts the state storyboard when both have finished.</summary>
    /// <param name="control">The control, or null when the change was requested for an element.</param>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    /// <param name="group">The group that holds the state.</param>
    /// <param name="lastState">The state the group leaves.</param>
    /// <param name="state">The state the group enters.</param>
    /// <param name="transition">The transition that applies.</param>
    private static void RunTransition(
        FrameworkElement? control,
        FrameworkElement stateGroupsRoot,
        VisualStateGroup group,
        VisualState? lastState,
        VisualState state,
        VisualTransition transition)
    {
        var dynamicTransition = GenerateDynamicTransitionAnimations(stateGroupsRoot, group, state, transition);

        // The state storyboard waits for both the generated and the explicit storyboard.
        transition.DynamicStoryboardCompleted = false;
        dynamicTransition.Completed += (_, _) =>
        {
            if (transition.Storyboard is null || transition.ExplicitStoryboardCompleted)
            {
                FinishTransition(control, stateGroupsRoot, group, lastState, state);
            }

            transition.DynamicStoryboardCompleted = true;
        };

        if (transition.Storyboard is { } explicitStoryboard && transition.ExplicitStoryboardCompleted)
        {
            EventHandler? transitionCompleted = null;
            transitionCompleted = (_, _) =>
            {
                if (transition.DynamicStoryboardCompleted)
                {
                    FinishTransition(control, stateGroupsRoot, group, lastState, state);
                }

                explicitStoryboard.Completed -= transitionCompleted;
                transition.ExplicitStoryboardCompleted = true;
            };

            transition.ExplicitStoryboardCompleted = false;
            explicitStoryboard.Completed += transitionCompleted;
        }

        group.StartNewThenStopOld(stateGroupsRoot, transition.Storyboard, dynamicTransition);
        group.RaiseCurrentStateChanging(stateGroupsRoot, lastState, state, control);
    }

    /// <summary>Starts the state storyboard after a transition and raises the changed event.</summary>
    /// <param name="control">The control, or null when the change was requested for an element.</param>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    /// <param name="group">The group that holds the state.</param>
    /// <param name="lastState">The state the group left.</param>
    /// <param name="state">The state the group entered.</param>
    private static void FinishTransition(FrameworkElement? control, FrameworkElement stateGroupsRoot, VisualStateGroup group, VisualState? lastState, VisualState state)
    {
        if (ShouldRunStateStoryboard(control, stateGroupsRoot, state, group))
        {
            group.StartNewThenStopOld(stateGroupsRoot, state.Storyboard);
        }

        group.RaiseCurrentStateChanged(stateGroupsRoot, lastState, state, control);
    }

    /// <summary>Checks whether the state storyboard should still start once a transition has finished.</summary>
    /// <param name="control">The control, or null.</param>
    /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
    /// <param name="state">The state the transition entered.</param>
    /// <param name="group">The group that holds the state.</param>
    /// <returns>Whether the elements are still in a tree and the group is still in the state.</returns>
    private static bool ShouldRunStateStoryboard(FrameworkElement? control, FrameworkElement stateGroupsRoot, VisualState state, VisualStateGroup group) =>
        IsInTree(control) && IsInTree(stateGroupsRoot) && ReferenceEquals(state, group.CurrentState);

    /// <summary>Checks whether an element is visible or at least attached to a presentation source.</summary>
    /// <param name="element">The element, or null.</param>
    /// <returns>Whether the element is in a tree.</returns>
    private static bool IsInTree(FrameworkElement? element) => element is not { IsVisible: false } || PresentationSource.FromVisual(element) is not null;
}
