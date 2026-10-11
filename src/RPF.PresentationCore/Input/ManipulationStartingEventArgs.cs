// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/ManipulationStartingEventArgs.cs.
using System.Collections.Generic;
using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides data before a manipulation starts, so that a handler can configure or cancel it.</summary>
public sealed class ManipulationStartingEventArgs : InputEventArgs
{
    /// <summary>Stores the parameters set for the manipulation engine.</summary>
    private List<ManipulationParameters2D> _parameters;

    /// <summary>Stores the manipulators, which are read from the device on first use.</summary>
    private IEnumerable<IManipulator> _manipulators;

    /// <summary>Initializes a new instance of the <see cref="ManipulationStartingEventArgs"/> class.</summary>
    /// <param name="manipulationDevice">The device that starts the manipulation.</param>
    /// <param name="timestamp">The time of the event.</param>
    internal ManipulationStartingEventArgs(ManipulationDevice manipulationDevice, int timestamp)
        : base(manipulationDevice, timestamp)
    {
        RoutedEvent = UIElement.ManipulationStartingEvent;
        Mode = ManipulationModes.All;
        IsSingleTouchEnabled = true;
    }

    /// <summary>Gets or sets whether a single touch point can start the manipulation.</summary>
    public bool IsSingleTouchEnabled { get; set; }

    /// <summary>Gets or sets the element that defines the coordinate space of the manipulation.</summary>
    public IInputElement ManipulationContainer { get; set; }

    /// <summary>Gets the manipulators that drive the manipulation.</summary>
    public IEnumerable<IManipulator> Manipulators => _manipulators ??= ((ManipulationDevice)Device).GetManipulatorsReadOnly();

    /// <summary>Gets or sets the manipulation modes that are enabled.</summary>
    /// <exception cref="ArgumentException">The value contains bits that are not manipulation modes.</exception>
    public ManipulationModes Mode
    {
        get;
        set
        {
            if ((value & ~ManipulationModes.All) != 0)
            {
                throw new ArgumentException("The manipulation mode is not valid.", nameof(value));
            }

            field = value;
        }
    }

    /// <summary>Gets or sets the pivot that single-finger manipulation rotates around.</summary>
    public ManipulationPivot Pivot { get; set; }

    /// <summary>Gets the parameters set for the manipulation engine.</summary>
    internal IList<ManipulationParameters2D> Parameters => _parameters;

    /// <summary>Gets whether a handler requested to cancel the manipulation.</summary>
    internal bool RequestedCancel { get; private set; }

    /// <summary>Cancels the manipulation.</summary>
    /// <returns>Always true.</returns>
    public bool Cancel()
    {
        RequestedCancel = true;
        return true;
    }

    /// <summary>Adds parameters that tune the manipulation engine.</summary>
    /// <param name="parameter">The manipulation parameters.</param>
    public void SetManipulationParameter(ManipulationParameters2D parameter) => (_parameters ??= []).Add(parameter);

    /// <summary>Invokes a handler of this event.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        ArgumentNullException.ThrowIfNull(genericHandler);
        ArgumentNullException.ThrowIfNull(genericTarget);
        if (RoutedEvent == UIElement.ManipulationStartingEvent)
        {
            ((EventHandler<ManipulationStartingEventArgs>)genericHandler)(genericTarget, this);
            return;
        }

        base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

#nullable restore annotations
