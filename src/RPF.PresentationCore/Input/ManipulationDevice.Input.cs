// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/ManipulationDevice.cs.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Reacts to the results of the manipulation events once handlers have seen them.</summary>
internal sealed partial class ManipulationDevice
{
    /// <summary>Reacts to a manipulation event after it was routed.</summary>
    /// <param name="sender">The input manager.</param>
    /// <param name="e">The processed input.</param>
    private void PostProcessInput(object sender, ProcessInputEventArgs e)
    {
        var inputEventArgs = e.StagingItem.Input;
        if (!ReferenceEquals(inputEventArgs.Device, this))
        {
            return;
        }

        var routedEvent = inputEventArgs.RoutedEvent;
        if (routedEvent == UIElement.ManipulationDeltaEvent)
        {
            OnDeltaProcessed(inputEventArgs as ManipulationDeltaEventArgs);
        }
        else if (routedEvent == UIElement.ManipulationStartingEvent)
        {
            if (inputEventArgs is ManipulationStartingEventArgs { RequestedCancel: true })
            {
                OnManipulationCancel();
            }
        }
        else if (routedEvent == UIElement.ManipulationStartedEvent)
        {
            OnStartedProcessed(inputEventArgs as ManipulationStartedEventArgs);
        }
        else if (routedEvent == UIElement.ManipulationInertiaStartingEvent)
        {
            OnInertiaStartingProcessed(inputEventArgs as ManipulationInertiaStartingEventArgs);
        }
        else if (routedEvent == UIElement.ManipulationCompletedEvent)
        {
            OnCompletedProcessed(inputEventArgs as ManipulationCompletedEventArgs);
        }
        else if (routedEvent == UIElement.ManipulationBoundaryFeedbackEvent && inputEventArgs is ManipulationBoundaryFeedbackEventArgs boundary)
        {
            _compensateForBoundaryFeedback = boundary.CompensateForBoundaryFeedback;
        }
    }

    /// <summary>Handles the result of a delta event: boundary feedback, and a request to complete or cancel.</summary>
    /// <param name="args">The delta event data.</param>
    private void OnDeltaProcessed(ManipulationDeltaEventArgs args)
    {
        if (args is null)
        {
            return;
        }

        // During deltas, see if panning feedback is needed.
        _manipulationLogic.RaiseBoundaryFeedback(args.UnusedManipulation, args.RequestedComplete);
        _manipulationLogic.PushEventsToDevice();
        if (args.RequestedComplete)
        {
            _manipulationLogic.Complete(args.RequestedInertia);
            _manipulationLogic.PushEventsToDevice();
        }
        else if (args.RequestedCancel)
        {
            OnManipulationCancel();
        }
    }

    /// <summary>Handles the result of a started event: a request to complete or cancel, or else the start of the frame ticking.</summary>
    /// <param name="args">The started event data.</param>
    private void OnStartedProcessed(ManipulationStartedEventArgs args)
    {
        if (args is null)
        {
            return;
        }

        if (args.RequestedComplete)
        {
            _manipulationLogic.Complete(false);
            _manipulationLogic.PushEventsToDevice();
        }
        else if (args.RequestedCancel)
        {
            OnManipulationCancel();
        }
        else
        {
            // Start ticking to produce delta events.
            ResumeAllTicking();
            StartTicking();
        }
    }

    /// <summary>Handles the result of an inertia starting event: the frame ticking ends and the inertia is set up or cancelled.</summary>
    /// <param name="args">The inertia starting event data.</param>
    private void OnInertiaStartingProcessed(ManipulationInertiaStartingEventArgs args)
    {
        // The inertia is driven by its own timer instead of the rendering.
        StopTicking();

        // Remove all the manipulators so that no manipulation starts again by accident.
        RemoveAllManipulators();
        if (args is null)
        {
            return;
        }

        if (args.RequestedCancel)
        {
            OnManipulationCancel();
            return;
        }

        _manipulationLogic.BeginInertia(args);
    }

    /// <summary>Handles the result of a completed event: the manipulation ends, or is cancelled when a handler asked for it.</summary>
    /// <param name="args">The completed event data.</param>
    private void OnCompletedProcessed(ManipulationCompletedEventArgs args)
    {
        _manipulationLogic.OnCompleted();
        if (args is null)
        {
            return;
        }

        if (args.RequestedCancel)
        {
            OnManipulationCancel();
        }
        else if (!(args.IsInertial && _ticking))
        {
            // Remove the device only when no other manipulation started in the meantime.
            OnManipulationComplete();
        }
    }

    /// <summary>Ends the manipulation as cancelled and tells the manipulators.</summary>
    private void OnManipulationCancel()
    {
        _manipulationEnded = true;
        if (_manipulators is not null)
        {
            if (_removedManipulator is not null)
            {
                // Report the cancel to the manipulator that was removed last.
                _removedManipulator.ManipulationEnded(true);
            }
            else
            {
                // Report the cancel to all the remaining manipulators.
                foreach (var manipulator in new List<IManipulator>(_manipulators))
                {
                    manipulator.ManipulationEnded(true);
                }
            }
        }

        RemoveManipulationDevice();
    }

    /// <summary>Ends the manipulation as completed and tells the manipulators.</summary>
    private void OnManipulationComplete()
    {
        _manipulationEnded = true;
        if (_manipulators is not null)
        {
            foreach (var manipulator in new List<IManipulator>(_manipulators))
            {
                manipulator.ManipulationEnded(false);
            }
        }

        RemoveManipulationDevice();
    }
}

#nullable restore annotations
