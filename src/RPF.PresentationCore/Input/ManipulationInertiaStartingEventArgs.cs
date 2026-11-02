// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides data before inertia starts for a manipulation, so that a handler can configure or cancel it.</summary>
public sealed class ManipulationInertiaStartingEventArgs : InputEventArgs
{
    /// <summary>Stores whether the inertia has been cancelled.</summary>
    private bool _cancelled;

    /// <summary>Initializes a new instance of the <see cref="ManipulationInertiaStartingEventArgs"/> class.</summary>
    /// <param name="inputDevice">The device that produced the manipulation.</param>
    /// <param name="manipulationContainer">The element that contains the manipulation.</param>
    /// <param name="manipulationOrigin">The origin of the manipulation.</param>
    /// <param name="manipulators">The manipulators that drive the manipulation.</param>
    /// <param name="initialVelocities">The velocities at the start of inertia.</param>
    internal ManipulationInertiaStartingEventArgs(
        InputDevice inputDevice,
        IInputElement manipulationContainer,
        Point manipulationOrigin,
        IEnumerable<IManipulator> manipulators,
        ManipulationVelocities initialVelocities)
        : base(inputDevice, Environment.TickCount)
    {
        ManipulationContainer = manipulationContainer;
        ManipulationOrigin = manipulationOrigin;
        Manipulators = manipulators;
        InitialVelocities = initialVelocities;
        ExpansionBehavior = new();
        RotationBehavior = new();
        TranslationBehavior = new();
    }

    /// <summary>Gets or sets how the expansion slows during inertia.</summary>
    public InertiaExpansionBehavior ExpansionBehavior { get; set; }

    /// <summary>Gets the velocities at the start of inertia.</summary>
    public ManipulationVelocities InitialVelocities { get; }

    /// <summary>Gets the element that contains the manipulation.</summary>
    public IInputElement ManipulationContainer { get; }

    /// <summary>Gets or sets the origin of the manipulation.</summary>
    public Point ManipulationOrigin { get; set; }

    /// <summary>Gets the manipulators that drive the manipulation.</summary>
    public IEnumerable<IManipulator> Manipulators { get; }

    /// <summary>Gets or sets how the rotation slows during inertia.</summary>
    public InertiaRotationBehavior RotationBehavior { get; set; }

    /// <summary>Gets or sets how the translation slows during inertia.</summary>
    public InertiaTranslationBehavior TranslationBehavior { get; set; }

    /// <summary>Gets the parameters set for the inertia engine.</summary>
    internal InertiaParameters2D InertiaParameter { get; private set; }

    /// <summary>Attempts to cancel the inertia.</summary>
    /// <returns>Whether the inertia was cancelled, which is false when it was already cancelled.</returns>
    public bool Cancel()
    {
        if (_cancelled)
        {
            return false;
        }

        _cancelled = true;
        return true;
    }

    /// <summary>Sets the parameters that the inertia engine uses.</summary>
    /// <param name="parameter">The inertia parameters.</param>
    public void SetInertiaParameter(InertiaParameters2D parameter) => InertiaParameter = parameter;

    /// <summary>Invokes a <see cref="EventHandler{TEventArgs}"/> for this event data.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (EventHandler<ManipulationInertiaStartingEventArgs>)genericHandler;
        handler(genericTarget, this);
    }
}

#nullable restore annotations
