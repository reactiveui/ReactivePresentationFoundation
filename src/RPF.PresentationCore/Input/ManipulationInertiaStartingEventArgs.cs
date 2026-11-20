// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/ManipulationInertiaStartingEventArgs.cs.
using System.Collections.Generic;
using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides data before inertia starts for a manipulation, so that a handler can configure or cancel it.</summary>
public sealed class ManipulationInertiaStartingEventArgs : InputEventArgs
{
    /// <summary>Stores whether this inertia follows another inertia, which cannot be cancelled.</summary>
    private readonly bool _isInInertia;

    /// <summary>Stores the manipulators, which are read from the device on first use.</summary>
    private IEnumerable<IManipulator> _manipulators;

    /// <summary>Stores the additional inertia parameters.</summary>
    private List<InertiaParameters2D> _inertiaParameters;

    /// <summary>Stores the translation behavior.</summary>
    private InertiaTranslationBehavior _translationBehavior;

    /// <summary>Stores the rotation behavior.</summary>
    private InertiaRotationBehavior _rotationBehavior;

    /// <summary>Stores the expansion behavior.</summary>
    private InertiaExpansionBehavior _expansionBehavior;

    /// <summary>Initializes a new instance of the <see cref="ManipulationInertiaStartingEventArgs"/> class.</summary>
    /// <param name="manipulationDevice">The device that produced the manipulation.</param>
    /// <param name="timestamp">The time of the event.</param>
    /// <param name="manipulationContainer">The element that defines the coordinate space.</param>
    /// <param name="origin">The origin of the manipulation.</param>
    /// <param name="initialVelocities">The velocities at the start of inertia.</param>
    /// <param name="isInInertia">Whether the event follows another inertia.</param>
    internal ManipulationInertiaStartingEventArgs(
        ManipulationDevice manipulationDevice,
        int timestamp,
        IInputElement manipulationContainer,
        Point origin,
        ManipulationVelocities initialVelocities,
        bool isInInertia)
        : base(manipulationDevice, timestamp)
    {
        ArgumentNullException.ThrowIfNull(initialVelocities);
        RoutedEvent = UIElement.ManipulationInertiaStartingEvent;
        ManipulationContainer = manipulationContainer;
        ManipulationOrigin = origin;
        InitialVelocities = initialVelocities;
        _isInInertia = isInInertia;
    }

    /// <summary>Gets or sets how the size changes due to inertia; reading it creates a behavior that starts with the initial velocity.</summary>
    public InertiaExpansionBehavior ExpansionBehavior
    {
        get => _expansionBehavior ??= new(InitialVelocities.ExpansionVelocity);
        set => _expansionBehavior = value;
    }

    /// <summary>Gets the calculated velocities at the start of inertia.</summary>
    public ManipulationVelocities InitialVelocities { get; }

    /// <summary>Gets the element that defines the coordinate space of the other properties.</summary>
    public IInputElement ManipulationContainer { get; }

    /// <summary>Gets the manipulators that drive the manipulation.</summary>
    public IEnumerable<IManipulator> Manipulators => _manipulators ??= ((ManipulationDevice)Device).GetManipulatorsReadOnly();

    /// <summary>Gets or sets the origin of the manipulation.</summary>
    public Point ManipulationOrigin { get; set; }

    /// <summary>Gets or sets how the angle changes due to inertia; reading it creates a behavior that starts with the initial velocity.</summary>
    public InertiaRotationBehavior RotationBehavior
    {
        get => _rotationBehavior ??= new(InitialVelocities.AngularVelocity);
        set => _rotationBehavior = value;
    }

    /// <summary>Gets or sets how the position changes due to inertia; reading it creates a behavior that starts with the initial velocity.</summary>
    public InertiaTranslationBehavior TranslationBehavior
    {
        get => _translationBehavior ??= new(InitialVelocities.LinearVelocity);
        set => _translationBehavior = value;
    }

    /// <summary>Gets whether a handler requested to cancel the manipulation.</summary>
    internal bool RequestedCancel { get; private set; }

    /// <summary>Cancels the manipulation, which is not possible when the event follows another inertia.</summary>
    /// <returns>Whether the manipulation was cancelled.</returns>
    public bool Cancel()
    {
        if (_isInInertia)
        {
            return false;
        }

        RequestedCancel = true;
        return true;
    }

    /// <summary>Adds parameters that tune the inertia engine.</summary>
    /// <param name="parameter">The inertia parameters.</param>
    public void SetInertiaParameter(InertiaParameters2D parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        (_inertiaParameters ??= []).Add(parameter);
    }

    /// <summary>Checks whether the handlers configured an inertia that can run.</summary>
    /// <returns>Whether inertia can begin.</returns>
    internal bool CanBeginInertia() =>
        (_inertiaParameters is { Count: > 0 })
        || (_translationBehavior?.CanUseForInertia() == true)
        || (_rotationBehavior?.CanUseForInertia() == true)
        || (_expansionBehavior?.CanUseForInertia() == true);

    /// <summary>Applies the configured behaviors and parameters to the inertia processor.</summary>
    /// <param name="processor">The inertia processor.</param>
    internal void ApplyParameters(InertiaProcessor2D processor)
    {
        processor.InitialOriginX = (float)ManipulationOrigin.X;
        processor.InitialOriginY = (float)ManipulationOrigin.Y;
        var velocities = InitialVelocities;
        InertiaTranslationBehavior.ApplyParameters(_translationBehavior, processor, velocities.LinearVelocity);
        InertiaRotationBehavior.ApplyParameters(_rotationBehavior, processor, velocities.AngularVelocity);
        InertiaExpansionBehavior.ApplyParameters(_expansionBehavior, processor, velocities.ExpansionVelocity);
        if (_inertiaParameters is null)
        {
            return;
        }

        for (var index = 0; index < _inertiaParameters.Count; index++)
        {
            processor.SetParameters(_inertiaParameters[index]);
        }
    }

    /// <summary>Invokes a handler of this event.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        ArgumentNullException.ThrowIfNull(genericHandler);
        ArgumentNullException.ThrowIfNull(genericTarget);
        if (RoutedEvent == UIElement.ManipulationInertiaStartingEvent)
        {
            ((EventHandler<ManipulationInertiaStartingEventArgs>)genericHandler)(genericTarget, this);
            return;
        }

        base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

#nullable restore annotations
