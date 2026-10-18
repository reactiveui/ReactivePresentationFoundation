// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes the expansion behavior of an inertia manipulation.</summary>
public class InertiaExpansionBehavior
{
    /// <summary>Whether an initial velocity was explicitly assigned.</summary>
    private bool _isInitialVelocitySet;

    /// <summary>The initial rate of change of size.</summary>
    private Vector _initialVelocity = new(double.NaN, double.NaN);

    /// <summary>Whether deceleration is the selected target.</summary>
    private bool _isDesiredDecelerationSet;

    /// <summary>The selected deceleration or the unset sentinel.</summary>
    private double _desiredDeceleration = double.NaN;

    /// <summary>Whether expansion is the selected target.</summary>
    private bool _isDesiredExpansionSet;

    /// <summary>The selected expansion or the unset sentinel.</summary>
    private Vector _desiredExpansion = new(double.NaN, double.NaN);

    /// <summary>Whether an initial radius was explicitly assigned.</summary>
    private bool _isInitialRadiusSet;

    /// <summary>The initial average radius.</summary>
    private double _initialRadius = 1.0;

    /// <summary>Initializes a new instance of the <see cref="InertiaExpansionBehavior"/> class.</summary>
    public InertiaExpansionBehavior()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="InertiaExpansionBehavior"/> class. The initial velocity is implicit.</summary>
    /// <param name="initialVelocity">The velocity, without marking it explicitly assigned.</param>
    internal InertiaExpansionBehavior(Vector initialVelocity) => _initialVelocity = initialVelocity;

    /// <summary>Gets or sets the initial rate of change of size.</summary>
    public Vector InitialVelocity
    {
        get => _initialVelocity;
        set
        {
            _isInitialVelocitySet = true;
            _initialVelocity = value;
        }
    }

    /// <summary>Gets or sets the desired deceleration, clearing the desired expansion.</summary>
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
            _isDesiredExpansionSet = false;
            _desiredExpansion = new(double.NaN, double.NaN);
        }
    }

    /// <summary>Gets or sets the desired total change in size, clearing the desired deceleration.</summary>
    public Vector DesiredExpansion
    {
        get => _desiredExpansion;
        set
        {
            _isDesiredExpansionSet = true;
            _desiredExpansion = value;
            _isDesiredDecelerationSet = false;
            _desiredDeceleration = double.NaN;
        }
    }

    /// <summary>Gets or sets the initial average radius.</summary>
    public double InitialRadius
    {
        get => _initialRadius;
        set
        {
            _isInitialRadiusSet = true;
            _initialRadius = value;
        }
    }

    /// <summary>Converts explicitly assigned settings into a real two-dimensional processor behavior.</summary>
    /// <param name="behavior">The optional behavior to apply.</param>
    /// <param name="processor">The destination processor.</param>
    /// <param name="initialVelocity">The fallback velocity.</param>
    internal static void ApplyParameters(InertiaExpansionBehavior behavior, InertiaProcessor2D processor, Vector initialVelocity)
    {
        if (behavior?.CanUseForInertia() != true)
        {
            return;
        }

        InertiaExpansionBehavior2D behavior2D = new();
        if (behavior._isInitialVelocitySet)
        {
            behavior2D.InitialVelocityX = (float)behavior._initialVelocity.X;
            behavior2D.InitialVelocityY = (float)behavior._initialVelocity.Y;
        }
        else
        {
            behavior2D.InitialVelocityX = (float)initialVelocity.X;
            behavior2D.InitialVelocityY = (float)initialVelocity.Y;
        }

        if (behavior._isDesiredDecelerationSet)
        {
            behavior2D.DesiredDeceleration = (float)behavior._desiredDeceleration;
        }

        if (behavior._isDesiredExpansionSet)
        {
            behavior2D.DesiredExpansionX = (float)behavior._desiredExpansion.X;
            behavior2D.DesiredExpansionY = (float)behavior._desiredExpansion.Y;
        }

        if (behavior._isInitialRadiusSet)
        {
            behavior2D.InitialRadius = (float)behavior._initialRadius;
        }

        processor.ExpansionBehavior = behavior2D;
    }

    /// <summary>Reports whether any property was explicitly assigned.</summary>
    /// <returns>Whether the behavior can be applied.</returns>
    internal bool CanUseForInertia() => _isInitialVelocitySet || _isInitialRadiusSet || _isDesiredDecelerationSet || _isDesiredExpansionSet;
}
