// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides data before a manipulation starts, so that a handler can configure or cancel it.</summary>
public sealed class ManipulationStartingEventArgs : InputEventArgs
{
    /// <summary>Stores whether the manipulation has been cancelled.</summary>
    private bool _cancelled;

    /// <summary>Initializes a new instance of the <see cref="ManipulationStartingEventArgs"/> class.</summary>
    /// <param name="inputDevice">The device that is starting the manipulation.</param>
    /// <param name="manipulationContainer">The element that contains the manipulation.</param>
    /// <param name="manipulators">The manipulators that drive the manipulation.</param>
    internal ManipulationStartingEventArgs(InputDevice inputDevice, IInputElement manipulationContainer, IEnumerable<IManipulator> manipulators)
        : base(inputDevice, Environment.TickCount)
    {
        ManipulationContainer = manipulationContainer;
        Manipulators = manipulators;
        Mode = ManipulationModes.All;
        IsSingleTouchEnabled = true;
    }

    /// <summary>Gets or sets whether a single touch point can start the manipulation.</summary>
    public bool IsSingleTouchEnabled { get; set; }

    /// <summary>Gets or sets the element that contains the manipulation.</summary>
    public IInputElement ManipulationContainer { get; set; }

    /// <summary>Gets the manipulators that drive the manipulation.</summary>
    public IEnumerable<IManipulator> Manipulators { get; }

    /// <summary>Gets or sets the manipulation modes that are enabled.</summary>
    public ManipulationModes Mode { get; set; }

    /// <summary>Gets or sets the pivot that the manipulation rotates and scales around.</summary>
    public ManipulationPivot Pivot { get; set; }

    /// <summary>Gets whether a handler cancelled the manipulation.</summary>
    internal bool IsCancelled => _cancelled;

    /// <summary>Gets the parameters set for the manipulation engine.</summary>
    internal ManipulationParameters2D ManipulationParameter { get; private set; }

    /// <summary>Attempts to cancel the manipulation.</summary>
    /// <returns>Whether the manipulation was cancelled, which is false when it was already cancelled.</returns>
    public bool Cancel()
    {
        if (_cancelled)
        {
            return false;
        }

        _cancelled = true;
        return true;
    }

    /// <summary>Sets the parameters that the manipulation engine uses for the manipulation.</summary>
    /// <param name="parameter">The manipulation parameters.</param>
    public void SetManipulationParameter(ManipulationParameters2D parameter) => ManipulationParameter = parameter;

    /// <summary>Invokes a <see cref="EventHandler{TEventArgs}"/> for this event data.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (EventHandler<ManipulationStartingEventArgs>)genericHandler;
        handler(genericTarget, this);
    }
}

#nullable restore annotations
