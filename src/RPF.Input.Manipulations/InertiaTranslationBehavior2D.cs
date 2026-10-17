// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

#nullable disable

using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input.Manipulations;

/// <summary>Describes desired translation behavior.</summary>
public sealed class InertiaTranslationBehavior2D : InertiaParameters2D
{
    /// <summary>The desired deceleration, or NaN when a target is specified.</summary>
    private float _desiredDeceleration = float.NaN;

    /// <summary>The desired distance along the velocity vector.</summary>
    private float _desiredDisplacement = float.NaN;

    /// <summary>Gets or sets the finite nonnegative translation deceleration, clearing the desired target.</summary>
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
            _desiredDisplacement = float.NaN;
            NotifyChanged(nameof(DesiredDeceleration));
        }
    }

    /// <summary>Gets or sets the finite nonnegative travel distance, clearing desired deceleration.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    [SuppressMessage("Compatibility", "SST1473", Justification = "Canonical setters compare exact numeric equality and preserve stored signed-zero bits on equal assignments.")]
    public float DesiredDisplacement
    {
        get => _desiredDisplacement;
        set
        {
            InertiaValidation.CheckFiniteNonNegative(value, nameof(DesiredDisplacement));
            if (value == _desiredDisplacement)
            {
                return;
            }

            _desiredDisplacement = value;
            _desiredDeceleration = float.NaN;
            NotifyChanged(nameof(DesiredDisplacement));
        }
    }

    /// <summary>Gets or sets the finite initial horizontal translation velocity.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    [SuppressMessage("Compatibility", "SST1473", Justification = "Canonical setters compare exact numeric equality and preserve stored signed-zero bits on equal assignments.")]
    [SuppressMessage("Compatibility", "SST1492", Justification = "The equality guard preserves the stored sign of zero when the assigned zero has the opposite sign.")]
    public float InitialVelocityX
    {
        get => field;
        set
        {
            InertiaValidation.CheckFinite(value, nameof(InitialVelocityX));
            if (value == field)
            {
                return;
            }

            field = value;
            NotifyChanged(nameof(InitialVelocityX));
        }
    } = float.NaN;

    /// <summary>Gets or sets the finite initial vertical translation velocity.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    [SuppressMessage("Compatibility", "SST1473", Justification = "Canonical setters compare exact numeric equality and preserve stored signed-zero bits on equal assignments.")]
    [SuppressMessage("Compatibility", "SST1492", Justification = "The equality guard preserves the stored sign of zero when the assigned zero has the opposite sign.")]
    public float InitialVelocityY
    {
        get => field;
        set
        {
            InertiaValidation.CheckFinite(value, nameof(InitialVelocityY));
            if (value == field)
            {
                return;
            }

            field = value;
            NotifyChanged(nameof(InitialVelocityY));
        }
    } = float.NaN;

    /// <summary>Validates settings when public processor execution begins.</summary>
    internal void CheckValid()
    {
        if (float.IsNaN(InitialVelocityX) && float.IsNaN(InitialVelocityY))
        {
            return;
        }

        if (!(float.IsNaN(_desiredDeceleration) && float.IsNaN(_desiredDisplacement)))
        {
            return;
        }

        throw InertiaValidation.Unspecified("TranslationBehavior.DesiredDeceleration", "TranslationBehavior.DesiredDisplacement");
    }
}
