// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.Animation;

namespace System.Windows.Media.Media3D;

/// <summary>Represents a three-dimensional rotation.</summary>
public abstract class Rotation3D : Animatable, IFormattable
{
    /// <summary>Initializes a new instance of the <see cref="Rotation3D"/> class.</summary>
    internal Rotation3D()
    {
    }

    /// <summary>Gets the immutable identity rotation.</summary>
    public static Rotation3D Identity { get; } = CreateIdentity();

    /// <summary>Gets the current quaternion representation.</summary>
    internal abstract Quaternion InternalQuaternion
    {
        get;
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Rotation3D Clone() => (Rotation3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Rotation3D CloneCurrentValue() => (Rotation3D)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override string ToString() => ToString(System.Globalization.CultureInfo.CurrentCulture);

    /// <summary>Formats the rotation with the supplied culture.</summary>
    /// <param name="provider">The formatting provider.</param>
    /// <returns>The computed value.</returns>
    public string ToString(IFormatProvider? provider) => ((IFormattable)InternalQuaternion).ToString(null, provider);

    /// <summary>Creates the shared frozen identity resource.</summary>
    /// <returns>The computed value.</returns>
    private static QuaternionRotation3D CreateIdentity()
    {
        var value = new QuaternionRotation3D(Quaternion.Identity);
        value.Freeze();
        return value;
    }

    /// <inheritdoc/>
    string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ((IFormattable)InternalQuaternion).ToString(format, formatProvider);
}
