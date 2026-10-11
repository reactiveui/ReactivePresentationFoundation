// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

#nullable disable annotations

/// <summary>Verifies the manipulator contract can be implemented and observed.</summary>
public sealed class IManipulatorTests
{
    /// <summary>The identifier used by the test manipulator.</summary>
    private const int ManipulatorId = 7;

    /// <summary>The position reported by the test manipulator.</summary>
    private static readonly Point ReportedPosition = new(10, 20);

    /// <summary>An implementation exposes its identifier, position, end notification and update event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplementationExposesIdentityPositionAndUpdates()
    {
        var manipulator = new FixedManipulator(ManipulatorId, ReportedPosition);
        IManipulator contract = manipulator;
        var updates = 0;
        EventHandler handler = (_, _) => updates++;
        contract.Updated += handler;
        manipulator.RaiseUpdated();
        await Assert.That(contract.Id).IsEqualTo(ManipulatorId);
        await Assert.That(contract.GetPosition(null!)).IsEqualTo(ReportedPosition);
        contract.ManipulationEnded(cancel: true);
        await Assert.That(manipulator.EndedWithCancel).IsTrue();
        await Assert.That(updates).IsEqualTo(1);
        contract.Updated -= handler;
        manipulator.RaiseUpdated();
        await Assert.That(updates).IsEqualTo(1);
    }

    /// <summary>A minimal manipulator that records how the contract was used.</summary>
    private sealed class FixedManipulator : IManipulator
    {
        /// <summary>The position reported by the manipulator.</summary>
        private readonly Point _position;

        /// <summary>Initializes a new instance of the <see cref="FixedManipulator"/> class.</summary>
        /// <param name="id">The manipulator identifier.</param>
        /// <param name="position">The position reported by the manipulator.</param>
        public FixedManipulator(int id, Point position)
        {
            Id = id;
            _position = position;
        }

        /// <inheritdoc/>
        public event EventHandler Updated;

        /// <summary>Gets whether the manipulation ended with cancellation.</summary>
        public bool EndedWithCancel { get; private set; }

        /// <inheritdoc/>
        public int Id { get; }

        /// <inheritdoc/>
        public Point GetPosition(IInputElement relativeTo) => _position;

        /// <inheritdoc/>
        public void ManipulationEnded(bool cancel) => EndedWithCancel = cancel;

        /// <summary>Raises the update event for the observers under test.</summary>
        public void RaiseUpdated() => Updated?.Invoke(this, EventArgs.Empty);
    }
}

#nullable restore annotations
