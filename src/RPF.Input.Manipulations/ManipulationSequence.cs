// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation; See DOTNET-WPF-LICENSE.txt.
#nullable disable

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input.Manipulations;

/// <summary>Represents all states associated with a single "manipulation sequence," defined as a sequence of events comprising a manipulation start, deltas, and completed.</summary>
/// <remarks>
/// The ManipulationProcessor2D creates a new instance of this
/// class each time a manipulation begins, and holds on to
/// a reference to it for the duration of the manipulation.
/// Event args emitted from the processor may also hold references
/// to it as needed.
/// </remarks>
internal sealed class ManipulationSequence
{
    /// <summary>A coefficient that defines the curve of the dampening factor.</summary>
    private const double SingleManipulatorTorqueFactor = 4.0;

    /// <summary>The initial capacity reserved for added manipulators.</summary>
    private const int InitialManipulatorCapacity = 20;

    /// <summary>The maximum smoothing radius multiplier.</summary>
    private const float MaximumSmoothingRadiusFactor = 10F;

    /// <summary>The number of half turns in a full turn.</summary>
    private const double FullTurnFactor = 2.0;

    /// <summary>The weighted-average normalization numerator.</summary>
    private const float AverageWeightNumerator = 2.0F;

    /// <summary>The number of half turns used when adjusting orientations.</summary>
    private const int OrientationTurnFactor = 2;

    /// <summary>A pre-defined zero vector.</summary>
    private static VectorF _zeroVector = new(0, 0);

    /// <summary>A brief history of manipulators.</summary>
    private readonly HistoryQueue _history = new();

    /// <summary>The smoothing.</summary>
    private readonly SmoothingQueue _smoothing = new();

    /// <summary>Dictionary to keep track of the manipulators by id.</summary>
    private Dictionary<int, ManipulatorState> _manipulatorStates;

    /// <summary>The current state of the processor.</summary>
    private ProcessorState _processorState;

    /// <summary>Current state as the composite of all manipulators.</summary>
    private ManipulationState _currentManipulationState;

    /// <summary>The total amount of translation since the manipulation began.</summary>
    private VectorF _cumulativeTranslation;

    /// <summary>The total scale factor since the manipulation began.</summary>
    private float _cumulativeScale;

    /// <summary>The total expansion since the manipulation began.</summary>
    private float _cumulativeExpansion;

    /// <summary>The total rotation since the manipulation began.</summary>
    private float _cumulativeRotation;

    /// <summary>Smoothed scale, rotation and expansion.</summary>
    private float _smoothedCumulativeScale;

    /// <summary>The smoothed cumulative rotation.</summary>
    private float _smoothedCumulativeRotation;

    /// <summary>The smoothed cumulative expansion.</summary>
    private float _smoothedCumulativeExpansion;

    /// <summary>Average radius for all manipulators excluding ones outside of minimumscalerotateradius.</summary>
    private float _averageRadius;

    /// <summary>Delegate with a ManipulationState parameter.</summary>
    /// <param name="item">The manipulation sample.</param>
    /// <returns>The calculated result.</returns>
    private delegate float PropertyAccessor(ManipulationState item);

    /// <summary>Occurs when a new manipulation starts.</summary>
    internal event EventHandler<Manipulation2DStartedEventArgs> Started;

    /// <summary>Occurs when the manipulation origin changes or when translation, scaling, or rotation occur.</summary>
    internal event EventHandler<Manipulation2DDeltaEventArgs> Delta;

    /// <summary>Occurs when a manipulation completes.</summary>
    internal event EventHandler<Manipulation2DCompletedEventArgs> Completed;

    /// <summary>State of the processor.</summary>
    private enum ProcessorState
    {
        /// <summary>Waiting for an input.</summary>
        Waiting,

        /// <summary>Manipulation is in progress.</summary>
        Manipulating,
    }

    /// <summary>Represents a read-only collection of settings that controls how manipulations behave.</summary>
    internal interface ISettings
    {
        /// <summary>Gets the supported manipulations.</summary>
        Manipulations2D SupportedManipulations { get; }

        /// <summary>Gets the pivot (may be null).</summary>
        ManipulationPivot2D Pivot { get; }

        /// <summary>Gets the minimum scale/rotate radius.</summary>
        float MinimumScaleRotateRadius { get; }
    }

    /// <summary>Processes the specified manipulators as a single batch action.</summary>
    /// <param name="timestamp">The timestamp for the batch, in 100-nanosecond ticks.</param>
    /// <param name="manipulators">The set of manipulators that are currently in scope.</param>
    /// <param name="settings">manipulation settings.</param>
    internal void ProcessManipulators(
        long timestamp,
        IEnumerable<Manipulator2D> manipulators,
        ISettings settings)
    {
        if (_processorState != ProcessorState.Waiting && unchecked(timestamp - _currentManipulationState.Timestamp) < 0)
        {
            throw ManipulationProcessorValidation.InvalidTimestamp(nameof(timestamp), timestamp);
        }

        // NOTE: null and empty are both valid for manipulators.
        OnProcessManipulators(timestamp, manipulators, settings);
    }

    /// <summary>Forces the current manipulation to complete and raises the Completed event.</summary>
    /// <param name="timestamp">The timestamp to complete the manipulation, in 100-nanosecond ticks.</param>
    /// <exception cref="ArgumentOutOfRangeException">The timestamp is less than the
    /// previous timestamp for the current manipulation.</exception>
    internal void CompleteManipulation(long timestamp)
    {
        if (_processorState != ProcessorState.Waiting && unchecked(timestamp - _currentManipulationState.Timestamp) < 0)
        {
            throw ManipulationProcessorValidation.InvalidTimestamp(nameof(timestamp), timestamp);
        }

        OnCompleteManipulation();
        _manipulatorStates?.Clear();
    }

    /// <summary>Checks for a pivot while preserving the separate position getter access.</summary>
    /// <param name="settings">The manipulation settings.</param>
    /// <returns>Whether a pivot is available.</returns>
    private static bool HasPivot(ISettings settings)
    {
        return settings.Pivot is not null;
    }

    /// <summary>Indicates whether there is pinned behavior or not, meaning that no translation is allowed and there is a valid settings.Pivot point.</summary>
    /// <param name="settings">The manipulation settings.</param>
    /// <returns>The calculated result.</returns>
    private static bool IsPinned(ISettings settings)
    {
        return !settings.SupportedManipulations.SupportsAny(Manipulations2D.Translate)
            && HasPivot(settings)
            && settings.Pivot.HasPosition;
    }

    /// <summary>Force finite.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The calculated result.</returns>
    private static float ForceFinite(float value)
    {
        if (float.IsInfinity(value))
        {
            return float.IsNegativeInfinity(value) ? float.MinValue : float.MaxValue;
        }

        return value;
    }

    /// <summary>Force positive.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The calculated result.</returns>
    private static float ForcePositive(float value)
    {
        // Const value comes from sdk\inc\crt\float.h
        const float FloatEpsilon = 1.192092896e-07F;

        return value < FloatEpsilon ? FloatEpsilon : value;
    }

    /// <summary>Calculates the rotation of an implied object by the movement of the manipulation around a settings.Pivot point.</summary>
    /// <param name="currentPosition">the new manipulation position.</param>
    /// <param name="previousPosition">the old manipulation position.</param>
    /// <param name="settings">manipulation settings.</param>
    /// <returns>the rotation, in radians.</returns>
    private static float CalculateSingleManipulatorRotation(
        PointF currentPosition,
        PointF previousPosition,
        ISettings settings)
    {
        bool dampen = !IsPinned(settings);
        PointF pivotPoint = new(settings.Pivot.X, settings.Pivot.Y);
        VectorF oldVector = previousPosition - pivotPoint;
        VectorF newVector = currentPosition - pivotPoint;

        float torqueFactor = 1.0F;
        if (dampen && !float.IsNaN(settings.Pivot.Radius))
        {
            torqueFactor = (float)Math.Min(1.0, Math.Pow(oldVector.Length / settings.Pivot.Radius, SingleManipulatorTorqueFactor));
        }

        float angle = VectorF.AngleBetween(oldVector, newVector);
        return float.IsNaN(angle) ? 0.0F : angle * torqueFactor;
    }

    /// <summary>Calculates the velocity for the specified manipulation. The result is in coordinate units per millisecond.</summary>
    /// <param name="queue">collection of samples.</param>
    /// <param name="accessor">delegate to access property value to calculate.</param>
    /// <returns>The calculated result.</returns>
    private static float GetVelocity(Queue<ManipulationState> queue, PropertyAccessor accessor)
    {
        float result = CalculateWeightedMovingAverage(queue, accessor);

        // convert to milliseconds
        result *= ManipulationProcessor2D.TimestampTicksPerMillisecond;
        return result;
    }

    /// <summary>Calculates the weighted moving average for the specified manipulation.</summary>
    /// <param name="queue">collection of samples.</param>
    /// <param name="accessor">delegate to access property value to calculate.</param>
    /// <returns>the weighted moving average, could be 0 if the average cannot be determined.</returns>
    private static float CalculateWeightedMovingAverage(Queue<ManipulationState> queue, PropertyAccessor accessor)
    {
        // calculate velocity vector through weighted moving average based on translation history
        // WMA = Sum(i * P(i)) / (N * (N+1) / 2), where i=1..N
        //   or the same:
        // WMA = (N * Pn + (N-1) * Pn-1 + ... + 2 * P2 + 1 * P1) / (N * (N+1) / 2)
        int count = queue.Count;
        if (count <= 1)
        {
            // not enough samples
            return 0;
        }

        int i = 0; // ignore the very first sample, we need it only to get delta for the next one
        float wma = 0;
        float tmp;
        long previousTimestamp = 0;
        foreach (ManipulationState item in queue)
        {
            float value = accessor(item);

            if (i > 0)
            {
                long timeDelta = item.Timestamp - previousTimestamp;

                // normal velocity vector
                tmp = (float)i / (float)(timeDelta);
                wma += tmp * value;
            }

            previousTimestamp = item.Timestamp;
            i++;
        }

        tmp = AverageWeightNumerator / (i * (i - 1));
        wma *= tmp;

        return wma;
    }

    /// <summary>Calculates average.</summary>
    /// <param name="queue">The sample queue.</param>
    /// <param name="accessor">The sample property accessor.</param>
    /// <returns>The calculated result.</returns>
    private static float CalculateMovingAverage(Queue<ManipulationState> queue, PropertyAccessor accessor)
    {
        // calculate average
        int count = queue.Count;
        float sum = 0;
        foreach (ManipulationState item in queue)
        {
            sum += accessor(item);
        }

        return sum / count;
    }

    /// <summary>Adjusts orientation value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="baseValue">The base value.</param>
    /// <returns>The calculated result.</returns>
    private static float AdjustOrientation(float value, float baseValue)
    {
        // adjust value by +-360 to the closest to the given baseValue
        float value2 = value + (float)(OrientationTurnFactor * Math.PI);
        float value3 = value - (float)(OrientationTurnFactor * Math.PI);
        double delta = Math.Abs(baseValue - value);
        if (Math.Abs(baseValue - value2) < delta)
        {
            return value2; // use the adjusted value (=value+360)
        }

        return Math.Abs(baseValue - value3) < delta ? value3 : value;
    }

    /// <summary>Static helper method to create a ManipulatorState object from a Manipulator2D.</summary>
    /// <param name="manipulator">the Manipulator2D from which to create the state.</param>
    /// <returns>the new ManipulatorState object.</returns>
    private static ManipulatorState CreateManipulatorState(Manipulator2D manipulator)
    {
        ManipulatorState state = new(manipulator.Id)
        {
            InitialManipulatorSnapshot = manipulator
        };
        state.CurrentManipulatorSnapshot = state.InitialManipulatorSnapshot;
        return state;
    }

    /// <summary>Compares coordinates with the canonical IEEE equality semantics.</summary>
    /// <param name="left">The previous coordinate.</param>
    /// <param name="right">The current coordinate.</param>
    /// <returns>Whether the coordinates differ, including unordered NaN coordinates.</returns>
    [SuppressMessage("Compatibility", "SST1473", Justification =
        "Canonical WPF movement detection requires exact IEEE float inequality, including unordered NaNs and equal signed zeros; tolerance would change compatibility.")]
    private static bool HasDifferentCoordinate(float left, float right)
    {
        return left != right;
    }

    /// <summary>Checks both coordinates in their original evaluation order.</summary>
    /// <param name="previous">The previous snapshot.</param>
    /// <param name="current">The current snapshot.</param>
    /// <returns>Whether either coordinate changed.</returns>
    private static bool HasDifferentPosition(Manipulator2D previous, Manipulator2D current)
    {
        return HasDifferentCoordinate(previous.X, current.X) || HasDifferentCoordinate(previous.Y, current.Y);
    }

    /// <summary>Checks whether a manipulator can contribute to rotation.</summary>
    /// <param name="settings">The manipulation settings.</param>
    /// <param name="isPinned">Whether translation is pinned.</param>
    /// <param name="oldPivotVector">The previous vector from the pivot.</param>
    /// <param name="newPivotVector">The current vector from the pivot.</param>
    /// <param name="minimumRadius">The minimum rotation radius.</param>
    /// <returns>Whether rotation is supported at the current radius.</returns>
    private static bool CanRotate(ISettings settings, bool isPinned, VectorF oldPivotVector, VectorF newPivotVector, float minimumRadius)
    {
        return settings.SupportedManipulations.SupportsAny(Manipulations2D.Rotate) &&
            (!isPinned || (oldPivotVector.Length >= minimumRadius && newPivotVector.Length >= minimumRadius));
    }

    /// <summary>Calculates the normalized angular difference for one manipulator.</summary>
    /// <param name="oldOriginVector">The previous vector from the origin.</param>
    /// <param name="newOriginVector">The current vector from the origin.</param>
    /// <param name="oldPivotVector">The previous vector from the pivot.</param>
    /// <param name="newPivotVector">The current vector from the pivot.</param>
    /// <param name="isPinned">Whether the pivot defines the rotation origin.</param>
    /// <returns>The signed angular difference.</returns>
    private static double CalculateAngleDelta(VectorF oldOriginVector, VectorF newOriginVector, VectorF oldPivotVector, VectorF newPivotVector, bool isPinned)
    {
        VectorF oldVector = isPinned ? oldPivotVector : oldOriginVector;
        VectorF newVector = isPinned ? newPivotVector : newOriginVector;
        double oldAngle = Math.Atan2(oldVector.Y, oldVector.X);
        double newAngle = Math.Atan2(newVector.Y, newVector.X);
        double delta = newAngle - oldAngle;
        if (delta > Math.PI)
        {
            delta -= Math.PI * FullTurnFactor;
        }

        if (delta < -Math.PI)
        {
            delta += Math.PI * FullTurnFactor;
        }

        return delta;
    }

    /// <summary>Reports whether a batch contains no coordinate or collection changes.</summary>
    /// <param name="updatedManipulatorCount">The number of changed coordinates.</param>
    /// <param name="addedManipulatorList">The added manipulators.</param>
    /// <param name="removedManipulatorIds">The removed identifiers.</param>
    /// <returns>Whether processing can use the unchanged-input path.</returns>
    private static bool HaveNoManipulatorChanges(int updatedManipulatorCount, List<ManipulatorState> addedManipulatorList, HashSet<int> removedManipulatorIds)
    {
        return updatedManipulatorCount == 0 &&
            (addedManipulatorList?.Count is null or 0) &&
            (removedManipulatorIds?.Count is null or 0);
    }

    /// <summary>Gets the current rate of translational change along the x coordinate axis per timeslice.</summary>
    /// <returns>the rate of translational change along the x coordinate axis per timeslice.</returns>
    private float GetVelocityX()
    {
        return GetVelocity(_history, static item => item.Position.X);
    }

    /// <summary>Gets the current rate of translational change along the y coordinate axis per timeslice.</summary>
    /// <returns>the rate of translational change along the y coordinate axis per timeslice.</returns>
    private float GetVelocityY()
    {
        return GetVelocity(_history, static item => item.Position.Y);
    }

    /// <summary>Gets the current rate of scale change in coordinate values per timeslice.</summary>
    /// <returns>the rate of scale change in coordinate values per timeslice.</returns>
    private float GetExpansionVelocity()
    {
        return GetVelocity(_history, static item => item.Expansion);
    }

    /// <summary>Gets the current rate of rotational change in radians clockwise per timeslice.</summary>
    /// <returns>the rate of rotational change in radians clockwise per timeslice.</returns>
    private float GetAngularVelocity()
    {
        ManipulationState firstSample = _history.Count > 0 ? _history.Peek() : default(ManipulationState);
        return GetVelocity(_history, (item) => AdjustOrientation(item.Orientation, firstSample.Orientation));
    }

    /// <summary>Get velocities for the processor.</summary>
    /// <returns>The calculated result.</returns>
    private ManipulationVelocities2D GetVelocities()
    {
        return new(
            GetVelocityX,
            GetVelocityY,
            GetAngularVelocity,
            GetExpansionVelocity);
    }

    /// <summary>Gets the smoothed orientation.</summary>
    /// <returns>The calculated result.</returns>
    private float GetSmoothOrientation()
    {
        return _smoothing.Count > 1
            ? CalculateMovingAverage(_smoothing, static item => item.Orientation)
            : _cumulativeRotation;
    }

    /// <summary>Gets the smoothed orientation.</summary>
    /// <returns>The calculated result.</returns>
    private float GetSmoothExpansion()
    {
        return _smoothing.Count > 1
            ? CalculateMovingAverage(_smoothing, static item => item.Expansion)
            : _cumulativeExpansion;
    }

    /// <summary>Calculate smoothed scale.</summary>
    /// <returns>The calculated result.</returns>
    private float GetSmoothScale()
    {
        float result;
        if (_smoothing.Count > 1)
        {
            // CalculateMovingAverage can generate float.Infinity if we're near the
            // limits, since it adds multiple items together
            result = CalculateMovingAverage(_smoothing, static item => item.Scale);
            if (float.IsInfinity(result))
            {
                result = _cumulativeScale;
            }
        }
        else
        {
            // not enough samples to smooth, return cumulativeScale
            result = _cumulativeScale;
        }

        return result;
    }

    /// <summary>Creates validated lists of added and removed manipulators and updates exiting manipulators with changes, as appropriate.</summary>
    /// <param name="manipulators">the set of manipulators currently in scope (may be empty or null).</param>
    /// <param name="addedManipulatorList">the resulting list of added manipulators.</param>
    /// <param name="removedManipulatorIds">the resulting set of removed manipulator IDs.</param>
    /// <param name="currentManipulatorCount">the number of current manipulators.</param>
    /// <param name="updatedManipulatorCount">the number of updated manipulators.</param>
    private void ExtractAndUpdateManipulators(
        IEnumerable<Manipulator2D> manipulators,
        out List<ManipulatorState> addedManipulatorList,
        out HashSet<int> removedManipulatorIds,
        out int currentManipulatorCount,
        out int updatedManipulatorCount)
    {
        updatedManipulatorCount = 0;
        currentManipulatorCount = 0;
        addedManipulatorList = null;
        removedManipulatorIds = _manipulatorStates?.Count > 0
            ? new HashSet<int>(_manipulatorStates.Keys)
            : null;

        if (manipulators is null)
        {
            return;
        }

        foreach (Manipulator2D manipulator in manipulators)
        {
            _ = removedManipulatorIds?.Remove(manipulator.Id);
            currentManipulatorCount++;
            if (_manipulatorStates is null || !_manipulatorStates.TryGetValue(manipulator.Id, out ManipulatorState state))
            {
                state = CreateManipulatorState(manipulator);
                addedManipulatorList ??= [with(capacity: InitialManipulatorCapacity)];
                addedManipulatorList.Add(state);
                continue;
            }

            if (HasDifferentPosition(state.CurrentManipulatorSnapshot, manipulator))
            {
                state.CurrentManipulatorSnapshot = manipulator;
                updatedManipulatorCount++;
            }
        }
    }

    /// <summary>Handles processing of manipulators.</summary>
    /// <param name="timestamp">the timestamp for the calculations.</param>
    /// <param name="manipulators">the set of manipulators currently in scope.</param>
    /// <param name="settings">manipulation settings.</param>
    private void OnProcessManipulators(
        long timestamp,
        IEnumerable<Manipulator2D> manipulators,
        ISettings settings)
    {
        // Within a given batch, there are adds, removes, and updates.
        // All updates are relative to the previous composite position,
        // and therefore must be processed *before* any adds or removes.
        // Approach:
        //     1) Parse out adds, removes, and updates, updating states.
        //     2) Initialize the manipulation if necessary.
        //     3) If there are updated manipulators, process the
        //        composite change.
        //     4) If there are adds or removes, modify the collection
        //        and update the composite position.
        //     5) Raise the appropriate event.
        // Cache the totals for comparison after the work is done.
        VectorF previousTranslation = _cumulativeTranslation;
        float previousSmoothedScale = _smoothedCumulativeScale;
        float previousSmoothedExpansion = _smoothedCumulativeExpansion;
        float previousSmoothedRotation = _smoothedCumulativeRotation;

        // Step 1: Parse out adds, removes, and updates.
        ExtractAndUpdateManipulators(
            manipulators,
            out List<ManipulatorState> addedManipulatorList,
            out HashSet<int> removedManipulatorIds,
            out int currentManipulatorCount,
            out int updatedManipulatorCount);

        if (HaveNoManipulatorChanges(updatedManipulatorCount, addedManipulatorList, removedManipulatorIds))
        {
            ProcessUnchangedManipulators(timestamp, settings, currentManipulatorCount, previousSmoothedScale, previousSmoothedExpansion, previousSmoothedRotation);

            // There are no changes to process.
            return;
        }

        // Step 2: Initialize the manipulation if necessary.
        if (addedManipulatorList?.Count > 0)
        {
            EnsureReadyToProcessManipulators(timestamp);
        }

        // Step 3: If there are updated manipulators, process the composite change.
        if (updatedManipulatorCount > 0)
        {
            CalculateTransforms(timestamp, settings);
        }

        // Step 4a: If there are adds or removes, modify the collection.
        ProcessAddsAndRemoves(addedManipulatorList, removedManipulatorIds);

        if (!UpdateCompositePosition(timestamp, settings, addedManipulatorList, removedManipulatorIds))
        {
            return;
        }

        // Step 5: Raise the appropriate event.
        RaiseEvents(previousTranslation, previousSmoothedScale, previousSmoothedExpansion, previousSmoothedRotation);
    }

    /// <summary>Updates the composite origin after collection changes.</summary>
    /// <param name="timestamp">The sample timestamp.</param>
    /// <param name="settings">The manipulation settings.</param>
    /// <param name="addedManipulatorList">The added manipulators.</param>
    /// <param name="removedManipulatorIds">The removed identifiers.</param>
    /// <returns>Whether event processing can continue.</returns>
    private bool UpdateCompositePosition(long timestamp, ISettings settings, List<ManipulatorState> addedManipulatorList, HashSet<int> removedManipulatorIds)
    {
        if (!(addedManipulatorList?.Count > 0) && !(removedManipulatorIds?.Count > 0))
        {
            return true;
        }

        if (!(_manipulatorStates?.Count > 0))
        {
            // If all manipulators are now gone, leave the final composite position alone.
            OnCompleteManipulation();
            return false;
        }

        // As long as we haven't removed the last manipulator, just update the position.
        OverwriteManipulationState(
            GetAveragePoint(),
            _currentManipulationState.Scale,
            _currentManipulationState.Expansion,
            _currentManipulationState.Orientation,
            timestamp);
        SetVectorsFromPoint(_currentManipulationState.Position, settings);

        return true;
    }

    /// <summary>Updates smoothing and velocity when input coordinates have not changed.</summary>
    /// <param name="timestamp">The input timestamp.</param>
    /// <param name="settings">The manipulation settings.</param>
    /// <param name="currentManipulatorCount">The number of current manipulators.</param>
    /// <param name="previousScale">The previous smoothed scale.</param>
    /// <param name="previousExpansion">The previous smoothed expansion.</param>
    /// <param name="previousRotation">The previous smoothed rotation.</param>
    private void ProcessUnchangedManipulators(long timestamp, ISettings settings, int currentManipulatorCount, float previousScale, float previousExpansion, float previousRotation)
    {
        if (_processorState == ProcessorState.Waiting || currentManipulatorCount <= 0 || _history.Count == 0)
        {
            return;
        }

        GetSmoothedDeltas(timestamp, settings, out _, out _, out _);
        _history.Enqueue(new(timestamp), true);
        RaiseEvents(_cumulativeTranslation, previousScale, previousExpansion, previousRotation);
    }

    /// <summary>Modifies the manipulator collection and updates the composite position.</summary>
    /// <param name="addedManipulatorList">the list of added manipulators.</param>
    /// <param name="removedManipulatorIds">the list of removed manipulators.</param>
    private void ProcessAddsAndRemoves(List<ManipulatorState> addedManipulatorList, HashSet<int> removedManipulatorIds)
    {
        if (addedManipulatorList?.Count > 0)
        {
            foreach (ManipulatorState state in addedManipulatorList)
            {
                AddManipulator(state);
            }
        }

        if (removedManipulatorIds?.Count is null or 0)
        {
            return;
        }

        foreach (int removedId in removedManipulatorIds)
        {
            RemoveManipulator(removedId);
        }
    }

    /// <summary>Raises the appropriate event based on the current state.</summary>
    /// <param name="previousTranslation">cumulativeTranslation from the previous frame.</param>
    /// <param name="previousSmoothedScale">cumulativeScale from the previous frame.</param>
    /// <param name="previousSmoothedExpansion">cumulativeExpansion from the previous frame.</param>
    /// <param name="previousSmoothedRotation">cumulativeRotation from the previous frame.</param>
    private void RaiseEvents(VectorF previousTranslation, float previousSmoothedScale, float previousSmoothedExpansion, float previousSmoothedRotation)
    {
        if (_processorState == ProcessorState.Waiting)
        {
            // now starting a manipulation
            _processorState = ProcessorState.Manipulating;
            Started(this, new(
                _currentManipulationState.Position.X,
                _currentManipulationState.Position.Y));
        }
        else
        {
             // raise delta event with smoothed values
            float scaleDelta = _smoothedCumulativeScale / previousSmoothedScale;
            float expansionDelta = _smoothedCumulativeExpansion - previousSmoothedExpansion;

            ManipulationDelta2D delta = new(
                _cumulativeTranslation.X - previousTranslation.X,
                _cumulativeTranslation.Y - previousTranslation.Y,
                _smoothedCumulativeRotation - previousSmoothedRotation,
                scaleDelta,
                scaleDelta,
                expansionDelta,
                expansionDelta);

            ManipulationDelta2D cumulative = new(
                _cumulativeTranslation.X,
                _cumulativeTranslation.Y,
                _smoothedCumulativeRotation,
                _smoothedCumulativeScale,
                _smoothedCumulativeScale,
                _smoothedCumulativeExpansion,
                _smoothedCumulativeExpansion);

            Manipulation2DDeltaEventArgs args = new(
                _currentManipulationState.Position.X,
                _currentManipulationState.Position.Y,
                GetVelocities(),
                delta,
                cumulative);

            Delta(this, args);
        }
    }

    /// <summary>Handles completion of manipulations.</summary>
    private void OnCompleteManipulation()
    {
        if (_processorState == ProcessorState.Waiting)
        {
            // nothing to complete, manipulation is not started yet
            return;
        }

        // Get the final values.
        PointF lastKnownOrigin = _currentManipulationState.Position;
        VectorF translate = _cumulativeTranslation;
        float smoothedScale = _smoothedCumulativeScale;
        float smoothedExpansion = _smoothedCumulativeExpansion;
        float smoothedRotate = _smoothedCumulativeRotation;

        // go to the Waiting state
        _processorState = ProcessorState.Waiting;

        // raise the event
        ManipulationDelta2D total = new(
            translate.X,
            translate.Y,
            smoothedRotate,
            smoothedScale,
            smoothedScale,
            smoothedExpansion,
            smoothedExpansion);

        Manipulation2DCompletedEventArgs args = new(
            lastKnownOrigin.X,
            lastKnownOrigin.Y,
            GetVelocities(),
            total);

        Completed(this, args);
    }

    /// <summary>Adds a manipulator to the dictionary if it doesn't exist yet.</summary>
    /// <param name="initialState">the initial state of the manipulator to add.</param>
    private void AddManipulator(ManipulatorState initialState)
    {
        _manipulatorStates ??= new();
        _ = _manipulatorStates.TryAdd(initialState.Id, initialState);
    }

    /// <summary>Removes a manipulator from the dictionary.</summary>
    /// <param name="manipulatorId">the key of the manipulator to remove.</param>
    private void RemoveManipulator(int manipulatorId)
    {
        _ = _manipulatorStates.Remove(manipulatorId);
    }

    /// <summary>Calls InitializeManipulationState if the processor is currently idle.</summary>
    /// <param name="timestamp">the time of the initialization.</param>
    private void EnsureReadyToProcessManipulators(long timestamp)
    {
        // If we were waiting idle, then initialize the state.
        if (_processorState != ProcessorState.Waiting)
        {
            return;
        }

        // clear the history
        _history.Clear();
        _smoothing.Clear();

        // zero-out the tracked states
        InitializeManipulationState(timestamp);
    }

    /// <summary>Calculates transformations and updates manipulation history, cumulative transformations, and current manipulation state.</summary>
    /// <param name="timestamp">the time of the calculation.</param>
    /// <param name="settings">manipulation settings.</param>
    private void CalculateTransforms(
        long timestamp,
        ISettings settings)
    {
        // get the average point, it will include all current manipulators
        PointF averagePoint = GetAveragePoint();

        // don't update the vectors from the new average yet, as we need
        // to get deltas from old values
        // calculate translation
        VectorF translation = new(averagePoint.X - _currentManipulationState.Position.X, averagePoint.Y - _currentManipulationState.Position.Y);

        // calculate scale and rotation if necessary
        float rotation = 0;
        float expansion = 0;
        float scaleFactor = 1;

        // clear average radius, if Rotation and/or Scale is enabled and there are manipulators far enough from the manipulation origin
        // then the average radius will be re-calculated
        _averageRadius = 0;

        if (_manipulatorStates is not null)
        {
            if (_manipulatorStates.Count > 1 && // rotate and scale require more than one manipulator
                settings.SupportedManipulations.SupportsAny(Manipulations2D.Rotate | Manipulations2D.Scale))
            {
                // Rotate and/or scale using more than one manipulator.
                CalculateMultiManipulatorRotationAndScale(averagePoint, ref rotation, ref scaleFactor, ref expansion, settings);
            }
            else if (CanRotateSingleManipulator(settings))
            {
                // Rotate around the settings.Pivot point, only dampening if the manipulation is not pinned.
                rotation = CalculateSingleManipulatorRotation(
                    averagePoint,
                    _currentManipulationState.Position,
                    settings);
            }
        }

        // remove the translation if not currently supported
        if (!settings.SupportedManipulations.SupportsAny(Manipulations2D.TranslateX))
        {
            translation.X = 0;
        }

        if (!settings.SupportedManipulations.SupportsAny(Manipulations2D.TranslateY))
        {
            translation.Y = 0;
        }

        // update the totals
        _cumulativeTranslation += translation;
        _cumulativeScale *= scaleFactor;
        _cumulativeRotation += rotation;
        _cumulativeExpansion += expansion;

        // Multiple successive scaling can cause exponential runaway
        _cumulativeTranslation.X = ForceFinite(_cumulativeTranslation.X);
        _cumulativeTranslation.Y = ForceFinite(_cumulativeTranslation.Y);
        _cumulativeRotation = ForceFinite(_cumulativeRotation);
        _cumulativeScale = ForceFinite(_cumulativeScale);
        _cumulativeScale = ForcePositive(_cumulativeScale);
        _cumulativeExpansion = ForceFinite(_cumulativeExpansion);

        // update the smoothed totals and get smooth deltas
        GetSmoothedDeltas(timestamp, settings, out float smoothedScale, out float smoothedExpansion, out float smoothedRotation);

        // update the history
        if (_history.Count == 0)
        {
            _history.Enqueue(new(_currentManipulationState.Timestamp));
        }

        // enqueue smoothed values
        _history.Enqueue(new((PointF)translation, smoothedScale, smoothedExpansion, smoothedRotation, timestamp));

        // update the current manipulation state
        OverwriteManipulationState(
            averagePoint,
            _cumulativeScale,
            _cumulativeExpansion,
            _cumulativeRotation,
            timestamp);
    }

    /// <summary>Checks single-manipulator rotation eligibility.</summary>
    /// <param name="settings">The manipulation settings.</param>
    /// <returns>Whether the single manipulator can rotate around a pivot.</returns>
    private bool CanRotateSingleManipulator(ISettings settings)
    {
        return _manipulatorStates.Count == 1
            && settings.SupportedManipulations.SupportsAny(Manipulations2D.Rotate)
            && HasPivot(settings)
            && settings.Pivot.HasPosition;
    }

    /// <summary>Updates the smoothed totals and get smooth deltas.</summary>
    /// <param name="timestamp">The sample timestamp.</param>
    /// <param name="settings">The manipulation settings.</param>
    /// <param name="smoothedScale">The smoothed scale.</param>
    /// <param name="smoothedExpansion">The smoothed expansion.</param>
    /// <param name="smoothedRotation">The smoothed rotation.</param>
    private void GetSmoothedDeltas(
        long timestamp,
        ISettings settings,
        out float smoothedScale,
        out float smoothedExpansion,
        out float smoothedRotation)
    {
        // calculate smoothing level, the smaller manipulation radius the more smoothing
        // MaxSmoothingRadius ->        smoothingLevel = 0 (no smoothing)
        // MinimumScaleRotateRadius ->  smoothingLevel = 1 (max smoothing)
        float minimumScaleRotateRadius = settings.MinimumScaleRotateRadius;
        float maximumSmoothingRadius = MaximumSmoothingRadiusFactor * settings.MinimumScaleRotateRadius;

        float smoothingLevel = (_manipulatorStates.Count < 2)
            || (_averageRadius < minimumScaleRotateRadius)
            || (_averageRadius >= maximumSmoothingRadius)
            ? 0
            : 1 - ((_averageRadius - minimumScaleRotateRadius) / (maximumSmoothingRadius - minimumScaleRotateRadius));

        // set smoothing level
        _smoothing.SetSmoothingLevel(smoothingLevel);

        // put the calculated expansion and rotation into smoothing queue
        _smoothing.Enqueue(new(
            (PointF)_cumulativeTranslation,
            _cumulativeScale,
            _cumulativeExpansion,
            _cumulativeRotation,
            timestamp));

        // get smoothed rotation and calculate delta
        float previousSmoothedCumulativeRotation = _smoothedCumulativeRotation;
        _smoothedCumulativeRotation = GetSmoothOrientation();
        smoothedRotation = _smoothedCumulativeRotation - previousSmoothedCumulativeRotation;

        // get smoothed expansion and calculate delta
        float previousSmoothedCumulativeExpansion = _smoothedCumulativeExpansion;
        _smoothedCumulativeExpansion = GetSmoothExpansion();
        smoothedExpansion = _smoothedCumulativeExpansion - previousSmoothedCumulativeExpansion;

        // get smoothed expansion and calculate delta
        float previousSmoothedCumulativeScale = _smoothedCumulativeScale;
        _smoothedCumulativeScale = GetSmoothScale();
        smoothedScale = _smoothedCumulativeScale / previousSmoothedCumulativeScale;
    }

    /// <summary>Calculate multi manipulator rotation and scale.</summary>
    /// <param name="averagePoint">The average point.</param>
    /// <param name="rotation">The rotation.</param>
    /// <param name="scaleFactor">The scale factor.</param>
    /// <param name="expansion">The cumulative expansion.</param>
    /// <param name="settings">The manipulation settings.</param>
    private void CalculateMultiManipulatorRotationAndScale(
        PointF averagePoint,
        ref float rotation,
        ref float scaleFactor,
        ref float expansion,
        ISettings settings)
    {
        double cumulativeAngleDelta = 0;
        int angleDeltaCount = 0;
        double cumulativeOldVectorLength = 0;
        double cumulativeNewVectorLength = 0;
        int expansionCount = 0;
        bool isPinned = IsPinned(settings);
        float minimumScaleRotateRadius = settings.MinimumScaleRotateRadius;
        foreach (KeyValuePair<int, ManipulatorState> pair in _manipulatorStates)
        {
            VectorF oldVectorFromOrigin = pair.Value.VectorFromManipulationOrigin;
            VectorF newVectorFromOrigin = new PointF(pair.Value.CurrentManipulatorSnapshot.X, pair.Value.CurrentManipulatorSnapshot.Y) - averagePoint;
            VectorF oldVectorFromPivot = pair.Value.VectorFromPivotPoint;
            VectorF newVectorFromPivot = isPinned
                ? new VectorF(pair.Value.CurrentManipulatorSnapshot.X - settings.Pivot.X, pair.Value.CurrentManipulatorSnapshot.Y - settings.Pivot.Y)
                : _zeroVector;

            // Don't compute with vectors that are too close to the center,
            // as they subject the calculation to wild fluctuations.
            double oldVectorLength = oldVectorFromOrigin.Length;
            double newVectorLength = newVectorFromOrigin.Length;
            if (oldVectorLength >= minimumScaleRotateRadius &&
                newVectorLength >= minimumScaleRotateRadius)
            {
                // always calculate old and new vector length, we need it to update averageRadius
                cumulativeOldVectorLength += oldVectorLength;
                cumulativeNewVectorLength += newVectorLength;

                // Rotation.
                if (CanRotate(settings, isPinned, oldVectorFromPivot, newVectorFromPivot, minimumScaleRotateRadius))
                {
                    cumulativeAngleDelta += CalculateAngleDelta(oldVectorFromOrigin, newVectorFromOrigin, oldVectorFromPivot, newVectorFromPivot, isPinned);
                    angleDeltaCount++;
                }

                // Scale
                if (settings.SupportedManipulations.SupportsAny(Manipulations2D.Scale))
                {
                    expansionCount++;
                }
            }

            // Save the new vectors into the state for this manipulator.
            pair.Value.VectorFromManipulationOrigin = newVectorFromOrigin;
            pair.Value.VectorFromPivotPoint = newVectorFromPivot;
        }

        // Get average deltas.
        if (angleDeltaCount > 0)
        {
            rotation = (float)(cumulativeAngleDelta / angleDeltaCount);
            _averageRadius = (float)(cumulativeNewVectorLength / angleDeltaCount);
        }

        if (!(expansionCount > 0 && cumulativeOldVectorLength > 0))
        {
            return;
        }

        scaleFactor = (float)(cumulativeNewVectorLength / cumulativeOldVectorLength);
        expansion = (float)(cumulativeNewVectorLength - cumulativeOldVectorLength) / expansionCount;
        _averageRadius = (float)(cumulativeNewVectorLength / expansionCount);
    }

    /// <summary>Initializes the manipulation state and cumulative values.</summary>
    /// <param name="timestamp">the time of the initialization.</param>
    private void InitializeManipulationState(long timestamp)
    {
        _currentManipulationState = new(timestamp);
        _cumulativeTranslation = new(0.0F, 0.0F);
        _cumulativeScale = 1.0F;
        _cumulativeRotation = 0.0F;
        _cumulativeExpansion = 0.0F;
        _smoothedCumulativeRotation = 0.0F;
        _smoothedCumulativeExpansion = 0.0F;
        _smoothedCumulativeScale = 1.0F;
        _averageRadius = 0;
    }

    /// <summary>Overwrites the currentManipulationState.</summary>
    /// <param name="position">the new position.</param>
    /// <param name="scale">the new scale.</param>
    /// <param name="expansion">the new expansion.</param>
    /// <param name="orientation">the new orientation.</param>
    /// <param name="timestamp">the time of the new values.</param>
    private void OverwriteManipulationState(in PointF position, float scale, float expansion, float orientation, long timestamp)
    {
        _currentManipulationState = new(position, scale, expansion, orientation, timestamp);
    }

    /// <summary>Calculates the average point from all current manipulators.</summary>
    /// <returns>the average point.</returns>
    private PointF GetAveragePoint()
    {
        float x = 0;
        float y = 0;
        foreach (KeyValuePair<int, ManipulatorState> pair in _manipulatorStates)
        {
            x += pair.Value.CurrentManipulatorSnapshot.X;
            y += pair.Value.CurrentManipulatorSnapshot.Y;
        }

        return new(x / _manipulatorStates.Count, y / _manipulatorStates.Count);
    }

    /// <summary>Sets a vector within the state for each manipulator's location from a common origin.</summary>
    /// <param name="referenceOrigin">the common point of reference.</param>
    /// <param name="settings">manipulation settings.</param>
    private void SetVectorsFromPoint(in PointF referenceOrigin, ISettings settings)
    {
        foreach (KeyValuePair<int, ManipulatorState> pair in _manipulatorStates)
        {
            pair.Value.VectorFromManipulationOrigin = new PointF(
                pair.Value.CurrentManipulatorSnapshot.X,
                pair.Value.CurrentManipulatorSnapshot.Y) - referenceOrigin;
            pair.Value.VectorFromPivotPoint = IsPinned(settings)
                ? new VectorF(pair.Value.CurrentManipulatorSnapshot.X - settings.Pivot.X, pair.Value.CurrentManipulatorSnapshot.Y - settings.Pivot.Y)
                : _zeroVector;
        }
    }

    /// <summary>Internal struct used to track the state of the composite manipulation.</summary>
    private struct ManipulationState
    {
        /// <summary>The initial composite position.</summary>
        private static readonly PointF ZeroPoint = new(0, 0);

        /// <summary>Initializes a new instance of the <see cref="ManipulationState"/> struct.</summary>
        /// <param name="position">The composite position.</param>
        /// <param name="scale">The cumulative scale.</param>
        /// <param name="expansion">The cumulative expansion.</param>
        /// <param name="orientation">The cumulative orientation.</param>
        /// <param name="timestamp">The sample timestamp.</param>
        public ManipulationState(in PointF position, float scale, float expansion, float orientation, long timestamp)
        {
            Position = position;
            Scale = scale;
            Expansion = expansion;
            Orientation = orientation;
            Timestamp = timestamp;
        }

        /// <summary>Initializes a new instance of the <see cref="ManipulationState"/> struct.</summary>
        /// <param name="timestamp">The sample timestamp.</param>
        public ManipulationState(long timestamp)
            : this(ZeroPoint, 1.0F, 0.0F, 0.0F, timestamp)
        {
        }

        /// <summary>Gets the composite Position.</summary>
        public readonly PointF Position { get; }

        /// <summary>Gets the composite Scale.</summary>
        public readonly float Scale { get; }

        /// <summary>Gets the composite Expansion.</summary>
        public readonly float Expansion { get; }

        /// <summary>Gets the composite Orientation.</summary>
        public readonly float Orientation { get; }

        /// <summary>Gets or sets the sample timestamp.</summary>
        public long Timestamp { get; set; }
    }

    /// <summary>
    /// Internal queue to keep history of transformations to predict the next position. This is used to calculate velocities.
    /// Note: In comparison with the original Queue, this class pushes out the last item when the queue reaches the Capacity limit.
    /// </summary>
    private sealed class HistoryQueue : Queue<ManipulationState>
    {
        /// <summary>Length of the history queue.</summary>
        private const int MaxHistoryLength = 5;

        /// <summary>The max history duration.</summary>
        private const int MaxHistoryDuration = 200;

        /// <summary>The max timestamp delta.</summary>
        private const long MaxTimestampDelta = MaxHistoryDuration * ManipulationProcessor2D.TimestampTicksPerMillisecond;

        /// <summary>The previous timestamp.</summary>
        private long? _previousTimestamp;

        // stop mark counter.
        // when this counter reaches MaxHistoryLength, the queue stops accepting records and clears itself.
        // this is used when all manipulators stays in the same place. In that case, the processor still sends Delta events with all deltas set to 0
        /// <summary>But non-0 velocity which gets "animated" to 0.</summary>
        private int _stopMarkCount;

        /// <summary>Initializes a new instance of the <see cref="HistoryQueue"/> class.</summary>
        public HistoryQueue()
            : base(MaxHistoryLength)
        {
        }

        /// <summary>Enqueues a record.</summary>
        /// <param name="item">The manipulation sample.</param>
        public new void Enqueue(ManipulationState item)
        {
            Enqueue(item, false);
        }

        /// <summary>Enqueues a record.</summary>
        /// <param name="item">The manipulation sample.</param>
        /// <param name="stopMark">The stop mark.</param>
        public void Enqueue(ManipulationState item, bool stopMark)
        {
            if (_previousTimestamp is not null && item.Timestamp - _previousTimestamp.Value < ManipulationProcessor2D.TimestampTicksPerMillisecond)
            {
                // do nothing, the new sample is too close to the previous one
                return;
            }

            if (stopMark)
            {
                // increase the stopMarkCounter
                _stopMarkCount++;
                if (_stopMarkCount > MaxHistoryLength)
                {
                    // the counter reached the limit,
                    // stop enqueueing records and clear the history
                    Clear();
                    return;
                }
            }
            else
            {
                // clear stop mark counter
                _stopMarkCount = 0;
            }

            if (Count >= MaxHistoryLength)
            {
                _ = Dequeue();
            }

            // dequeue very old items
            while (Count > 0)
            {
                ManipulationState oldItem = Peek();
                long timestampDelta = item.Timestamp - oldItem.Timestamp;
                if (timestampDelta <= MaxTimestampDelta)
                {
                    break;
                }

                _ = Dequeue();
            }

            base.Enqueue(item);
            _previousTimestamp = item.Timestamp;
        }

        /// <summary>Clears the queue.</summary>
        public new void Clear()
        {
            base.Clear();
            _previousTimestamp = null;
        }
    }

    /// <summary>Queue to smooth transformations.</summary>
    private sealed class SmoothingQueue : Queue<ManipulationState>
    {
        /// <summary>Length of the  queue.</summary>
        private const int MaxHistoryLength = 9;

        /// <summary>The max history duration.</summary>
        private const int MaxHistoryDuration = 200;

        /// <summary>The history length.</summary>
        private int _historyLength;

        /// <summary>The max timestamp delta.</summary>
        private long _maxTimestampDelta;

        /// <summary>The last item.</summary>
        private ManipulationState _lastItem;

        /// <summary>Smoothing level between 0 and 1. 0 - no smoothing, 1 - max smoothing.</summary>
        /// <param name="smoothingLevel">The smoothing level.</param>
        public void SetSmoothingLevel(double smoothingLevel)
        {
            // adjust level to 0..1 interval
            smoothingLevel = Math.Max(0, Math.Min(1, smoothingLevel));

            // calculate history length and duration
            int newHistoryLength = (int)Math.Round(smoothingLevel * MaxHistoryLength);
            if (newHistoryLength == _historyLength)
            {
                return;
            }

            _historyLength = newHistoryLength;
            _maxTimestampDelta = (long)(smoothingLevel * MaxHistoryDuration * ManipulationProcessor2D.TimestampTicksPerMillisecond);

            if (_historyLength <= 1)
            {
                // if requested history is too short, do not do any smoothing and clear the queue
                Clear();
            }
            else
            {
                // trim the queue
                while (Count > _historyLength)
                {
                    _ = Dequeue();
                }
            }
        }

        /// <summary>Enqueues an item and prepend extra samples to make value approximation smoother.</summary>
        /// <param name="item">The manipulation sample.</param>
        public new void Enqueue(ManipulationState item)
        {
            // check history length, do nothing if history length is too short
            if (_historyLength > 1)
            {
                long timestamp = item.Timestamp;

                if (Count == 0)
                {
                    // queue is empty,
                    // fill the queue with zeros, it will make value approximation smoother
                    Fill(_lastItem, timestamp);
                }
                else if (timestamp - _lastItem.Timestamp > _maxTimestampDelta)
                {
                    // the last value is very old,
                    // clear the whole queue and fill it with the last value
                    base.Clear();
                    Fill(_lastItem, timestamp);
                }
                else
                {
                    // make sure that there is a place in the queue
                    if (Count >= _historyLength)
                    {
                        // dequeue the last item
                        _ = Dequeue();
                    }

                    // dequeue very old items
                    while (Count > 0)
                    {
                        ManipulationState old = Peek();
                        long timestampDelta = timestamp - old.Timestamp;
                        if (timestampDelta <= _maxTimestampDelta)
                        {
                            break;
                        }

                        _ = Dequeue();
                    }
                }

                // add a new item
                base.Enqueue(item);
            }

            // remember the new last item
            _lastItem = item;
        }

        /// <summary>Clears the smoothing queue.</summary>
        public new void Clear()
        {
            base.Clear();
            _lastItem = new(0L);
        }

        /// <summary>Fills the whole queue with the given record.</summary>
        /// <param name="item">The manipulation sample.</param>
        /// <param name="timestamp">The sample timestamp.</param>
        private void Fill(ManipulationState item, long timestamp)
        {
            // rough frame duration 15 msecs, convert it to timestamp units,
            // use it to create artifical samples in the past
            const int FrameDurationMilliseconds = 15;
            const long FrameTimestampDelta = FrameDurationMilliseconds * ManipulationProcessor2D.TimestampTicksPerMillisecond;

            for (int i = -_historyLength + 1; i < 0; i++)
            {
                // add items with some timestamp
                item.Timestamp = (timestamp + (FrameTimestampDelta * i));
                base.Enqueue(item);
            }
        }
    }

    /// <summary>State of a manipulator.</summary>
    /// <param name="manipulatorId">The manipulator identifier.</param>
    private sealed class ManipulatorState(int manipulatorId)
    {
        /// <summary>Gets Id.</summary>
        public int Id { get; } = manipulatorId;

        /// <summary>Gets or sets initial Manipulator2D.</summary>
        public Manipulator2D InitialManipulatorSnapshot { get; set; }

        /// <summary>Gets or sets the current manipulator.</summary>
        public Manipulator2D CurrentManipulatorSnapshot { get; set; }

        /// <summary>Gets or sets a vector from the manipulation origin.</summary>
        public VectorF VectorFromManipulationOrigin { get; set; }

        /// <summary>Gets or sets a vector from the settings.Pivot point.</summary>
        public VectorF VectorFromPivotPoint { get; set; }
    }
}
