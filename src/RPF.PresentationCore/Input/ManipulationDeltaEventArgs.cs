// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides data when a manipulation changes, including its deltas, velocities and inertia state.</summary>
public sealed class ManipulationDeltaEventArgs : InputEventArgs
{
    /// <summary>Stores whether the manipulation has been cancelled.</summary>
    private bool _cancelled;

    /// <summary>Stores whether the manipulation has been completed.</summary>
    private bool _completed;

    /// <summary>Initializes a new instance of the <see cref="ManipulationDeltaEventArgs"/> class.</summary>
    /// <param name="inputDevice">The device that produced the manipulation.</param>
    /// <param name="manipulationContainer">The element that contains the manipulation.</param>
    /// <param name="manipulationOrigin">The origin of the manipulation.</param>
    /// <param name="manipulators">The manipulators that drive the manipulation.</param>
    /// <param name="deltaManipulation">The change since the previous event.</param>
    /// <param name="cumulativeManipulation">The total change since the manipulation started.</param>
    /// <param name="velocities">The current velocities.</param>
    internal ManipulationDeltaEventArgs(
        InputDevice inputDevice,
        IInputElement manipulationContainer,
        Point manipulationOrigin,
        IEnumerable<IManipulator> manipulators,
        ManipulationDelta deltaManipulation,
        ManipulationDelta cumulativeManipulation,
        ManipulationVelocities velocities)
        : base(inputDevice, Environment.TickCount)
    {
        ManipulationContainer = manipulationContainer;
        ManipulationOrigin = manipulationOrigin;
        Manipulators = manipulators;
        DeltaManipulation = deltaManipulation;
        CumulativeManipulation = cumulativeManipulation;
        Velocities = velocities;
    }

    /// <summary>Gets the total change since the manipulation started.</summary>
    public ManipulationDelta CumulativeManipulation { get; }

    /// <summary>Gets the change since the previous event.</summary>
    public ManipulationDelta DeltaManipulation { get; }

    /// <summary>Gets whether the manipulation is in inertia.</summary>
    public bool IsInertial { get; internal set; }

    /// <summary>Gets the element that contains the manipulation.</summary>
    public IInputElement ManipulationContainer { get; }

    /// <summary>Gets the origin of the manipulation.</summary>
    public Point ManipulationOrigin { get; }

    /// <summary>Gets the manipulators that drive the manipulation.</summary>
    public IEnumerable<IManipulator> Manipulators { get; }

    /// <summary>Gets the current velocities of the manipulation.</summary>
    public ManipulationVelocities Velocities { get; }

    /// <summary>Gets whether a handler cancelled the manipulation.</summary>
    internal bool IsCancelled => _cancelled;

    /// <summary>Gets whether a handler completed the manipulation.</summary>
    internal bool IsCompleted => _completed;

    /// <summary>Gets whether inertia has been started for the manipulation.</summary>
    internal bool IsInertiaStarted { get; private set; }

    /// <summary>Gets the most recent boundary feedback reported for the manipulation.</summary>
    internal ManipulationDelta ReportedBoundaryFeedback { get; private set; }

    /// <summary>Attempts to cancel the manipulation.</summary>
    /// <returns>Whether the manipulation was cancelled, which is false when it was already cancelled or completed.</returns>
    public bool Cancel()
    {
        if (_cancelled || _completed)
        {
            return false;
        }

        _cancelled = true;
        return true;
    }

    /// <summary>Completes the manipulation.</summary>
    public void Complete() => _completed = true;

    /// <summary>Records boundary feedback for the manipulation engine.</summary>
    /// <param name="unusedManipulation">The boundary feedback to record.</param>
    public void ReportBoundaryFeedback(ManipulationDelta unusedManipulation) => ReportedBoundaryFeedback = unusedManipulation;

    /// <summary>Starts inertia for the manipulation.</summary>
    public void StartInertia() => IsInertiaStarted = true;

    /// <summary>Invokes a <see cref="EventHandler{TEventArgs}"/> for this event data.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (EventHandler<ManipulationDeltaEventArgs>)genericHandler;
        handler(genericTarget, this);
    }
}

#nullable restore annotations
