// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the per-element manipulation settings, the manipulator list, and that no manipulation is ever active on this platform.</summary>
[NotInParallel]
public sealed class ManipulationTests
{
    /// <summary>The pivot center x coordinate the checks use.</summary>
    private const double PivotX = 1;

    /// <summary>The pivot center y coordinate the checks use.</summary>
    private const double PivotY = 2;

    /// <summary>The pivot radius the checks use.</summary>
    private const double PivotRadius = 3;

    /// <summary>An element has no manipulation settings until they are set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementHasNoManipulationSettingsByDefault()
    {
        var element = new Border();
        await Assert.That(Manipulation.GetManipulationMode(element)).IsEqualTo(ManipulationModes.None);
        await Assert.That(Manipulation.GetManipulationContainer(element)).IsNull();
        await Assert.That(Manipulation.GetManipulationPivot(element)).IsNull();
        await Assert.That(Manipulation.IsManipulationActive(element)).IsFalse();
    }

    /// <summary>The mode, container and pivot are kept per element, and a null container or pivot clears it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ModeContainerAndPivotAreKeptPerElement()
    {
        var element = new Border();
        var other = new Border();
        var container = new Border();
        var pivot = new ManipulationPivot(new Point(PivotX, PivotY), PivotRadius);
        const ManipulationModes modes = ManipulationModes.Translate | ManipulationModes.Rotate;

        Manipulation.SetManipulationMode(element, modes);
        Manipulation.SetManipulationContainer(element, container);
        Manipulation.SetManipulationPivot(element, pivot);

        await Assert.That(Manipulation.GetManipulationMode(element)).IsEqualTo(modes);
        await Assert.That(Manipulation.GetManipulationContainer(element)).IsSameReferenceAs(container);
        await Assert.That(Manipulation.GetManipulationPivot(element)).IsSameReferenceAs(pivot);
        await Assert.That(Manipulation.GetManipulationMode(other)).IsEqualTo(ManipulationModes.None);

        Manipulation.SetManipulationContainer(element, null);
        Manipulation.SetManipulationPivot(element, null);
        await Assert.That(Manipulation.GetManipulationContainer(element)).IsNull();
        await Assert.That(Manipulation.GetManipulationPivot(element)).IsNull();
    }

    /// <summary>Completing a manipulation notifies only the manipulators still added, once each, and no manipulation becomes active.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompleteManipulationNotifiesTheRemainingManipulators()
    {
        var element = new Border();
        var kept = new StubManipulator();
        var removed = new StubManipulator();
        Manipulation.AddManipulator(element, kept);
        Manipulation.AddManipulator(element, kept);
        Manipulation.AddManipulator(element, removed);
        Manipulation.RemoveManipulator(element, removed);
        Manipulation.SetManipulationParameter(element, null);

        Manipulation.CompleteManipulation(element);
        Manipulation.StartInertia(element);

        await Assert.That(kept.EndedCount).IsEqualTo(1);
        await Assert.That(kept.LastCancel).IsFalse();
        await Assert.That(removed.EndedCount).IsEqualTo(0);
        await Assert.That(Manipulation.IsManipulationActive(element)).IsFalse();
    }

    /// <summary>The manipulation members reject a null element, and adding reject a null manipulator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullElementsAndManipulatorsAreRejected()
    {
        var element = new Border();
        await Assert.That(static () => Manipulation.AddManipulator(null!, new StubManipulator())).Throws<ArgumentNullException>();
        await Assert.That(() => Manipulation.AddManipulator(element, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Manipulation.CompleteManipulation(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Manipulation.GetManipulationMode(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Manipulation.IsManipulationActive(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>A manipulator that never reports a position, used to fill an element's manipulator list.</summary>
    private sealed class StubManipulator : IManipulator
    {
        /// <summary>Stores the subscribers to the updated event.</summary>
        private EventHandler? _updated;

        /// <summary>Occurs when the manipulator changes.</summary>
        public event EventHandler Updated
        {
            add => _updated += value;
            remove => _updated -= value;
        }

        /// <summary>Gets the manipulator identifier, which is always zero.</summary>
        public int Id => 0;

        /// <summary>Gets how many times the manipulation ended.</summary>
        public int EndedCount { get; private set; }

        /// <summary>Gets whether the last manipulation end was a cancellation.</summary>
        public bool LastCancel { get; private set; }

        /// <summary>Gets the manipulator position, which is always the origin.</summary>
        /// <param name="relativeTo">The element to measure against.</param>
        /// <returns>The origin.</returns>
        public Point GetPosition(IInputElement relativeTo)
        {
            _ = relativeTo;
            return default;
        }

        /// <summary>Records that the manipulation ended.</summary>
        /// <param name="cancel">Whether the manipulation was cancelled.</param>
        public void ManipulationEnded(bool cancel)
        {
            EndedCount++;
            LastCancel = cancel;
        }
    }
}
