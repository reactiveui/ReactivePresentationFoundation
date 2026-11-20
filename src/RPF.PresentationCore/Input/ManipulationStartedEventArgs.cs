// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides data when a manipulation starts.</summary>
public sealed class ManipulationStartedEventArgs : InputEventArgs
{
    /// <summary>Stores whether the manipulation has been cancelled.</summary>
    private bool _cancelled;

    /// <summary>Stores whether the manipulation has been completed.</summary>
    private bool _completed;

    /// <summary>Initializes a new instance of the <see cref="ManipulationStartedEventArgs"/> class.</summary>
    /// <param name="inputDevice">The device that started the manipulation.</param>
    /// <param name="manipulationContainer">The element that contains the manipulation.</param>
    /// <param name="manipulationOrigin">The origin of the manipulation.</param>
    /// <param name="manipulators">The manipulators that drive the manipulation.</param>
    internal ManipulationStartedEventArgs(InputDevice inputDevice, IInputElement manipulationContainer, Point manipulationOrigin, IEnumerable<IManipulator> manipulators)
        : base(inputDevice, Environment.TickCount)
    {
        ManipulationContainer = manipulationContainer;
        ManipulationOrigin = manipulationOrigin;
        Manipulators = manipulators;
    }

    /// <summary>Gets the element that contains the manipulation.</summary>
    public IInputElement ManipulationContainer { get; }

    /// <summary>Gets the origin of the manipulation.</summary>
    public Point ManipulationOrigin { get; }

    /// <summary>Gets the manipulators that drive the manipulation.</summary>
    public IEnumerable<IManipulator> Manipulators { get; }

    /// <summary>Gets whether a handler cancelled the manipulation.</summary>
    internal bool IsCancelled => _cancelled;

    /// <summary>Gets whether a handler completed the manipulation.</summary>
    internal bool IsCompleted => _completed;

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

    /// <summary>Completes the manipulation without any further manipulation changes.</summary>
    public void Complete() => _completed = true;

    /// <summary>Invokes a <see cref="EventHandler{TEventArgs}"/> for this event data.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (EventHandler<ManipulationStartedEventArgs>)genericHandler;
        handler(genericTarget, this);
    }
}

#nullable restore annotations
