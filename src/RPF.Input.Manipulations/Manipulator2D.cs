// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.
using System.Diagnostics.CodeAnalysis;

#nullable disable
namespace System.Windows.Input.Manipulations;

/// <summary>Represents a two-dimensional manipulator at an instant in time.</summary>
[SuppressMessage("Compatibility", "CA1066", Justification = "The canonical struct has no IEquatable interface or typed Equals overload.")]
[SuppressMessage("Compatibility", "PSH1005", Justification = "The canonical equality contract has object Equals and operators without a typed Equals overload.")]
[SuppressMessage("Compatibility", "SST1460", Justification = "Canonical public members have no IsReadOnlyAttribute.")]
public struct Manipulator2D
{
    /// <summary>The manipulator identifier.</summary>
    private int _id;

    /// <summary>The horizontal coordinate.</summary>
    private float _x;

    /// <summary>The vertical coordinate.</summary>
    private float _y;

    /// <summary>Initializes a new instance of the <see cref="Manipulator2D"/> struct.</summary>
    /// <param name="id">The identifier of the manipulator.</param>
    /// <param name="x">The finite horizontal coordinate.</param>
    /// <param name="y">The finite vertical coordinate.</param>
    /// <exception cref="ArgumentOutOfRangeException">A coordinate is NaN or infinity.</exception>
    public Manipulator2D(int id, float x, float y)
    {
        CheckFinite(x, nameof(x), nameof(x));
        CheckFinite(y, nameof(y), nameof(y));
        _id = id;
        _x = x;
        _y = y;
    }

    /// <summary>Gets or sets the identifier of the manipulator.</summary>
    [SuppressMessage("Compatibility", "SST1420", Justification = "Explicit storage preserves canonical non-readonly accessor metadata.")]
    public int Id
    {
        get => _id;
        set => _id = value;
    }

    /// <summary>Gets or sets the finite horizontal coordinate of the manipulator.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is NaN or infinity.</exception>
    public float X
    {
        get => _x;
        set
        {
            CheckFinite(value, nameof(X), nameof(value));
            _x = value;
        }
    }

    /// <summary>Gets or sets the finite vertical coordinate of the manipulator.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is NaN or infinity.</exception>
    public float Y
    {
        get => _y;
        set
        {
            CheckFinite(value, nameof(Y), nameof(value));
            _y = value;
        }
    }

    /// <summary>Determines whether two manipulators have the same identifier and coordinates.</summary>
    /// <param name="manipulator1">The first manipulator.</param>
    /// <param name="manipulator2">The second manipulator.</param>
    /// <returns>Whether the identifier and both coordinates are equal.</returns>
    [SuppressMessage("Compatibility", "SST1473", Justification = "Canonical coordinate equality uses exact floating-point comparisons.")]
    public static bool operator ==(Manipulator2D manipulator1, Manipulator2D manipulator2) =>
        manipulator1.Id == manipulator2.Id &&
        manipulator1.X == manipulator2.X &&
        manipulator1.Y == manipulator2.Y;

    /// <summary>Determines whether two manipulators differ in identifier or coordinates.</summary>
    /// <param name="manipulator1">The first manipulator.</param>
    /// <param name="manipulator2">The second manipulator.</param>
    /// <returns>Whether the manipulators have different values.</returns>
    [SuppressMessage("Compatibility", "SST1172", Justification = "Negating canonical equality avoids recursively invoking this inequality operator.")]
    public static bool operator !=(Manipulator2D manipulator1, Manipulator2D manipulator2) =>
        !(manipulator1 == manipulator2);

    /// <summary>Determines whether an object represents the same manipulator value.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>Whether the object is a manipulator with the same identifier and coordinates.</returns>
    public override bool Equals(object obj) => obj is Manipulator2D manipulator && manipulator == this;

    /// <summary>Returns the XOR of the identifier and coordinate hash codes.</summary>
    /// <returns>The hash code for this value.</returns>
    [SuppressMessage("Compatibility", "SST1482", Justification = "The canonical mutable value hash includes the identifier and both coordinate fields.")]
    public override int GetHashCode() => _id.GetHashCode() ^ _x.GetHashCode() ^ _y.GetHashCode();

    /// <summary>Rejects nonfinite coordinates before a constructor or setter stores them.</summary>
    /// <param name="value">The proposed coordinate.</param>
    /// <param name="displayName">The canonical name displayed in the exception message.</param>
    /// <param name="parameterName">The canonical exception parameter name.</param>
    private static void CheckFinite(float value, string displayName, string parameterName)
    {
        if (!float.IsNaN(value) && !float.IsInfinity(value))
        {
            return;
        }

        throw new ArgumentOutOfRangeException(parameterName, value, $"Value of {displayName} must be finite.");
    }
}
