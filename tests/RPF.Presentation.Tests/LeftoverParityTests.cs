// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Tests the leftover parity members.</summary>
public sealed class LeftoverParityTests
{
    /// <summary>Verifies the trigger action collections are created lazily and are stable.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task TriggerEnterActionsAreStable()
    {
        var trigger = new Trigger();

        await Assert.That(trigger.EnterActions).IsSameReferenceAs(trigger.EnterActions);
        await Assert.That(trigger.ExitActions.Count).IsEqualTo(0);
    }

    /// <summary>Verifies drawing attributes compare by value with the equality operator.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task DrawingAttributesEqualityOperator()
    {
        var first = new DrawingAttributes();
        var second = new DrawingAttributes();

        await Assert.That(first == second).IsTrue();
        await Assert.That(first != second).IsFalse();
    }

    /// <summary>Verifies a visual 3D reports no animated properties by default.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task Visual3DHasNoAnimatedPropertiesByDefault()
    {
        var visual = new ModelVisual3D();

        await Assert.That(visual.HasAnimatedProperties).IsFalse();
    }
}
