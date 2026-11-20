// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/ManipulationLogic.cs.
using System.Windows.Input.Manipulations;
using System.Windows.Threading;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Detects manipulations: runs the manipulation and inertia processors and turns their results into manipulation events.</summary>
internal sealed partial class ManipulationLogic
{
    /// <summary>The interval of the inertia timer in milliseconds.</summary>
    private const int InertiaIntervalMilliseconds = 15;

    /// <summary>The number of manipulators that multi-touch manipulation needs.</summary>
    private const int MinimumMultiTouchManipulators = 2;

    /// <summary>The smallest radius of a manipulation pivot.</summary>
    private const double MinimumPivotRadius = 1.0;

    /// <summary>The number of manipulators that are expected at the same time.</summary>
    private const int ExpectedManipulators = 2;

    /// <summary>The delta that changes nothing, which a total without earlier inertia adds.</summary>
    private static readonly ManipulationDelta NoChange = new(default, 0.0, new(1.0, 1.0), default);

    /// <summary>Stores the device that owns the logic.</summary>
    private readonly ManipulationDevice _manipulationDevice;

    /// <summary>Stores the manipulators that are active, by identifier.</summary>
    private Dictionary<int, Manipulator2D> _currentManipulators = [with(ExpectedManipulators)];

    /// <summary>Stores the manipulators that were removed since the previous frame, which avoids an allocation for each frame.</summary>
    private Dictionary<int, Manipulator2D> _removedManipulators = [with(ExpectedManipulators)];

    /// <summary>Stores the container that defines the coordinate space.</summary>
    private IInputElement _currentContainer;

    /// <summary>Stores the pivot of the manipulation.</summary>
    private ManipulationPivot _pivot;

    /// <summary>Stores the manipulation mode.</summary>
    private ManipulationModes _mode;

    /// <summary>Stores the manipulation processor.</summary>
    private ManipulationProcessor2D _manipulationProcessor;

    /// <summary>Stores the inertia processor.</summary>
    private InertiaProcessor2D _inertiaProcessor;

    /// <summary>Stores the total of the manipulation before inertia started; the values of inertia are relative to its end point.</summary>
    private ManipulationDelta _lastManipulationBeforeInertia;

    /// <summary>Stores the event that was generated and not yet pushed to the device.</summary>
    private InputEventArgs _generatedEvent;

    /// <summary>Stores the timer that advances the inertia.</summary>
    private DispatcherTimer _inertiaTimer;

    /// <summary>Stores whether the completion was requested by a handler or a call.</summary>
    private bool _manualComplete;

    /// <summary>Stores whether the requested completion continues with inertia.</summary>
    private bool _manualCompleteWithInertia;

    /// <summary>Stores whether boundary feedback is pending.</summary>
    private bool _hasPendingBoundaryFeedback;

    /// <summary>Stores whether the manipulation processor raised its started event.</summary>
    private bool _hasStarted;

    /// <summary>Stores the time of the latest frame in milliseconds.</summary>
    private int _lastTimestamp;

    /// <summary>Initializes a new instance of the <see cref="ManipulationLogic"/> class.</summary>
    /// <param name="manipulationDevice">The device that owns the logic.</param>
    internal ManipulationLogic(ManipulationDevice manipulationDevice) => _manipulationDevice = manipulationDevice;

    /// <summary>Gets whether a manipulation is active.</summary>
    internal bool IsManipulationActive => _manipulationProcessor is not null;

    /// <summary>Gets whether the manipulation started, which is when its processor raised the started event, and until it completed.</summary>
    internal bool HasStarted => _hasStarted;

    /// <summary>Gets or sets the container that defines the coordinate space.</summary>
    internal IInputElement ManipulationContainer
    {
        get => _currentContainer;
        set => SetContainer(value);
    }

    /// <summary>Gets or sets the manipulation mode, which applies to the running manipulation too.</summary>
    internal ManipulationModes ManipulationMode
    {
        get => _mode;
        set
        {
            _mode = value;
            _manipulationProcessor?.SupportedManipulations = ConvertMode(_mode);
        }
    }

    /// <summary>Gets or sets the pivot, which applies to the running manipulation too.</summary>
    internal ManipulationPivot ManipulationPivot
    {
        get => _pivot;
        set
        {
            _pivot = value;
            _manipulationProcessor?.Pivot = ConvertPivot(value);
        }
    }

    /// <summary>Gets whether inertia is running.</summary>
    private bool IsInertiaActive => _inertiaProcessor is not null;

    /// <summary>Called after a completed event was processed.</summary>
    internal void OnCompleted()
    {
        _lastManipulationBeforeInertia = null;
        _hasStarted = false;
        SetContainer(null);
    }

    /// <summary>Completes any pending manipulation or inertia processing.</summary>
    /// <param name="withInertia">Whether a running manipulation continues to an inertia phase instead of ending.</param>
    internal void Complete(bool withInertia)
    {
        try
        {
            _manualComplete = true;
            _manualCompleteWithInertia = withInertia;
            if (IsManipulationActive)
            {
                _manipulationProcessor.CompleteManipulation(ManipulationDevice.GetCurrentTimestamp());
            }
            else if (IsInertiaActive)
            {
                _inertiaProcessor.Complete(ManipulationDevice.GetCurrentTimestamp());
            }
        }
        finally
        {
            _manualComplete = false;
            _manualCompleteWithInertia = false;
        }
    }

    /// <summary>Starts the inertia phase based on the results of an inertia starting event.</summary>
    /// <param name="e">The event data.</param>
    internal void BeginInertia(ManipulationInertiaStartingEventArgs e)
    {
        if (!e.CanBeginInertia())
        {
            // This is the last event in the sequence.
            RaiseManipulationCompleted(GetManipulationCompletedArguments(e));
            PushEventsToDevice();
            return;
        }

        _inertiaProcessor = new();
        _inertiaProcessor.Delta += OnManipulationDelta;
        _inertiaProcessor.Completed += OnInertiaCompleted;
        e.ApplyParameters(_inertiaProcessor);

        // A timer ticks the inertia to completion.
        _inertiaTimer = new() { Interval = TimeSpan.FromMilliseconds(InertiaIntervalMilliseconds) };
        _inertiaTimer.Tick += OnInertiaTick;
        _inertiaTimer.Start();
    }

    /// <summary>Advances the inertia by one step, as its timer does.</summary>
    internal void TickInertia() => OnInertiaTick(this, EventArgs.Empty);

    /// <summary>Pushes the generated event to the device, which routes it.</summary>
    internal void PushEventsToDevice()
    {
        if (_generatedEvent is null)
        {
            return;
        }

        var generatedEvent = _generatedEvent;
        _generatedEvent = null;
        _manipulationDevice.ProcessManipulationInput(generatedEvent);
    }

    /// <summary>Raises the boundary feedback event so that handlers can show that the manipulation hit an edge.</summary>
    /// <param name="unusedManipulation">The total unused manipulation, or null.</param>
    /// <param name="requestedComplete">Whether the manipulation is about to complete.</param>
    internal void RaiseBoundaryFeedback(ManipulationDelta unusedManipulation, bool requestedComplete)
    {
        var hasUnusedManipulation = unusedManipulation is not null;
        if ((!hasUnusedManipulation || requestedComplete) && _hasPendingBoundaryFeedback)
        {
            // A zero message ends the feedback that is pending.
            unusedManipulation = new(default, 0.0, new(1.0, 1.0), default);
            _hasPendingBoundaryFeedback = false;
        }
        else if (hasUnusedManipulation)
        {
            _hasPendingBoundaryFeedback = true;
        }

        if (unusedManipulation is null)
        {
            return;
        }

        PushEvent(new ManipulationBoundaryFeedbackEventArgs(_manipulationDevice, _lastTimestamp, _currentContainer, unusedManipulation));
    }

    /// <summary>Processes the manipulators of one frame, which starts a manipulation when there are some and none is active.</summary>
    /// <param name="manipulators">The manipulators.</param>
    internal void ReportFrame(ICollection<IManipulator> manipulators)
    {
        var timestamp = ManipulationDevice.GetCurrentTimestamp();
        _lastTimestamp = Environment.TickCount;
        var count = manipulators.Count;
        if (IsInertiaActive && count > 0)
        {
            // Inertia is active but there are fingers again, so the inertia stops.
            _inertiaProcessor.Complete(timestamp);
            PushEventsToDevice();
        }

        if (!IsManipulationActive && count > 0)
        {
            TryStartManipulation(count);
        }

        if (!IsManipulationActive)
        {
            return;
        }

        UpdateManipulators(manipulators);
        _manipulationProcessor.ProcessManipulators(timestamp, _currentManipulators.Values);
        PushEventsToDevice();
    }

    /// <summary>Sets parameters on the running manipulation processor.</summary>
    /// <param name="parameter">The parameters.</param>
    internal void SetManipulationParameters(ManipulationParameters2D parameter) => _manipulationProcessor?.SetParameters(parameter);

    /// <summary>Converts the manipulation modes to the manipulations of the processor.</summary>
    /// <param name="mode">The modes.</param>
    /// <returns>The manipulations.</returns>
    private static Manipulations2D ConvertMode(ManipulationModes mode)
    {
        var manipulations = Manipulations2D.None;
        manipulations |= (mode & ManipulationModes.TranslateX) != 0 ? Manipulations2D.TranslateX : Manipulations2D.None;
        manipulations |= (mode & ManipulationModes.TranslateY) != 0 ? Manipulations2D.TranslateY : Manipulations2D.None;
        manipulations |= (mode & ManipulationModes.Scale) != 0 ? Manipulations2D.Scale : Manipulations2D.None;
        manipulations |= (mode & ManipulationModes.Rotate) != 0 ? Manipulations2D.Rotate : Manipulations2D.None;
        return manipulations;
    }

    /// <summary>Converts a pivot to the pivot of the processor.</summary>
    /// <param name="pivot">The pivot, or null.</param>
    /// <returns>The processor pivot, or null.</returns>
    private static ManipulationPivot2D ConvertPivot(ManipulationPivot pivot) =>
        pivot is null ? null : new() { X = (float)pivot.Center.X, Y = (float)pivot.Center.Y, Radius = (float)Math.Max(MinimumPivotRadius, pivot.Radius) };

    /// <summary>Converts a delta of the processor to the delta of the events, optionally adding an earlier total.</summary>
    /// <param name="delta">The delta of the processor, whose rotation is in radians.</param>
    /// <param name="add">The total to add, or null.</param>
    /// <returns>The delta of the events, whose rotation is in degrees.</returns>
    private static ManipulationDelta ConvertDelta(ManipulationDelta2D delta, ManipulationDelta add)
    {
        add ??= NoChange;
        return new(
            new(delta.TranslationX + add.Translation.X, delta.TranslationY + add.Translation.Y),
            AngleUtil.RadiansToDegrees(delta.Rotation) + add.Rotation,
            new(delta.ScaleX * add.Scale.X, delta.ScaleY * add.Scale.Y),
            new(delta.ExpansionX + add.Expansion.X, delta.ExpansionY + add.Expansion.Y));
    }

    /// <summary>Converts the velocities of the processor to the velocities of the events.</summary>
    /// <param name="velocities">The velocities of the processor, whose angular velocity is in radians per millisecond.</param>
    /// <returns>The velocities of the events, whose angular velocity is in degrees per millisecond.</returns>
    private static ManipulationVelocities ConvertVelocities(ManipulationVelocities2D velocities) =>
        new(
            new(velocities.LinearVelocityX, velocities.LinearVelocityY),
            AngleUtil.RadiansToDegrees(velocities.AngularVelocity),
            new(velocities.ExpansionVelocityX, velocities.ExpansionVelocityY));

    /// <summary>Stores the event that was generated; only one event is generated at a time.</summary>
    /// <param name="e">The event.</param>
    private void PushEvent(InputEventArgs e) => _generatedEvent = e;

    /// <summary>Raises the starting event and creates the manipulation processor unless the handlers refuse.</summary>
    /// <param name="manipulatorCount">The number of manipulators.</param>
    private void TryStartManipulation(int manipulatorCount)
    {
        var startingArgs = RaiseStarting();
        if (startingArgs.RequestedCancel || startingArgs.Mode == ManipulationModes.None)
        {
            return;
        }

        // Single-finger manipulation needs to be enabled, or else two or more fingers are required.
        if (!startingArgs.IsSingleTouchEnabled && manipulatorCount < MinimumMultiTouchManipulators)
        {
            return;
        }

        SetContainer(startingArgs.ManipulationContainer);
        _mode = startingArgs.Mode;
        _pivot = startingArgs.Pivot;
        _manipulationProcessor = new(ConvertMode(_mode), ConvertPivot(_pivot));
        var parameters = startingArgs.Parameters;
        if (parameters is not null)
        {
            for (var index = 0; index < parameters.Count; index++)
            {
                _manipulationProcessor.SetParameters(parameters[index]);
            }
        }

        _manipulationProcessor.Started += OnManipulationStarted;
        _manipulationProcessor.Delta += OnManipulationDelta;
        _manipulationProcessor.Completed += OnManipulationCompleted;
        _currentManipulators.Clear();
    }

    /// <summary>Raises the starting event.</summary>
    /// <returns>The event data after the handlers saw it.</returns>
    private ManipulationStartingEventArgs RaiseStarting()
    {
        var starting = new ManipulationStartingEventArgs(_manipulationDevice, Environment.TickCount)
        {
            ManipulationContainer = _manipulationDevice.Target,
        };
        _manipulationDevice.ProcessManipulationInput(starting);
        return starting;
    }

    /// <summary>Reads the positions of the manipulators for the processor.</summary>
    /// <param name="updatedManipulators">The manipulators.</param>
    private void UpdateManipulators(ICollection<IManipulator> updatedManipulators)
    {
        // The previous removed collection stores the new current collection, and the previous current collection finds the removed manipulators.
        _removedManipulators.Clear();
        (_removedManipulators, _currentManipulators) = (_currentManipulators, _removedManipulators);

        // End the manipulation when the container is not visible any more.
        if (_currentContainer is UIElement { IsVisible: false } or UIElement3D { IsVisible: false })
        {
            return;
        }

        foreach (var updatedManipulator in updatedManipulators)
        {
            var id = updatedManipulator.Id;
            _ = _removedManipulators.Remove(id);
            var position = _manipulationDevice.GetTransformedManipulatorPosition(updatedManipulator.GetPosition(_currentContainer));
            _currentManipulators[id] = new(id, (float)position.X, (float)position.Y);
        }
    }

    /// <summary>Raises the started event for the processor.</summary>
    /// <param name="sender">The processor.</param>
    /// <param name="e">The data of the processor event.</param>
    private void OnManipulationStarted(object sender, Manipulation2DStartedEventArgs e)
    {
        _hasStarted = true;
        PushEvent(new ManipulationStartedEventArgs(_manipulationDevice, _lastTimestamp, _currentContainer, new(e.OriginX, e.OriginY)));
    }

    /// <summary>Raises the delta event for the processor and the inertia processor.</summary>
    /// <param name="sender">The processor.</param>
    /// <param name="e">The data of the processor event.</param>
    private void OnManipulationDelta(object sender, Manipulation2DDeltaEventArgs e) =>
        PushEvent(new ManipulationDeltaEventArgs(
            _manipulationDevice,
            _lastTimestamp,
            _currentContainer,
            new(e.OriginX, e.OriginY),
            ConvertDelta(e.Delta, null),
            ConvertDelta(e.Cumulative, _lastManipulationBeforeInertia),
            ConvertVelocities(e.Velocities))
        {
            IsInertial = IsInertiaActive,
        });

    /// <summary>Handles the end of the manipulation portion, which configures the inertia that follows or completes the manipulation.</summary>
    /// <param name="sender">The processor.</param>
    /// <param name="e">The data of the processor event.</param>
    private void OnManipulationCompleted(object sender, Manipulation2DCompletedEventArgs e)
    {
        if (_manualComplete && !_manualCompleteWithInertia)
        {
            // This is the last event in the sequence.
            RaiseManipulationCompleted(ConvertCompletedArguments(e));
        }
        else
        {
            // This event configures the inertia, which starts after it.
            _lastManipulationBeforeInertia = ConvertDelta(e.Total, null);
            PushEvent(new ManipulationInertiaStartingEventArgs(
                _manipulationDevice,
                _lastTimestamp,
                _currentContainer,
                new(e.OriginX, e.OriginY),
                ConvertVelocities(e.Velocities),
                false));
        }

        _manipulationProcessor = null;
    }

    /// <summary>Handles the end of the inertia portion.</summary>
    /// <param name="sender">The inertia processor.</param>
    /// <param name="e">The data of the processor event.</param>
    private void OnInertiaCompleted(object sender, Manipulation2DCompletedEventArgs e)
    {
        ClearTimer();
        if (_manualComplete && _manualCompleteWithInertia)
        {
            // Another inertia portion was requested.
            _lastManipulationBeforeInertia = ConvertDelta(e.Total, _lastManipulationBeforeInertia);
            PushEvent(new ManipulationInertiaStartingEventArgs(
                _manipulationDevice,
                _lastTimestamp,
                _currentContainer,
                new(e.OriginX, e.OriginY),
                ConvertVelocities(e.Velocities),
                true));
        }
        else
        {
            // This is the last event in the sequence.
            RaiseManipulationCompleted(ConvertCompletedArguments(e));
        }

        _inertiaProcessor = null;
    }

    /// <summary>Stores the completed event.</summary>
    /// <param name="e">The event.</param>
    private void RaiseManipulationCompleted(ManipulationCompletedEventArgs e) => PushEvent(e);

    /// <summary>Converts the completion of a processor to the completed event.</summary>
    /// <param name="e">The data of the processor event.</param>
    /// <returns>The event.</returns>
    private ManipulationCompletedEventArgs ConvertCompletedArguments(Manipulation2DCompletedEventArgs e) =>
        new(
            _manipulationDevice,
            _lastTimestamp,
            _currentContainer,
            new(e.OriginX, e.OriginY),
            ConvertDelta(e.Total, _lastManipulationBeforeInertia),
            ConvertVelocities(e.Velocities),
            IsInertiaActive);

    /// <summary>Creates the completed event of an inertia that has nothing to do.</summary>
    /// <param name="e">The inertia starting event.</param>
    /// <returns>The event.</returns>
    private ManipulationCompletedEventArgs GetManipulationCompletedArguments(ManipulationInertiaStartingEventArgs e) =>
        new(
            _manipulationDevice,
            _lastTimestamp,
            _currentContainer,
            new(e.ManipulationOrigin.X, e.ManipulationOrigin.Y),
            _lastManipulationBeforeInertia,
            e.InitialVelocities,
            IsInertiaActive);

    /// <summary>Advances the inertia and routes the events it produced.</summary>
    /// <param name="sender">The timer.</param>
    /// <param name="e">The event data.</param>
    private void OnInertiaTick(object sender, EventArgs e)
    {
        if (!IsInertiaActive)
        {
            ClearTimer();
            return;
        }

        _lastTimestamp = Environment.TickCount;
        if (!_inertiaProcessor.Process(ManipulationDevice.GetCurrentTimestamp()))
        {
            ClearTimer();
        }

        PushEventsToDevice();
    }

    /// <summary>Stops the inertia timer.</summary>
    private void ClearTimer()
    {
        _inertiaTimer?.Stop();
        _inertiaTimer = null;
    }
}

#nullable restore annotations
