// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes the rotation behavior of an inertia manipulation.</summary>
public class InertiaRotationBehavior
{
    /// <summary>Whether an initial velocity was explicitly assigned.</summary>
    private bool _isInitialVelocitySet;

    /// <summary>The initial angular velocity in degrees per millisecond.</summary>
    private double _initialVelocity = double.NaN;

    /// <summary>Whether deceleration is the selected target.</summary>
    private bool _isDesiredDecelerationSet;

    /// <summary>The selected deceleration or the unset sentinel.</summary>
    private double _desiredDeceleration = double.NaN;

    /// <summary>Whether rotation is the selected target.</summary>
    private bool _isDesiredRotationSet;

    /// <summary>The selected rotation or the unset sentinel.</summary>
    private double _desiredRotation = double.NaN;

    /// <summary>Initializes a new instance of the <see cref="InertiaRotationBehavior"/> class.</summary>
    public InertiaRotationBehavior()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="InertiaRotationBehavior"/> class. The initial velocity is implicit.</summary>
    /// <param name="initialVelocity">The velocity, without marking it explicitly assigned.</param>
    internal InertiaRotationBehavior(double initialVelocity) => _initialVelocity = initialVelocity;

    /// <summary>Gets or sets the initial angular velocity in degrees per millisecond.</summary>
    public double InitialVelocity
    {
        get => _initialVelocity;
        set
        {
            _isInitialVelocitySet = true;
            _initialVelocity = value;
        }
    }

    /// <summary>Gets or sets the desired deceleration, clearing the desired rotation.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is infinite or NaN.</exception>
    public double DesiredDeceleration
    {
        get => _desiredDeceleration;
        set
        {
            if (double.IsInfinity(value) || double.IsNaN(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _isDesiredDecelerationSet = true;
            _desiredDeceleration = value;
            _isDesiredRotationSet = false;
            _desiredRotation = double.NaN;
        }
    }

    /// <summary>Gets or sets the desired total rotation in degrees, clearing the desired deceleration.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is infinite or NaN.</exception>
    public double DesiredRotation
    {
        get => _desiredRotation;
        set
        {
            if (double.IsInfinity(value) || double.IsNaN(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _isDesiredRotationSet = true;
            _desiredRotation = value;
            _isDesiredDecelerationSet = false;
            _desiredDeceleration = double.NaN;
        }
    }

    /// <summary>Converts assigned degree settings into a real two-dimensional processor behavior.</summary>
    /// <param name="behavior">The optional behavior to apply.</param>
    /// <param name="processor">The destination processor.</param>
    /// <param name="initialVelocity">The fallback angular velocity in degrees per millisecond.</param>
    internal static void ApplyParameters(InertiaRotationBehavior behavior, InertiaProcessor2D processor, double initialVelocity)
    {
        if (behavior?.CanUseForInertia() != true)
        {
            return;
        }

        InertiaRotationBehavior2D behavior2D = new();
        if (behavior._isInitialVelocitySet)
        {
            behavior2D.InitialVelocity = (float)AngleUtil.DegreesToRadians(behavior._initialVelocity);
        }
        else
        {
            behavior2D.InitialVelocity = (float)AngleUtil.DegreesToRadians(initialVelocity);
        }

        if (behavior._isDesiredDecelerationSet)
        {
            behavior2D.DesiredDeceleration = (float)AngleUtil.DegreesToRadians(behavior._desiredDeceleration);
        }

        if (behavior._isDesiredRotationSet)
        {
            behavior2D.DesiredRotation = (float)AngleUtil.DegreesToRadians(behavior._desiredRotation);
        }

        processor.RotationBehavior = behavior2D;
    }

    /// <summary>Reports whether any property was explicitly assigned.</summary>
    /// <returns>Whether the behavior can be applied.</returns>
    internal bool CanUseForInertia() => _isInitialVelocitySet || _isDesiredDecelerationSet || _isDesiredRotationSet;
}
