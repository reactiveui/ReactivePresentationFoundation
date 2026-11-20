// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/ManipulationBoundaryFeedbackEventArgs.cs.
using System.Collections.Generic;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides data when a manipulation reports boundary feedback.</summary>
public sealed class ManipulationBoundaryFeedbackEventArgs : InputEventArgs
{
    /// <summary>Stores the manipulators, which are read from the device on first use.</summary>
    private IEnumerable<IManipulator> _manipulators;

    /// <summary>Initializes a new instance of the <see cref="ManipulationBoundaryFeedbackEventArgs"/> class.</summary>
    /// <param name="manipulationDevice">The device that produced the manipulation.</param>
    /// <param name="timestamp">The time of the event.</param>
    /// <param name="manipulationContainer">The element that defines the coordinate space.</param>
    /// <param name="boundaryFeedback">The feedback to report at the boundary.</param>
    internal ManipulationBoundaryFeedbackEventArgs(
        ManipulationDevice manipulationDevice,
        int timestamp,
        IInputElement manipulationContainer,
        ManipulationDelta boundaryFeedback)
        : base(manipulationDevice, timestamp)
    {
        RoutedEvent = UIElement.ManipulationBoundaryFeedbackEvent;
        ManipulationContainer = manipulationContainer;
        BoundaryFeedback = boundaryFeedback;
    }

    /// <summary>Gets the excess part of a direct manipulation.</summary>
    public ManipulationDelta BoundaryFeedback { get; }

    /// <summary>Gets the element that defines the coordinate space of the other properties.</summary>
    public IInputElement ManipulationContainer { get; }

    /// <summary>Gets the manipulators that drive the manipulation.</summary>
    public IEnumerable<IManipulator> Manipulators => _manipulators ??= ((ManipulationDevice)Device).GetManipulatorsReadOnly();

    /// <summary>Gets or sets the function that compensates manipulator positions for the boundary feedback.</summary>
    internal Func<Point, Point> CompensateForBoundaryFeedback { get; set; }

    /// <summary>Invokes a handler of this event.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        ArgumentNullException.ThrowIfNull(genericHandler);
        ArgumentNullException.ThrowIfNull(genericTarget);
        if (RoutedEvent == UIElement.ManipulationBoundaryFeedbackEvent)
        {
            ((EventHandler<ManipulationBoundaryFeedbackEventArgs>)genericHandler)(genericTarget, this);
            return;
        }

        base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

#nullable restore annotations
