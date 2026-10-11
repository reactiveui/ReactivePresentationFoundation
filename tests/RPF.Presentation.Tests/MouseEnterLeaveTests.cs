// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the pointer raises enter and leave along the visual chain it moves across.</summary>
[NotInParallel]
public sealed class MouseEnterLeaveTests
{
    /// <summary>The expected sequence when the pointer first enters a child, deepest last.</summary>
    private const string EnterChildSequence = "parent enter,child enter";

    /// <summary>The expected sequence when the pointer leaves a child for its parent.</summary>
    private const string LeaveChildSequence = "child leave";

    /// <summary>The expected sequence when the pointer leaves the parent for a sibling tree.</summary>
    private const string LeaveParentSequence = "parent leave,other enter";

    /// <summary>The element-local position used by every move.</summary>
    private static readonly Point MovePosition = new(1, 1);

    /// <summary>Enter and leave are raised on the chain of elements the pointer crosses.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterAndLeaveFollowTheVisualChain()
    {
        var parent = new Border();
        var child = new Border();
        var other = new Border();
        parent.Child = child;
        var events = new List<string>();
        parent.MouseEnter += (_, _) => events.Add("parent enter");
        parent.MouseLeave += (_, _) => events.Add("parent leave");
        child.MouseEnter += (_, _) => events.Add("child enter");
        child.MouseLeave += (_, _) => events.Add("child leave");
        other.MouseEnter += (_, _) => events.Add("other enter");

        child.DispatchPointerMoved(MovePosition);
        await Assert.That(string.Join(",", events)).IsEqualTo(EnterChildSequence);

        events.Clear();
        parent.DispatchPointerMoved(MovePosition);
        await Assert.That(string.Join(",", events)).IsEqualTo(LeaveChildSequence);

        events.Clear();
        other.DispatchPointerMoved(MovePosition);
        await Assert.That(string.Join(",", events)).IsEqualTo(LeaveParentSequence);
    }

    /// <summary>Enter and leave events carry the mouse enter and leave routed events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterAndLeaveEventsCarryTheirRoutedEvent()
    {
        var element = new Border();
        var routed = new List<RoutedEvent>();
        element.MouseEnter += (_, e) => routed.Add(e.RoutedEvent);
        element.DispatchPointerMoved(MovePosition);
        await Assert.That(routed.Count).IsEqualTo(1);
        await Assert.That(routed[0]).IsSameReferenceAs(Mouse.MouseEnterEvent);
    }
}
