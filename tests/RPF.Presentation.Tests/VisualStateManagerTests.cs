// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the visual-state groups, states and transitions a control moves between.</summary>
public sealed class VisualStateManagerTests
{
    /// <summary>The state a group starts in.</summary>
    private const string NormalState = "Normal";

    /// <summary>The state that pressing a control moves it to.</summary>
    private const string PressedState = "Pressed";

    /// <summary>A state name that no group holds.</summary>
    private const string UnknownState = "Unknown";

    /// <summary>A new group has no states, no transitions and no current state.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NewGroupStartsEmpty()
    {
        VisualStateGroup group = new();

        await Assert.That(group.States.Count).IsEqualTo(0);
        await Assert.That(group.Transitions.Count).IsEqualTo(0);
        await Assert.That(group.CurrentState).IsNull();
    }

    /// <summary>Moving to a named state makes it the group's current state.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task GoToStateMovesTheGroupToTheNamedState()
    {
        var root = new Border();
        var group = AddGroup(root);

        var moved = VisualStateManager.GoToState(root, PressedState, false);

        await Assert.That(moved).IsTrue();
        await Assert.That(group.CurrentState?.Name).IsEqualTo(PressedState);
    }

    /// <summary>Moving to a state no group holds reports failure and leaves the current state alone.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task GoToUnknownStateReportsFailure()
    {
        var root = new Border();
        var group = AddGroup(root);
        _ = VisualStateManager.GoToState(root, NormalState, false);

        var moved = VisualStateManager.GoToState(root, UnknownState, false);

        await Assert.That(moved).IsFalse();
        await Assert.That(group.CurrentState?.Name).IsEqualTo(NormalState);
    }

    /// <summary>Moving to the state a group is already in succeeds without raising change events.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task GoToCurrentStateRaisesNoEvents()
    {
        var root = new Border();
        var group = AddGroup(root);
        var changes = 0;
        group.CurrentStateChanged += (_, _) => changes++;
        _ = VisualStateManager.GoToState(root, NormalState, false);

        var moved = VisualStateManager.GoToState(root, NormalState, false);

        await Assert.That(moved).IsTrue();
        await Assert.That(changes).IsEqualTo(1);
    }

    /// <summary>The changed event reports the old and new states and the root that holds the groups.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ChangedEventReportsOldAndNewStates()
    {
        var root = new Border();
        var group = AddGroup(root);
        _ = VisualStateManager.GoToState(root, NormalState, false);
        List<VisualStateChangedEventArgs> reports = [];
        group.CurrentStateChanged += (_, args) => reports.Add(args);

        _ = VisualStateManager.GoToState(root, PressedState, false);

        await Assert.That(reports.Count).IsEqualTo(1);
        var reported = reports[0];
        await Assert.That(reported.OldState?.Name).IsEqualTo(NormalState);
        await Assert.That(reported.NewState.Name).IsEqualTo(PressedState);
        await Assert.That(reported.StateGroupsRoot).IsSameReferenceAs(root);
        await Assert.That(reported.Control).IsSameReferenceAs(root);
    }

    /// <summary>An element that holds state groups can be moved directly.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task GoToElementStateMovesTheElementsGroups()
    {
        var root = new Border();
        var group = AddGroup(root);

        var moved = VisualStateManager.GoToElementState(root, PressedState, false);

        await Assert.That(moved).IsTrue();
        await Assert.That(group.CurrentState?.Name).IsEqualTo(PressedState);
    }

    /// <summary>A transition with no storyboard does not prevent the move.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TransitionWithoutStoryboardStillMoves()
    {
        var root = new Border();
        var group = AddGroup(root);
        _ = group.Transitions.Add(new VisualTransition { From = NormalState, To = PressedState });
        _ = VisualStateManager.GoToState(root, NormalState, false);

        var moved = VisualStateManager.GoToState(root, PressedState, true);

        await Assert.That(moved).IsTrue();
        await Assert.That(group.CurrentState?.Name).IsEqualTo(PressedState);
    }

    /// <summary>A new state carries its name and no storyboard until one is assigned.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NewStateHasNoStoryboardUntilOneIsAssigned()
    {
        VisualState state = new() { Name = NormalState };

        await Assert.That(state.Name).IsEqualTo(NormalState);
        await Assert.That(state.Storyboard).IsNull();
    }

    /// <summary>Adds a group with a normal and a pressed state to an element.</summary>
    /// <param name="root">The element that holds the group.</param>
    /// <returns>The group.</returns>
    private static VisualStateGroup AddGroup(FrameworkElement root)
    {
        VisualStateGroup group = new() { Name = "Common" };
        _ = group.States.Add(new VisualState { Name = NormalState });
        _ = group.States.Add(new VisualState { Name = PressedState });
        _ = VisualStateManager.GetVisualStateGroups(root).Add(group);
        return group;
    }
}
