// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

#nullable disable

using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input.Manipulations;

/// <summary>Describes desired rotation behavior.</summary>
public sealed class InertiaRotationBehavior2D : InertiaParameters2D
{
    /// <summary>The desired deceleration, or NaN when a target is specified.</summary>
    private float _desiredDeceleration = float.NaN;

    /// <summary>The desired angular rotation in radians.</summary>
    private float _desiredRotation = float.NaN;

    /// <summary>Gets or sets the finite nonnegative rotation deceleration, clearing the desired target.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    [SuppressMessage("Compatibility", "SST1473", Justification = "Canonical setters compare exact numeric equality and preserve stored signed-zero bits on equal assignments.")]
    public float DesiredDeceleration
    {
        get => _desiredDeceleration;
        set
        {
            InertiaValidation.CheckFiniteNonNegative(value, nameof(DesiredDeceleration));
            if (value == _desiredDeceleration)
            {
                return;
            }

            _desiredDeceleration = value;
            _desiredRotation = float.NaN;
            NotifyChanged(nameof(DesiredDeceleration));
        }
    }

    /// <summary>Gets or sets the finite nonnegative angular target, clearing desired deceleration.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    [SuppressMessage("Compatibility", "SST1473", Justification = "Canonical setters compare exact numeric equality and preserve stored signed-zero bits on equal assignments.")]
    public float DesiredRotation
    {
        get => _desiredRotation;
        set
        {
            InertiaValidation.CheckFiniteNonNegative(value, nameof(DesiredRotation));
            if (value == _desiredRotation)
            {
                return;
            }

            _desiredRotation = value;
            _desiredDeceleration = float.NaN;
            NotifyChanged(nameof(DesiredRotation));
        }
    }

    /// <summary>Gets or sets the finite initial angular velocity.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    [SuppressMessage("Compatibility", "SST1473", Justification = "Canonical setters compare exact numeric equality and preserve stored signed-zero bits on equal assignments.")]
    [SuppressMessage("Compatibility", "SST1492", Justification = "The equality guard preserves the stored sign of zero when the assigned zero has the opposite sign.")]
    public float InitialVelocity
    {
        get => field;
        set
        {
            InertiaValidation.CheckFinite(value, nameof(InitialVelocity));
            if (value == field)
            {
                return;
            }

            field = value;
            NotifyChanged(nameof(InitialVelocity));
        }
    } = float.NaN;

    /// <summary>Validates settings when public processor execution begins.</summary>
    internal void CheckValid()
    {
        if (float.IsNaN(InitialVelocity))
        {
            return;
        }

        if (!(float.IsNaN(_desiredDeceleration) && float.IsNaN(_desiredRotation)))
        {
            return;
        }

        throw InertiaValidation.Unspecified("RotationBehavior.DesiredDeceleration", "RotationBehavior.DesiredRotation");
    }
}
