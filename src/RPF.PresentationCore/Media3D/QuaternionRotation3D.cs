// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Represents a rotation by a quaternion.</summary>
public sealed class QuaternionRotation3D : Rotation3D
{
    /// <summary>Identifies the Quaternion dependency property.</summary>
    public static readonly DependencyProperty QuaternionProperty = DependencyProperty.Register(
        nameof(Quaternion),
        typeof(Quaternion),
        typeof(QuaternionRotation3D),
        new(Quaternion.Identity));

    /// <summary>Initializes a new instance of the <see cref="QuaternionRotation3D"/> class.</summary>
    public QuaternionRotation3D()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="QuaternionRotation3D"/> class.</summary>
    /// <param name="quaternion">The quaternion value.</param>
    public QuaternionRotation3D(Quaternion quaternion) => Quaternion = quaternion;

    /// <summary>Gets or sets the Quaternion value.</summary>
    public Quaternion Quaternion
    {
        get => (Quaternion)GetValue(QuaternionProperty)!;
        set => SetValue(QuaternionProperty, value);
    }

    /// <inheritdoc/>
    internal override Quaternion InternalQuaternion => Quaternion;

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new QuaternionRotation3D Clone() => (QuaternionRotation3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new QuaternionRotation3D CloneCurrentValue() => (QuaternionRotation3D)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new QuaternionRotation3D();
}
