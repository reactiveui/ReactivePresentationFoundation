// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/ManipulationStartedEventArgs.cs.
using System.Collections.Generic;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides data when a manipulation starts.</summary>
public sealed class ManipulationStartedEventArgs : InputEventArgs
{
    /// <summary>Stores the manipulators, which are read from the device on first use.</summary>
    private IEnumerable<IManipulator> _manipulators;

    /// <summary>Initializes a new instance of the <see cref="ManipulationStartedEventArgs"/> class.</summary>
    /// <param name="manipulationDevice">The device that started the manipulation.</param>
    /// <param name="timestamp">The time of the event.</param>
    /// <param name="manipulationContainer">The element that defines the coordinate space.</param>
    /// <param name="origin">The origin of the manipulation.</param>
    internal ManipulationStartedEventArgs(ManipulationDevice manipulationDevice, int timestamp, IInputElement manipulationContainer, Point origin)
        : base(manipulationDevice, timestamp)
    {
        RoutedEvent = UIElement.ManipulationStartedEvent;
        ManipulationContainer = manipulationContainer;
        ManipulationOrigin = origin;
    }

    /// <summary>Gets the element that defines the coordinate space of the other properties.</summary>
    public IInputElement ManipulationContainer { get; }

    /// <summary>Gets the origin of the manipulation.</summary>
    public Point ManipulationOrigin { get; }

    /// <summary>Gets the manipulators that drive the manipulation.</summary>
    public IEnumerable<IManipulator> Manipulators => _manipulators ??= ((ManipulationDevice)Device).GetManipulatorsReadOnly();

    /// <summary>Gets whether a handler requested that the manipulation complete.</summary>
    internal bool RequestedComplete { get; private set; }

    /// <summary>Gets whether a handler requested to cancel the manipulation.</summary>
    internal bool RequestedCancel { get; private set; }

    /// <summary>Completes the manipulation without any inertia.</summary>
    public void Complete()
    {
        RequestedComplete = true;
        RequestedCancel = false;
    }

    /// <summary>Cancels the manipulation.</summary>
    /// <returns>Always true.</returns>
    public bool Cancel()
    {
        RequestedCancel = true;
        RequestedComplete = false;
        return true;
    }

    /// <summary>Invokes a handler of this event.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        ArgumentNullException.ThrowIfNull(genericHandler);
        ArgumentNullException.ThrowIfNull(genericTarget);
        if (RoutedEvent == UIElement.ManipulationStartedEvent)
        {
            ((EventHandler<ManipulationStartedEventArgs>)genericHandler)(genericTarget, this);
            return;
        }

        base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

#nullable restore annotations
