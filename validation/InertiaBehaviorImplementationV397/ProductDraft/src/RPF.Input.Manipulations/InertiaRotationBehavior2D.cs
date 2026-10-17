// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

#nullable disable

// Canonical setters compare exact numeric equality, including signed zero.
#pragma warning disable SST1473

namespace System.Windows.Input.Manipulations;

/// <summary>Describes desired rotation behavior.</summary>
public sealed class InertiaRotationBehavior2D : InertiaParameters2D
{
    /// <summary>The desired deceleration, or NaN when a target is specified.</summary>
    private float _desiredDeceleration = float.NaN;

    /// <summary>The desired angular rotation in radians.</summary>
    private float _desiredRotation = float.NaN;

    /// <summary>The initial angular velocity in radians per millisecond.</summary>
    private float _initialVelocity = float.NaN;

    /// <summary>Gets or sets the finite nonnegative rotation deceleration, clearing the desired target.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    public float DesiredDeceleration
    {
        get => _desiredDeceleration;
        set
        {
            InertiaValidation.CheckFiniteNonNegative(value, nameof(DesiredDeceleration));
            if (value != _desiredDeceleration)
            {
                _desiredDeceleration = value;
                _desiredRotation = float.NaN;
            }
        }
    }

    /// <summary>Gets or sets the finite nonnegative angular target, clearing desired deceleration.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    public float DesiredRotation
    {
        get => _desiredRotation;
        set
        {
            InertiaValidation.CheckFiniteNonNegative(value, nameof(DesiredRotation));
            if (value != _desiredRotation)
            {
                _desiredRotation = value;
                _desiredDeceleration = float.NaN;
            }
        }
    }

    /// <summary>Gets or sets the finite initial angular velocity.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    public float InitialVelocity
    {
        get => _initialVelocity;
        set
        {
            InertiaValidation.CheckFinite(value, nameof(InitialVelocity));
            if (value != _initialVelocity)
            {
                _initialVelocity = value;
            }
        }
    }
}
