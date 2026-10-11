// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/ManipulationCompletedEventArgs.cs.
using System.Collections.Generic;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides data when a manipulation completes.</summary>
public sealed class ManipulationCompletedEventArgs : InputEventArgs
{
    /// <summary>Stores the manipulators, which are read from the device on first use.</summary>
    private IEnumerable<IManipulator> _manipulators;

    /// <summary>Initializes a new instance of the <see cref="ManipulationCompletedEventArgs"/> class.</summary>
    /// <param name="manipulationDevice">The device that produced the manipulation.</param>
    /// <param name="timestamp">The time of the event.</param>
    /// <param name="manipulationContainer">The element that defines the coordinate space.</param>
    /// <param name="origin">The origin of the manipulation.</param>
    /// <param name="total">The total change over the manipulation.</param>
    /// <param name="velocities">The velocities when the manipulation ended.</param>
    /// <param name="isInertial">Whether the manipulation ended in inertia.</param>
    internal ManipulationCompletedEventArgs(
        ManipulationDevice manipulationDevice,
        int timestamp,
        IInputElement manipulationContainer,
        Point origin,
        ManipulationDelta total,
        ManipulationVelocities velocities,
        bool isInertial)
        : base(manipulationDevice, timestamp)
    {
        ArgumentNullException.ThrowIfNull(total);
        ArgumentNullException.ThrowIfNull(velocities);
        RoutedEvent = UIElement.ManipulationCompletedEvent;
        ManipulationContainer = manipulationContainer;
        ManipulationOrigin = origin;
        TotalManipulation = total;
        FinalVelocities = velocities;
        IsInertial = isInertial;
    }

    /// <summary>Gets the velocities when the manipulation ended.</summary>
    public ManipulationVelocities FinalVelocities { get; }

    /// <summary>Gets whether the manipulation ended in inertia.</summary>
    public bool IsInertial { get; }

    /// <summary>Gets the element that defines the coordinate space of the other properties.</summary>
    public IInputElement ManipulationContainer { get; }

    /// <summary>Gets the origin of the manipulation.</summary>
    public Point ManipulationOrigin { get; }

    /// <summary>Gets the manipulators that drove the manipulation.</summary>
    public IEnumerable<IManipulator> Manipulators => _manipulators ??= ((ManipulationDevice)Device).GetManipulatorsReadOnly();

    /// <summary>Gets the total change over the manipulation.</summary>
    public ManipulationDelta TotalManipulation { get; }

    /// <summary>Gets whether a handler requested to cancel the manipulation.</summary>
    internal bool RequestedCancel { get; private set; }

    /// <summary>Cancels the manipulation, which is not possible once inertia produced the completion.</summary>
    /// <returns>Whether the manipulation was cancelled.</returns>
    public bool Cancel()
    {
        if (IsInertial)
        {
            return false;
        }

        RequestedCancel = true;
        return true;
    }

    /// <summary>Invokes a handler of this event.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        ArgumentNullException.ThrowIfNull(genericHandler);
        ArgumentNullException.ThrowIfNull(genericTarget);
        if (RoutedEvent == UIElement.ManipulationCompletedEvent)
        {
            ((EventHandler<ManipulationCompletedEventArgs>)genericHandler)(genericTarget, this);
            return;
        }

        base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

#nullable restore annotations
