// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Defines a position and orientation for projection cameras.</summary>
public abstract class ProjectionCamera : Camera
{
    /// <summary>Identifies the Position dependency property.</summary>
    public static readonly DependencyProperty PositionProperty = DependencyProperty.Register(
        nameof(Position),
        typeof(Point3D),
        typeof(ProjectionCamera),
        new(new Point3D(0, 0, 0)));

    /// <summary>Identifies the LookDirection dependency property.</summary>
    public static readonly DependencyProperty LookDirectionProperty = DependencyProperty.Register(
        nameof(LookDirection),
        typeof(Vector3D),
        typeof(ProjectionCamera),
        new(new Vector3D(0, 0, -1)));

    /// <summary>Identifies the UpDirection dependency property.</summary>
    public static readonly DependencyProperty UpDirectionProperty = DependencyProperty.Register(
        nameof(UpDirection),
        typeof(Vector3D),
        typeof(ProjectionCamera),
        new(new Vector3D(0, 1, 0)));

    /// <summary>Identifies the NearPlaneDistance dependency property.</summary>
    public static readonly DependencyProperty NearPlaneDistanceProperty = DependencyProperty.Register(
        nameof(NearPlaneDistance),
        typeof(double),
        typeof(ProjectionCamera),
        new(0.125));

    /// <summary>Identifies the FarPlaneDistance dependency property.</summary>
    public static readonly DependencyProperty FarPlaneDistanceProperty = DependencyProperty.Register(
        nameof(FarPlaneDistance),
        typeof(double),
        typeof(ProjectionCamera),
        new(double.PositiveInfinity));

    /// <summary>Initializes a new instance of the <see cref="ProjectionCamera"/> class.</summary>
    internal ProjectionCamera()
    {
    }

    /// <summary>Gets or sets the Position value.</summary>
    public Point3D Position
    {
        get => (Point3D)GetValue(PositionProperty)!;
        set => SetValue(PositionProperty, value);
    }

    /// <summary>Gets or sets the LookDirection value.</summary>
    public Vector3D LookDirection
    {
        get => (Vector3D)GetValue(LookDirectionProperty)!;
        set => SetValue(LookDirectionProperty, value);
    }

    /// <summary>Gets or sets the UpDirection value.</summary>
    public Vector3D UpDirection
    {
        get => (Vector3D)GetValue(UpDirectionProperty)!;
        set => SetValue(UpDirectionProperty, value);
    }

    /// <summary>Gets or sets the NearPlaneDistance value.</summary>
    public double NearPlaneDistance
    {
        get => (double)GetValue(NearPlaneDistanceProperty)!;
        set => SetValue(NearPlaneDistanceProperty, value);
    }

    /// <summary>Gets or sets the FarPlaneDistance value.</summary>
    public double FarPlaneDistance
    {
        get => (double)GetValue(FarPlaneDistanceProperty)!;
        set => SetValue(FarPlaneDistanceProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new ProjectionCamera Clone() => (ProjectionCamera)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new ProjectionCamera CloneCurrentValue() => (ProjectionCamera)base.CloneCurrentValue();

    /// <summary>Builds the right-handed camera view matrix.</summary>
    /// <param name="view">The resulting world-to-view matrix.</param>
    /// <returns>Whether preparation or transformation succeeded.</returns>
    internal bool TryGetView(out Matrix3D view)
    {
        view = Matrix3D.Identity;
        var position = Position;
        var look = LookDirection;
        var up = UpDirection;
        if (!SceneMath.IsFinite(position) || !SceneMath.IsFinite(look) || !SceneMath.IsFinite(up) || look.LengthSquared == 0 || up.LengthSquared == 0)
        {
            return false;
        }

        look.Normalize();
        up.Normalize();
        var back = -look;
        var right = Vector3D.CrossProduct(up, back);
        if (right.LengthSquared == 0)
        {
            return false;
        }

        right.Normalize();
        view = CreateView(position, back, right);
        return ApplyTransform(ref view);
    }

    /// <summary>Builds the unfiltered view matrix used for coordinate projection.</summary>
    /// <returns>The camera's world-to-view matrix.</returns>
    internal Matrix3D GetCoordinateView()
    {
        var back = -LookDirection;
        back.Normalize();
        var right = Vector3D.CrossProduct(UpDirection, back);
        right.Normalize();
        var view = CreateView(Position, back, right);
        ApplyCoordinateTransform(ref view);
        return view;
    }

    /// <summary>Checks the required near and far clipping distances.</summary>
    /// <param name="allowInfiniteFar">Whether a positive infinite far distance is accepted.</param>
    /// <returns>The computed value.</returns>
    internal bool HasValidClipPlanes(bool allowInfiniteFar)
    {
        var near = NearPlaneDistance;
        var far = FarPlaneDistance;
        return double.IsFinite(near) && near > 0 && far > near && (double.IsFinite(far) || (allowInfiniteFar && double.IsPositiveInfinity(far)));
    }

    /// <summary>Builds a world-to-view matrix from the camera's position and orientation.</summary>
    /// <param name="position">The camera position.</param>
    /// <param name="back">The normalized backward direction.</param>
    /// <param name="right">The normalized right direction.</param>
    /// <returns>The view matrix before the camera transform.</returns>
    private static Matrix3D CreateView(Point3D position, Vector3D back, Vector3D right)
    {
        var up = Vector3D.CrossProduct(back, right);
        var positionVector = new Vector3D(position.X, position.Y, position.Z);
        return new(
            right.X,
            up.X,
            back.X,
            0,
            right.Y,
            up.Y,
            back.Y,
            0,
            right.Z,
            up.Z,
            back.Z,
            0,
            -Vector3D.DotProduct(positionVector, right),
            -Vector3D.DotProduct(positionVector, up),
            -Vector3D.DotProduct(positionVector, back),
            1);
    }
}
