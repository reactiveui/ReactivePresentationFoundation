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
        }
    } = float.NaN;
}
