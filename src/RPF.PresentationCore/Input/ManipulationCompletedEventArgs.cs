// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides data when a manipulation completes.</summary>
public sealed class ManipulationCompletedEventArgs : InputEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ManipulationCompletedEventArgs"/> class.</summary>
    /// <param name="inputDevice">The device that produced the manipulation.</param>
    /// <param name="manipulationContainer">The element that contains the manipulation.</param>
    /// <param name="manipulationOrigin">The origin of the manipulation.</param>
    /// <param name="manipulators">The manipulators that drove the manipulation.</param>
    /// <param name="totalManipulation">The total change over the manipulation.</param>
    /// <param name="finalVelocities">The velocities when the manipulation ended.</param>
    /// <param name="isInertial">Whether the manipulation ended in inertia.</param>
    internal ManipulationCompletedEventArgs(
        InputDevice inputDevice,
        IInputElement manipulationContainer,
        Point manipulationOrigin,
        IEnumerable<IManipulator> manipulators,
        ManipulationDelta totalManipulation,
        ManipulationVelocities finalVelocities,
        bool isInertial)
        : base(inputDevice, Environment.TickCount)
    {
        ManipulationContainer = manipulationContainer;
        ManipulationOrigin = manipulationOrigin;
        Manipulators = manipulators;
        TotalManipulation = totalManipulation;
        FinalVelocities = finalVelocities;
        IsInertial = isInertial;
    }

    /// <summary>Gets the velocities when the manipulation ended.</summary>
    public ManipulationVelocities FinalVelocities { get; }

    /// <summary>Gets whether the manipulation ended in inertia.</summary>
    public bool IsInertial { get; }

    /// <summary>Gets the element that contains the manipulation.</summary>
    public IInputElement ManipulationContainer { get; }

    /// <summary>Gets the origin of the manipulation.</summary>
    public Point ManipulationOrigin { get; }

    /// <summary>Gets the manipulators that drove the manipulation.</summary>
    public IEnumerable<IManipulator> Manipulators { get; }

    /// <summary>Gets the total change over the manipulation.</summary>
    public ManipulationDelta TotalManipulation { get; }

    /// <summary>Attempts to cancel the manipulation. A completed manipulation has already ended, so it cannot be cancelled.</summary>
    /// <returns>Always false, because the manipulation has already completed.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1493", Justification = "Preserves the WPF Cancel method, which always reports that a completed manipulation was not cancelled.")]
    public bool Cancel() => false;

    /// <summary>Invokes a <see cref="EventHandler{TEventArgs}"/> for this event data.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (EventHandler<ManipulationCompletedEventArgs>)genericHandler;
        handler(genericTarget, this);
    }
}

#nullable restore annotations
