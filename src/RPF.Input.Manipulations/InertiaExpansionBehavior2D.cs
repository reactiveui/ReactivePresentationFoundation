// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

#nullable disable

using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input.Manipulations;

/// <summary>Describes desired expansion behavior.</summary>
public sealed class InertiaExpansionBehavior2D : InertiaParameters2D
{
    /// <summary>The desired deceleration, or NaN when a target is specified.</summary>
    private float _desiredDeceleration = float.NaN;

    /// <summary>The desired expansion along the horizontal axis.</summary>
    private float _desiredExpansionX = float.NaN;

    /// <summary>The desired expansion along the vertical axis.</summary>
    private float _desiredExpansionY = float.NaN;

    /// <summary>Gets or sets the finite initial average radius, which must be at least one.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    [SuppressMessage("Compatibility", "SST1473", Justification = "The canonical setter compares exact numeric equality before deciding whether to write storage.")]
    [SuppressMessage("Compatibility", "SST1492", Justification = "The canonical setter validates first and leaves storage untouched on equal assignments.")]
    public float InitialRadius
    {
        get => field;
        set
        {
            InertiaValidation.CheckRadius(value);
            if (value == field)
            {
                return;
            }

            field = value;
            NotifyChanged(nameof(InitialRadius));
        }
    } = 1;

    /// <summary>Gets or sets the finite nonnegative expansion deceleration, clearing the desired target.</summary>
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
            _desiredExpansionY = float.NaN;
            _desiredExpansionX = float.NaN;
            NotifyChanged(nameof(DesiredDeceleration));
        }
    }

    /// <summary>Gets or sets the finite nonnegative horizontal expansion, clearing desired deceleration.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    [SuppressMessage("Compatibility", "SST1473", Justification = "Canonical setters compare exact numeric equality and preserve stored signed-zero bits on equal assignments.")]
    public float DesiredExpansionX
    {
        get => _desiredExpansionX;
        set
        {
            InertiaValidation.CheckFiniteNonNegative(value, nameof(DesiredExpansionX));
            if (value == _desiredExpansionX)
            {
                return;
            }

            _desiredExpansionX = value;
            _desiredDeceleration = float.NaN;
            NotifyChanged(nameof(DesiredExpansionX));
        }
    }

    /// <summary>Gets or sets the finite nonnegative vertical expansion, clearing desired deceleration.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    [SuppressMessage("Compatibility", "SST1473", Justification = "Canonical setters compare exact numeric equality and preserve stored signed-zero bits on equal assignments.")]
    public float DesiredExpansionY
    {
        get => _desiredExpansionY;
        set
        {
            InertiaValidation.CheckFiniteNonNegative(value, nameof(DesiredExpansionY));
            if (value == _desiredExpansionY)
            {
                return;
            }

            _desiredExpansionY = value;
            _desiredDeceleration = float.NaN;
            NotifyChanged(nameof(DesiredExpansionY));
        }
    }

    /// <summary>Gets or sets the finite initial horizontal expansion velocity.</summary>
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

    /// <summary>Gets or sets the finite initial vertical expansion velocity.</summary>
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

    /// <summary>Checks proportionality before checking the required target.</summary>
    [SuppressMessage("Compatibility", "SST1473", Justification = "The canonical proportionality check uses exact float equality, including NaN and signed-zero behavior.")]
    internal void CheckValid()
    {
        if (float.IsNaN(InitialVelocityX) && float.IsNaN(InitialVelocityY))
        {
            return;
        }

        if (InitialVelocityX != InitialVelocityY)
        {
            throw InertiaValidation.NonProportional("ExpansionBehavior.InitialVelocityX", "ExpansionBehavior.InitialVelocityY");
        }

        if (!float.IsNaN(_desiredExpansionX) && !float.IsNaN(_desiredExpansionY) && _desiredExpansionX != _desiredExpansionY)
        {
            throw InertiaValidation.NonProportional("ExpansionBehavior.DesiredExpansionX", "ExpansionBehavior.DesiredExpansionY");
        }

        if (!(float.IsNaN(_desiredDeceleration) && (float.IsNaN(_desiredExpansionX) || float.IsNaN(_desiredExpansionY))))
        {
            return;
        }

        throw new InvalidOperationException("Either ExpansionBehavior.DesiredDeceleration, or ExpansionBehavior.DesiredExpansionX and ExpansionBehavior.DesiredExpansionY, needs to be specified.");
    }
}
