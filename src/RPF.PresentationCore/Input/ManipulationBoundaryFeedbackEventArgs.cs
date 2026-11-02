// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides data when a manipulation reports boundary feedback.</summary>
public sealed class ManipulationBoundaryFeedbackEventArgs : InputEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ManipulationBoundaryFeedbackEventArgs"/> class.</summary>
    /// <param name="inputDevice">The device that produced the manipulation.</param>
    /// <param name="manipulationContainer">The element that contains the manipulation.</param>
    /// <param name="manipulators">The manipulators that drive the manipulation.</param>
    /// <param name="boundaryFeedback">The feedback to report at the boundary.</param>
    internal ManipulationBoundaryFeedbackEventArgs(InputDevice inputDevice, IInputElement manipulationContainer, IEnumerable<IManipulator> manipulators, ManipulationDelta boundaryFeedback)
        : base(inputDevice, Environment.TickCount)
    {
        ManipulationContainer = manipulationContainer;
        Manipulators = manipulators;
        BoundaryFeedback = boundaryFeedback;
    }

    /// <summary>Gets the feedback reported at the boundary.</summary>
    public ManipulationDelta BoundaryFeedback { get; }

    /// <summary>Gets the element that contains the manipulation.</summary>
    public IInputElement ManipulationContainer { get; }

    /// <summary>Gets the manipulators that drive the manipulation.</summary>
    public IEnumerable<IManipulator> Manipulators { get; }

    /// <summary>Invokes a <see cref="EventHandler{TEventArgs}"/> for this event data.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (EventHandler<ManipulationBoundaryFeedbackEventArgs>)genericHandler;
        handler(genericTarget, this);
    }
}

#nullable restore annotations
