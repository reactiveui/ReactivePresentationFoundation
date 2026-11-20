// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

/// <summary>The manipulation of one element: its touch contacts, the processor that turns them into translation, rotation and scale, and the routed events.</summary>
internal sealed class ManipulationSession
{
    /// <summary>Stores the device that starts the events, which is the first contact.</summary>
    private readonly HostTouchDevice _first;

    /// <summary>Stores the processor that computes the manipulation.</summary>
    private ManipulationProcessor2D? _processor;

    /// <summary>Stores the element the coordinates of the events are relative to.</summary>
    private IInputElement _container;

    /// <summary>Stores whether the manipulation needs two contacts to start.</summary>
    private bool _needsTwoContacts;

    /// <summary>Stores whether the processor started the manipulation.</summary>
    private bool _started;

    /// <summary>Initializes a new instance of the <see cref="ManipulationSession"/> class.</summary>
    /// <param name="element">The element that is manipulated.</param>
    /// <param name="first">The first contact.</param>
    internal ManipulationSession(UIElement element, HostTouchDevice first)
    {
        Element = element;
        _first = first;
        _container = element;
        Touches = [first];
    }

    /// <summary>Gets the element that is manipulated.</summary>
    internal UIElement Element { get; }

    /// <summary>Gets the contacts of the manipulation.</summary>
    internal List<HostTouchDevice> Touches { get; }

    /// <summary>Gets the contacts of the manipulation as the manipulators that the events report.</summary>
    internal IEnumerable<IManipulator> Manipulators => Touches;

    /// <summary>Gets whether the manipulation completed or was cancelled.</summary>
    internal bool IsFinished { get; private set; }

    /// <summary>Starts the processor with the choices the handlers of the starting event made.</summary>
    /// <param name="args">The data of the starting event.</param>
    internal void Begin(ManipulationStartingEventArgs args)
    {
        _container = args.ManipulationContainer ?? Element;
        _needsTwoContacts = !args.IsSingleTouchEnabled;
        var modes = args.Mode;
        var supported = Manipulations2D.None;
        supported |= (modes & ManipulationModes.TranslateX) != 0 ? Manipulations2D.TranslateX : Manipulations2D.None;
        supported |= (modes & ManipulationModes.TranslateY) != 0 ? Manipulations2D.TranslateY : Manipulations2D.None;
        supported |= (modes & ManipulationModes.Rotate) != 0 ? Manipulations2D.Rotate : Manipulations2D.None;
        supported |= (modes & ManipulationModes.Scale) != 0 ? Manipulations2D.Scale : Manipulations2D.None;
        var pivot = args.Pivot is null ? null : new ManipulationPivot2D { X = (float)args.Pivot.Center.X, Y = (float)args.Pivot.Center.Y, Radius = (float)args.Pivot.Radius };
        _processor = new(supported, pivot);
        _processor.Started += OnStarted;
        _processor.Delta += OnDelta;
        _processor.Completed += OnCompleted;
    }

    /// <summary>Feeds the current positions of the contacts to the processor.</summary>
    /// <param name="timestamp">The time of the positions.</param>
    internal void Process(int timestamp)
    {
        if (_processor is null || IsFinished || (_needsTwoContacts && Touches.Count < 2 && !_started))
        {
            return;
        }

        var manipulators = new List<Manipulator2D>(Touches.Count);
        foreach (var touch in Touches)
        {
            var position = touch.GetTouchPoint(_container).Position;
            manipulators.Add(new(touch.Id, (float)position.X, (float)position.Y));
        }

        _processor.ProcessManipulators(timestamp, manipulators);
    }

    /// <summary>Completes a manipulation that is still going on.</summary>
    /// <param name="timestamp">The time of the completion.</param>
    internal void Finish(int timestamp)
    {
        if (!IsFinished)
        {
            _processor?.CompleteManipulation(timestamp);
        }

        IsFinished = true;
    }

    /// <summary>Converts a delta of the processor to the delta of the events.</summary>
    /// <param name="delta">The delta of the processor, whose rotation is in radians.</param>
    /// <returns>The delta of the events, whose rotation is in degrees.</returns>
    private static ManipulationDelta Convert(ManipulationDelta2D delta) =>
        new(new(delta.TranslationX, delta.TranslationY), AngleUtil.RadiansToDegrees(delta.Rotation), new(delta.ScaleX, delta.ScaleY), new(delta.ExpansionX, delta.ExpansionY));

    /// <summary>Converts the velocities of the processor to the velocities of the events.</summary>
    /// <param name="velocities">The velocities of the processor, whose angular velocity is in radians per millisecond.</param>
    /// <returns>The velocities of the events, whose angular velocity is in degrees per millisecond.</returns>
    private static ManipulationVelocities Convert(ManipulationVelocities2D velocities) =>
        new(new(velocities.LinearVelocityX, velocities.LinearVelocityY), AngleUtil.RadiansToDegrees(velocities.AngularVelocity), new(velocities.ExpansionVelocityX, velocities.ExpansionVelocityY));

    /// <summary>Raises a routed manipulation event on the manipulated element.</summary>
    /// <param name="args">The event data.</param>
    /// <param name="routedEvent">The event.</param>
    private void Raise(InputEventArgs args, RoutedEvent routedEvent)
    {
        args.RoutedEvent = routedEvent;
        args.Source = Element;
        _ = InputManager.Current.ProcessInput(args);
    }

    /// <summary>Raises the started event.</summary>
    /// <param name="sender">The processor.</param>
    /// <param name="e">The data of the processor event.</param>
    private void OnStarted(object? sender, Manipulation2DStartedEventArgs e)
    {
        _started = true;
        var args = new ManipulationStartedEventArgs(_first, _container, new(e.OriginX, e.OriginY), Manipulators);
        Raise(args, UIElement.ManipulationStartedEvent);
        Apply(args.IsCancelled, args.IsCompleted);
    }

    /// <summary>Raises the delta event.</summary>
    /// <param name="sender">The processor.</param>
    /// <param name="e">The data of the processor event.</param>
    private void OnDelta(object? sender, Manipulation2DDeltaEventArgs e)
    {
        var args = new ManipulationDeltaEventArgs(_first, _container, new(e.OriginX, e.OriginY), Manipulators, Convert(e.Delta), Convert(e.Cumulative), Convert(e.Velocities));
        Raise(args, UIElement.ManipulationDeltaEvent);
        Apply(args.IsCancelled, args.IsCompleted);
    }

    /// <summary>Raises the completed event.</summary>
    /// <param name="sender">The processor.</param>
    /// <param name="e">The data of the processor event.</param>
    private void OnCompleted(object? sender, Manipulation2DCompletedEventArgs e)
    {
        if (IsFinished)
        {
            return;
        }

        IsFinished = true;
        Raise(new ManipulationCompletedEventArgs(_first, _container, new(e.OriginX, e.OriginY), Manipulators, Convert(e.Total), Convert(e.Velocities), false), UIElement.ManipulationCompletedEvent);
    }

    /// <summary>Ends the manipulation when a handler cancelled or completed it.</summary>
    /// <param name="cancelled">Whether a handler cancelled the manipulation.</param>
    /// <param name="completed">Whether a handler completed the manipulation.</param>
    private void Apply(bool cancelled, bool completed)
    {
        if (cancelled)
        {
            IsFinished = true;
        }
        else if (completed)
        {
            _processor?.CompleteManipulation(Environment.TickCount);
        }
    }
}
