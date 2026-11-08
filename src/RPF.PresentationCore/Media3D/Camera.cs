// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.Animation;

namespace System.Windows.Media.Media3D;

/// <summary>Defines the viewing transform for a three-dimensional scene.</summary>
public abstract class Camera : Animatable, IFormattable
{
    /// <summary>Identifies the Transform dependency property.</summary>
    public static readonly DependencyProperty TransformProperty = DependencyProperty.Register(
        nameof(Transform),
        typeof(Transform3D),
        typeof(Camera),
        new(Transform3D.Identity));

    /// <summary>Initializes a new instance of the <see cref="Camera"/> class.</summary>
    internal Camera()
    {
    }

    /// <summary>Gets or sets the Transform value.</summary>
    public Transform3D Transform
    {
        get => (Transform3D)GetValue(TransformProperty)!;
        set => SetValue(TransformProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Camera Clone() => (Camera)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Camera CloneCurrentValue() => (Camera)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override string ToString() => ToString(System.Globalization.CultureInfo.CurrentCulture);

    /// <summary>Formats the camera using the supplied culture.</summary>
    /// <param name="provider">The formatting provider.</param>
    /// <returns>The computed value.</returns>
    public string ToString(IFormatProvider? provider)
    {
        ReadPreamble();
        return GetType().FullName!;
    }

    /// <summary>Prepares finite row-vector view and projection matrices.</summary>
    /// <param name="aspectRatio">The positive viewport width-to-height ratio.</param>
    /// <param name="view">The resulting world-to-view matrix.</param>
    /// <param name="projection">The resulting view-to-clip matrix.</param>
    /// <returns>Whether preparation or transformation succeeded.</returns>
    internal abstract bool TryGetMatrices(double aspectRatio, out Matrix3D view, out Matrix3D projection);

    /// <summary>Builds the matrices used by coordinate projection.</summary>
    /// <param name="aspectRatio">The viewport width divided by its height.</param>
    /// <param name="view">The world-to-view matrix.</param>
    /// <param name="projection">The view-to-clip matrix.</param>
    internal abstract void GetCoordinateMatrices(double aspectRatio, out Matrix3D view, out Matrix3D projection);

    /// <summary>Applies the camera transform for coordinate projection, including singular transforms.</summary>
    /// <param name="view">The world-to-view matrix.</param>
    internal void ApplyCoordinateTransform(ref Matrix3D view)
    {
        if (Transform is not { } transform || ReferenceEquals(transform, Transform3D.Identity))
        {
            return;
        }

        var inverse = transform.Value;
        const double inversionTolerance = 2.2204460492503131e-15;
        if (Math.Abs(inverse.Determinant) < inversionTolerance || !inverse.HasInverse)
        {
            const double nan = double.NaN;
            view = new(nan, nan, nan, nan, nan, nan, nan, nan, nan, nan, nan, nan, nan, nan, nan, nan);
            return;
        }

        inverse.Invert();
        view = inverse * view;
    }

    /// <summary>Prepends the inverse camera transform to the world-to-view matrix.</summary>
    /// <param name="view">The resulting world-to-view matrix.</param>
    /// <returns>The computed value.</returns>
    internal bool ApplyTransform(ref Matrix3D view)
    {
        if (Transform is not { } transform)
        {
            return true;
        }

        var inverse = transform.Value;
        if (!SceneMath.IsFinite(inverse) || !inverse.HasInverse)
        {
            return false;
        }

        inverse.Invert();
        inverse.Append(view);
        view = inverse;
        return SceneMath.IsFinite(view);
    }

    /// <inheritdoc/>
    string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ToString(formatProvider);
}
