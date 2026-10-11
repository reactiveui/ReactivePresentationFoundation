// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace System.Windows.Input.Manipulations;

/// <summary>
/// Implements a multiple-input, single-output compositor
/// for two-dimensional (2-D) transformations in a shared coordinate space.
/// </summary>
/// <remarks>
/// <para>
/// A <strong>ManipulationProcessor2D</strong> object treats a collection of
/// manipulators as a composite object. Your application is then freed from
/// the necessity of tracking and managing individual manipulators.
/// </para>
/// <para>
/// A manipulation processor by itself does not cause an element to move. Your
/// application begins a manipulation as necessary, and then receives information from
/// a manipulation processor by listening to the
/// <strong><see cref="Started"/></strong>,
/// <strong><see cref="Delta"/></strong>
/// and
/// <strong><see cref="Completed"/></strong>
/// events. The values received via these events enable you to change the location, size or
/// orientation of an element as needed.
/// </para>
/// <para>
/// You inform a manipulation processor which types of manipulations are allowed
/// (translate, scale, rotate) by setting the
/// <strong><see cref="SupportedManipulations"/></strong> property. You can then
/// provide non-conditional logic to the transformation of the element
/// that is being manipulated. For instance, instead of checking if rotation is enabled before
/// changing the orientation of an element, you can unconditionally apply the rotation factor
/// received from the manipulation processor; if rotation is not enabled, the manipulation
/// processor will report that no rotational change has occurred.
/// </para>
/// <para>
/// When an element that is being manipulated is released (all manipulators are removed), you
/// can use inertia processing to simulate friction and cause the element to gradually slow
/// its movements before coming to a stop. For more information see the
/// <strong><see cref="InertiaProcessor2D"/></strong>
/// class.
/// </para>
/// </remarks>
public class ManipulationProcessor2D
{
    /// <summary>The number of timestamp ticks in one millisecond.</summary>
    /// <remarks>
    /// Timestamp ticks for the manipulation and inertia processors
    /// are defined as 100 nanoseconds.
    /// </remarks>
    internal const long TimestampTicksPerMillisecond = 10_000;

    /// <summary>The subscribed Started callbacks.</summary>
    private EventHandler<Manipulation2DStartedEventArgs> _startedHandlers;

    /// <summary>The subscribed Delta callbacks.</summary>
    private EventHandler<Manipulation2DDeltaEventArgs> _deltaHandlers;

    /// <summary>The subscribed Completed callbacks.</summary>
    private EventHandler<Manipulation2DCompletedEventArgs> _completedHandlers;

    /// <summary>The manipulations that are supported.</summary>
    private Manipulations2D _supportedManipulations;

    /// <summary>Pivot information for single-manipulator rotation.</summary>
    private ManipulationPivot2D _pivot;

    /// <summary>The active manipulation sequence.</summary>
    private ManipulationSequence _currentManipulation;

    /// <summary>The live sequence settings adapter.</summary>
    private SettingsAdapter _settings;

    /// <summary>Initializes a new instance of the <see cref="ManipulationProcessor2D"/> class.</summary>
    /// <param name="supportedManipulations">The initial set of supported manipulations.</param>
    /// <exception cref="ArgumentOutOfRangeException">The <em>supportedManipulations</em> parameter is
    /// not a valid combination of the
    /// <strong><see cref="Manipulations2D"></see></strong>
    /// enumeration values.</exception>
    public ManipulationProcessor2D(Manipulations2D supportedManipulations)
        : this(supportedManipulations, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ManipulationProcessor2D"/> class.</summary>
    /// <param name="supportedManipulations">The initial set of supported manipulations.</param>
    /// <param name="pivot">Pivot information for single-manipulator rotations.</param>
    /// <exception cref="ArgumentOutOfRangeException">The <em>supportedManipulations</em> parameter is
    /// not a valid combination of the
    /// <strong><see cref="Manipulations2D"></see></strong>
    /// enumeration values.</exception>
    public ManipulationProcessor2D(
        Manipulations2D supportedManipulations,
        ManipulationPivot2D pivot)
    {
        supportedManipulations.CheckValue(nameof(supportedManipulations), nameof(supportedManipulations));
        _supportedManipulations = supportedManipulations;
        _pivot = pivot;
    }

    /// <summary>Occurs when a new manipulation has started.</summary>
    /// <example>
    /// <para>
    /// In the following example, an event handler for the <strong>Started</strong>
    /// event checks to see if inertia processing is running and if so, stops it.
    /// </para>
    /// <code lang="cs">
    ///  <code source="MPIP\ManipulationAPI\ManipulationItem.xaml.cs" region="OnManipulationStarted"/>
    ///  <code source="MPIP\ManipulationAPI\ManipulationItem.xaml.cs" region="Timestamp"/>
    /// </code>
    /// </example>
    public event EventHandler<Manipulation2DStartedEventArgs> Started
    {
        add
        {
            EventHandler<Manipulation2DStartedEventArgs> previous;
            EventHandler<Manipulation2DStartedEventArgs> current = _startedHandlers;
            do
            {
                previous = current;
                var updated = (EventHandler<Manipulation2DStartedEventArgs>)Delegate.Combine(previous, value);
                current = System.Threading.Interlocked.CompareExchange(ref _startedHandlers, updated, previous);
            }
            while (!ReferenceEquals(current, previous));
        }
        remove
        {
            EventHandler<Manipulation2DStartedEventArgs> previous;
            EventHandler<Manipulation2DStartedEventArgs> current = _startedHandlers;
            do
            {
                previous = current;
                var updated = (EventHandler<Manipulation2DStartedEventArgs>)Delegate.Remove(previous, value);
                current = System.Threading.Interlocked.CompareExchange(ref _startedHandlers, updated, previous);
            }
            while (!ReferenceEquals(current, previous));
        }
    }

    /// <summary>Occurs when the manipulation origin has changed or when translation, scaling, or rotation have occurred.</summary>
    /// <remarks>
    /// The <strong>ManipulationProcessor2D.Delta</strong> event and the
    /// <strong><see cref="InertiaProcessor2D.Delta">InertiaProcessor2D.Delta</see></strong>
    /// event are the same type. Typically, you can use the same event handler
    /// for both events.
    /// </remarks>
    /// <example>
    /// <code source="MPIP\ManipulationAPI\ManipulationItem.xaml.cs" region="OnManipulationOrInertiaDelta" lang="cs"/>
    /// </example>
    public event EventHandler<Manipulation2DDeltaEventArgs> Delta
    {
        add
        {
            EventHandler<Manipulation2DDeltaEventArgs> previous;
            EventHandler<Manipulation2DDeltaEventArgs> current = _deltaHandlers;
            do
            {
                previous = current;
                var updated = (EventHandler<Manipulation2DDeltaEventArgs>)Delegate.Combine(previous, value);
                current = System.Threading.Interlocked.CompareExchange(ref _deltaHandlers, updated, previous);
            }
            while (!ReferenceEquals(current, previous));
        }
        remove
        {
            EventHandler<Manipulation2DDeltaEventArgs> previous;
            EventHandler<Manipulation2DDeltaEventArgs> current = _deltaHandlers;
            do
            {
                previous = current;
                var updated = (EventHandler<Manipulation2DDeltaEventArgs>)Delegate.Remove(previous, value);
                current = System.Threading.Interlocked.CompareExchange(ref _deltaHandlers, updated, previous);
            }
            while (!ReferenceEquals(current, previous));
        }
    }

    /// <summary>Occurs when a manipulation has competed.</summary>
    public event EventHandler<Manipulation2DCompletedEventArgs> Completed
    {
        add
        {
            EventHandler<Manipulation2DCompletedEventArgs> previous;
            EventHandler<Manipulation2DCompletedEventArgs> current = _completedHandlers;
            do
            {
                previous = current;
                var updated = (EventHandler<Manipulation2DCompletedEventArgs>)Delegate.Combine(previous, value);
                current = System.Threading.Interlocked.CompareExchange(ref _completedHandlers, updated, previous);
            }
            while (!ReferenceEquals(current, previous));
        }
        remove
        {
            EventHandler<Manipulation2DCompletedEventArgs> previous;
            EventHandler<Manipulation2DCompletedEventArgs> current = _completedHandlers;
            do
            {
                previous = current;
                var updated = (EventHandler<Manipulation2DCompletedEventArgs>)Delegate.Remove(previous, value);
                current = System.Threading.Interlocked.CompareExchange(ref _completedHandlers, updated, previous);
            }
            while (!ReferenceEquals(current, previous));
        }
    }

    /// <summary>
    /// Gets or sets the minimum radius, in coordinate units, necessary
    /// for a manipulator to participate in scaling and rotation.
    /// </summary>
    /// <remarks>
    /// <para>
    /// If a manipulator is extremely close to the center of mass of the
    /// manipulators currently being processed, a very small manipulator
    /// motion can become a very large change to rotation or scaling. To
    /// avoid this problem, set <strong>MinimumScaleRotateRadius</strong>
    /// to something greater than zero. Any manipulator that is closer than that distance to the
    /// center of mass will not be included in rotation and scaling operations.
    /// </para>
    /// <para>
    /// A typical value to use should be based on the likely magnitude of
    /// "accidental" motions of the manipulators.  For example, if the manipulator
    /// is a human finger touching a screen, a radius corresponding to a centimeter
    /// or so might be appropriate.
    /// </para>
    /// <para>
    /// The value for <strong>MinimumScaleRotateRadius</strong> must be a finite,
    /// non-negative number.
    /// </para>
    /// </remarks>
    public float MinimumScaleRotateRadius
    {
        get => field;
        set
        {
            ManipulationProcessorValidation.CheckFiniteNonNegative(value, "MinimumScaleRotateRadius");
            field = value;
        }
    } = 20F;

    /// <summary>Gets or sets the pivot information for the manipulation processor.</summary>
    /// <remarks>
    /// The <strong>Pivot</strong> property is used to provide pivot information
    /// for single-manipulator rotations. Setting this property to <strong>null</strong>
    /// disables single-manipulator rotations.
    /// </remarks>
    public ManipulationPivot2D Pivot
    {
        get => _pivot;
        set => _pivot = value;
    }

    /// <summary>Gets or sets the current set of supported manipulations.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The property tries to set a value
    /// that is not a valid combination of the
    /// <strong><see cref="Manipulations2D"></see></strong>
    /// enumeration values.</exception>
    public Manipulations2D SupportedManipulations
    {
        get => _supportedManipulations;
        set
        {
            value.CheckValue(nameof(SupportedManipulations), nameof(value));
            _supportedManipulations = value;
        }
    }

    /// <summary>Processes the specified manipulators as a single batch action.</summary>
    /// <param name="timestamp">The timestamp for the batch, in 100-nanosecond ticks.</param>
    /// <param name="manipulators">The set of manipulators that are currently in scope.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The timestamp is less than the previous timestamp for the current manipulation.
    /// </exception>
    /// <remarks>
    /// The parameter <em>manipulators</em> may be an empty list or <strong>null</strong>.
    /// If this results in the number of manipulators reaching zero, the
    /// <strong><see cref="Completed"/></strong> event is raised.
    /// </remarks>
    /// <example>
    /// <para>
    /// In the following example, the
    /// <strong><c>OnLostMouseCapture</c></strong>
    /// method of a
    /// <strong><c>UIElement</c></strong>
    /// object is overridden to call the <strong>ProcessManipulators</strong>
    /// method with the list of
    /// <strong><see cref="Manipulator2D"/></strong>
    /// objects set to <strong>null</strong>.
    /// </para>
    /// <code lang="cs">
    ///  <code source="MPIP\ManipulationAPI\ManipulationItem.xaml.cs" region="OnLostMouseCapture"/>
    ///  <code source="MPIP\ManipulationAPI\ManipulationItem.xaml.cs" region="Timestamp"/>
    /// </code>
    /// </example>
    public void ProcessManipulators(long timestamp, IEnumerable<Manipulator2D> manipulators)
    {
        ManipulationSequence manipulation = _currentManipulation;
        if (manipulation is null)
        {
            manipulation = new();
            manipulation.Started += OnManipulationStarted;
        }

        manipulation.ProcessManipulators(
            timestamp,
            manipulators,
            _settings ??= new(this));
    }

    /// <summary>Forces the current manipulation to complete and raises the <see cref="Completed"/> event.</summary>
    /// <param name="timestamp">The timestamp to complete the manipulation, in 100-nanosecond ticks.</param>
    /// <exception cref="ArgumentOutOfRangeException">The timestamp is less than the
    /// previous timestamp for the current manipulation.</exception>
    public void CompleteManipulation(long timestamp)
    {
        _currentManipulation?.CompleteManipulation(timestamp);
        _currentManipulation = null;
    }

    /// <summary>Set parameters on the manipulation processor.</summary>
    /// <param name="parameters">Parameters to set.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void SetParameters(ManipulationParameters2D parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        parameters.Set(this);
    }

    /// <summary>Here when a manipulation starts.</summary>
    /// <param name="sender">The sequence that raised the event.</param>
    /// <param name="args">The event values to forward.</param>
    private void OnManipulationStarted(object sender, Manipulation2DStartedEventArgs args)
    {
        // A new manipulation has begun, so make it the current one.
        _currentManipulation = (ManipulationSequence)sender;

        // We need to register for the Delta and Completed events on the manipulation,
        // since we've deferred doing so until this point.
        _currentManipulation.Delta += OnManipulationDelta;
        _currentManipulation.Completed += OnManipulationCompleted;

        // Fire the Started event on the manipulation processor.
        _startedHandlers?.Invoke(this, args);
    }

    /// <summary>Here when a manipulation fires a delta event.</summary>
    /// <param name="sender">The sequence that raised the event.</param>
    /// <param name="args">The event values to forward.</param>
    private void OnManipulationDelta(object sender, Manipulation2DDeltaEventArgs args)
    {
        _deltaHandlers?.Invoke(this, args);
    }

    /// <summary>Here when a manipulation completes.</summary>
    /// <param name="sender">The sequence that raised the event.</param>
    /// <param name="args">The event values to forward.</param>
    private void OnManipulationCompleted(object sender, Manipulation2DCompletedEventArgs args)
    {
        // We're done with the current manipulation.
        _currentManipulation.Started -= OnManipulationStarted;
        _currentManipulation.Delta -= OnManipulationDelta;
        _currentManipulation.Completed -= OnManipulationCompleted;
        _currentManipulation = null;

        // Fire the Completed event on the manipulation processor.
        _completedHandlers?.Invoke(this, args);
    }

    /// <summary>Reads the processor's current settings for each sequence operation.</summary>
    private sealed class SettingsAdapter : ManipulationSequence.ISettings
    {
        /// <summary>The processor supplying current settings.</summary>
        private readonly ManipulationProcessor2D _processor;

        /// <summary>Initializes a new instance of the <see cref="SettingsAdapter"/> class.</summary>
        /// <param name="processor">The processor supplying current settings.</param>
        internal SettingsAdapter(ManipulationProcessor2D processor)
        {
            _processor = processor;
        }

        /// <summary>Gets the current SupportedManipulations setting.</summary>
        public Manipulations2D SupportedManipulations => _processor.SupportedManipulations;

        /// <summary>Gets the current Pivot setting.</summary>
        public ManipulationPivot2D Pivot => _processor.Pivot;

        /// <summary>Gets the current MinimumScaleRotateRadius setting.</summary>
        public float MinimumScaleRotateRadius => _processor.MinimumScaleRotateRadius;
    }
}
