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

/// <summary>Describes desired expansion behavior.</summary>
public sealed class InertiaExpansionBehavior2D : InertiaParameters2D
{
    /// <summary>The initial average radius in coordinate units.</summary>
    private float _initialRadius = 1;

    /// <summary>The desired deceleration, or NaN when a target is specified.</summary>
    private float _desiredDeceleration = float.NaN;

    /// <summary>The desired expansion along the horizontal axis.</summary>
    private float _desiredExpansionX = float.NaN;

    /// <summary>The desired expansion along the vertical axis.</summary>
    private float _desiredExpansionY = float.NaN;

    /// <summary>The initial velocity along the horizontal axis.</summary>
    private float _initialVelocityX = float.NaN;

    /// <summary>The initial velocity along the vertical axis.</summary>
    private float _initialVelocityY = float.NaN;

    /// <summary>Gets or sets the finite initial average radius, which must be at least one.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    public float InitialRadius
    {
        get => _initialRadius;
        set
        {
            InertiaValidation.CheckRadius(value);
            if (value != _initialRadius)
            {
                _initialRadius = value;
            }
        }
    }

    /// <summary>Gets or sets the finite nonnegative expansion deceleration, clearing the desired target.</summary>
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
                _desiredExpansionY = float.NaN;
                _desiredExpansionX = float.NaN;
            }
        }
    }

    /// <summary>Gets or sets the finite nonnegative horizontal expansion, clearing desired deceleration.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    public float DesiredExpansionX
    {
        get => _desiredExpansionX;
        set
        {
            InertiaValidation.CheckFiniteNonNegative(value, nameof(DesiredExpansionX));
            if (value != _desiredExpansionX)
            {
                _desiredExpansionX = value;
                _desiredDeceleration = float.NaN;
            }
        }
    }

    /// <summary>Gets or sets the finite nonnegative vertical expansion, clearing desired deceleration.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    public float DesiredExpansionY
    {
        get => _desiredExpansionY;
        set
        {
            InertiaValidation.CheckFiniteNonNegative(value, nameof(DesiredExpansionY));
            if (value != _desiredExpansionY)
            {
                _desiredExpansionY = value;
                _desiredDeceleration = float.NaN;
            }
        }
    }

    /// <summary>Gets or sets the finite initial horizontal expansion velocity.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    public float InitialVelocityX
    {
        get => _initialVelocityX;
        set
        {
            InertiaValidation.CheckFinite(value, nameof(InitialVelocityX));
            if (value != _initialVelocityX)
            {
                _initialVelocityX = value;
            }
        }
    }

    /// <summary>Gets or sets the finite initial vertical expansion velocity.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is outside the property's range.</exception>
    public float InitialVelocityY
    {
        get => _initialVelocityY;
        set
        {
            InertiaValidation.CheckFinite(value, nameof(InitialVelocityY));
            if (value != _initialVelocityY)
            {
                _initialVelocityY = value;
            }
        }
    }
}
