// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/ManipulationDeltaEventArgs.cs.
using System.Collections.Generic;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides data when a manipulation changes, including its deltas, velocities and inertia state.</summary>
public sealed class ManipulationDeltaEventArgs : InputEventArgs
{
    /// <summary>Stores the manipulators, which are read from the device on first use.</summary>
    private IEnumerable<IManipulator> _manipulators;

    /// <summary>Initializes a new instance of the <see cref="ManipulationDeltaEventArgs"/> class.</summary>
    /// <param name="manipulationDevice">The device that produced the manipulation.</param>
    /// <param name="timestamp">The time of the event.</param>
    /// <param name="manipulationContainer">The element that defines the coordinate space.</param>
    /// <param name="origin">The origin of the manipulation.</param>
    /// <param name="delta">The change since the previous event.</param>
    /// <param name="cumulative">The total change since the manipulation started.</param>
    /// <param name="velocities">The current velocities.</param>
    internal ManipulationDeltaEventArgs(
        ManipulationDevice manipulationDevice,
        int timestamp,
        IInputElement manipulationContainer,
        Point origin,
        ManipulationDelta delta,
        ManipulationDelta cumulative,
        ManipulationVelocities velocities)
        : base(manipulationDevice, timestamp)
    {
        ArgumentNullException.ThrowIfNull(delta);
        ArgumentNullException.ThrowIfNull(cumulative);
        ArgumentNullException.ThrowIfNull(velocities);
        RoutedEvent = UIElement.ManipulationDeltaEvent;
        ManipulationContainer = manipulationContainer;
        ManipulationOrigin = origin;
        DeltaManipulation = delta;
        CumulativeManipulation = cumulative;
        Velocities = velocities;
    }

    /// <summary>Gets the total change since the manipulation started.</summary>
    public ManipulationDelta CumulativeManipulation { get; }

    /// <summary>Gets the change since the previous event.</summary>
    public ManipulationDelta DeltaManipulation { get; }

    /// <summary>Gets whether inertia produced the event.</summary>
    public bool IsInertial { get; internal init; }

    /// <summary>Gets the element that defines the coordinate space of the other properties.</summary>
    public IInputElement ManipulationContainer { get; }

    /// <summary>Gets the origin of the manipulation.</summary>
    public Point ManipulationOrigin { get; }

    /// <summary>Gets the manipulators that drive the manipulation.</summary>
    public IEnumerable<IManipulator> Manipulators => _manipulators ??= ((ManipulationDevice)Device).GetManipulatorsReadOnly();

    /// <summary>Gets the current velocities of the manipulation.</summary>
    public ManipulationVelocities Velocities { get; }

    /// <summary>Gets the manipulation the handlers did not use, in the global coordinate space.</summary>
    internal ManipulationDelta UnusedManipulation { get; private set; }

    /// <summary>Gets whether a handler requested that the manipulation complete.</summary>
    internal bool RequestedComplete { get; private set; }

    /// <summary>Gets whether a handler requested that the manipulation complete with inertia.</summary>
    internal bool RequestedInertia { get; private set; }

    /// <summary>Gets whether a handler requested to cancel the manipulation.</summary>
    internal bool RequestedCancel { get; private set; }

    /// <summary>Reports that the manipulation went beyond a boundary, so that boundary feedback can be shown.</summary>
    /// <param name="unusedManipulation">The part of the manipulation that was not used.</param>
    public void ReportBoundaryFeedback(ManipulationDelta unusedManipulation)
    {
        ArgumentNullException.ThrowIfNull(unusedManipulation);
        UnusedManipulation = unusedManipulation;
    }

    /// <summary>Completes the manipulation without any inertia.</summary>
    public void Complete()
    {
        RequestedComplete = true;
        RequestedInertia = false;
        RequestedCancel = false;
    }

    /// <summary>Completes the manipulation and lets inertia continue it.</summary>
    public void StartInertia()
    {
        RequestedComplete = true;
        RequestedInertia = true;
        RequestedCancel = false;
    }

    /// <summary>Cancels the manipulation, which is not possible during inertia.</summary>
    /// <returns>Whether the manipulation was cancelled.</returns>
    public bool Cancel()
    {
        if (IsInertial)
        {
            return false;
        }

        RequestedCancel = true;
        RequestedComplete = false;
        RequestedInertia = false;
        return true;
    }

    /// <summary>Invokes a handler of this event.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        ArgumentNullException.ThrowIfNull(genericHandler);
        ArgumentNullException.ThrowIfNull(genericTarget);
        if (RoutedEvent == UIElement.ManipulationDeltaEvent)
        {
            ((EventHandler<ManipulationDeltaEventArgs>)genericHandler)(genericTarget, this);
            return;
        }

        base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

#nullable restore annotations
