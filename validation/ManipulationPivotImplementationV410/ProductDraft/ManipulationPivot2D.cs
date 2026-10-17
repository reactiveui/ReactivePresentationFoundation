// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

#nullable disable
namespace System.Windows.Input.Manipulations;

/// <summary>Represents pivot information for single-manipulator rotations.</summary>
public sealed class ManipulationPivot2D : ManipulationParameters2D
{
    /// <summary>The horizontal pivot coordinate.</summary>
    private float _x = float.NaN;

    /// <summary>The vertical pivot coordinate.</summary>
    private float _y = float.NaN;

    /// <summary>The pivot radius.</summary>
    private float _radius = float.NaN;

    /// <summary>Gets or sets the finite or NaN horizontal pivot coordinate.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is infinity.</exception>
    public float X
    {
        get => _x;
        set
        {
            CheckFiniteOrNaN(value, nameof(X));
            _x = value;
        }
    }

    /// <summary>Gets or sets the finite or NaN vertical pivot coordinate.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is infinity.</exception>
    public float Y
    {
        get => _y;
        set
        {
            CheckFiniteOrNaN(value, nameof(Y));
            _y = value;
        }
    }

    /// <summary>Gets or sets the finite radius of at least one, or NaN for no limit.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is infinity or less than one.</exception>
    public float Radius
    {
        get => _radius;
        set
        {
            CheckPivotRadius(value);
            _radius = value;
        }
    }

    /// <summary>Rejects infinite coordinates before storing them.</summary>
    /// <param name="value">The proposed coordinate.</param>
    /// <param name="propertyName">The canonical property name in the exception message.</param>
    private static void CheckFiniteOrNaN(float value, string propertyName)
    {
        if (!(float.IsNaN(value) || !float.IsInfinity(value)))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, $"Value of {propertyName} must be finite or NaN.");
        }
    }

    /// <summary>Rejects an infinite or undersized radius before storing it.</summary>
    /// <param name="value">The proposed radius.</param>
    private static void CheckPivotRadius(float value)
    {
        if (!float.IsNaN(value) && (float.IsInfinity(value) || value < 1.0F))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Value of Radius must be either NaN, or a finite value greater than or equal to 1.");
        }
    }
}
