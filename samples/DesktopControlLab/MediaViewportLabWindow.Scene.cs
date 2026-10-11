// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;

namespace DesktopControlLab;

/// <summary>Constructs shared scene geometry, cameras, animation and projected picking commands.</summary>
public sealed partial class MediaViewportLabWindow
{
    /// <summary>The exact invariant projected picking observation template.</summary>
    private static readonly CompositeFormat PickingFormat = CompositeFormat.Parse(
        "Center pick: triangle vertices {0}, {1}, {2}; ray distance {3:F3}; " +
        "barycentric weights {4:F3}, {5:F3}, {6:F3}.");

    /// <summary>Replaces owned visuals while sharing one frozen mesh and material resource.</summary>
    /// <param name="count">The bounded number of cube instances, from 1 to 192.</param>
    public void ReplaceScene(int count)
    {
        VerifySessionOpen();
        if (count < 1 || count > MaximumSceneCount)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        var mesh = CreateCube();
        mesh.Freeze();
        var material = new MaterialGroup();
        material.Children.Add(new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(44, 139, 216))));
        material.Children.Add(new SpecularMaterial(new SolidColorBrush(Color.FromRgb(220, 237, 255)), 24));
        material.Freeze();
        var towers = CreateTowers(mesh, material, count);

        var lights = new Model3DGroup();
        lights.Children.Add(new AmbientLight(Color.FromRgb(65, 65, 65)));
        lights.Children.Add(new DirectionalLight(Colors.White, new Vector3D(-1, -2, -3)));
        var floorMaterial = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(80, 87, 105)));
        floorMaterial.Freeze();
        var floor = new GeometryModel3D(mesh, floorMaterial) { Transform = new ScaleTransform3D(5, 0.08, 5) };
        floor.Transform = new Transform3DGroup { Children = new Transform3DCollection { floor.Transform, new TranslateTransform3D(0, -1.6, 0) } };
        _viewport.Children.Clear();
        _viewport.Children.Add(new ModelVisual3D { Content = lights });
        _viewport.Children.Add(new ModelVisual3D { Content = floor });
        _viewport.Children.Add(towers);
        _sharedMesh = mesh;
        _sharedMaterial = material;
        _instanceCount = count;
        _sceneRevision++;
        _sceneStatus.Text = Format($"Scene {_sceneRevision}: {_instanceCount} towers + floor; 3 visual roots; shared frozen cube/material; opaque depth and directional/specular light.");
    }

    /// <summary>Selects a real projection camera while retaining scene resources.</summary>
    /// <param name="orthographic">Whether to use orthographic projection.</param>
    public void SelectCamera(bool orthographic)
    {
        VerifySessionOpen();
        _orthographic = orthographic;
        ProjectionCamera camera = orthographic ? new OrthographicCamera { Width = 11 } : new PerspectiveCamera { FieldOfView = 55 };
        camera.Position = new Point3D(7, 6, 10);
        camera.LookDirection = new Vector3D(-7, -6, -10);
        camera.UpDirection = new Vector3D(0, 1, 0);
        camera.NearPlaneDistance = 0.1;
        camera.FarPlaneDistance = 100;
        _viewport.Camera = camera;
    }

    /// <summary>Animates the actual shared AxisAngleRotation3D dependency property.</summary>
    /// <param name="active">Whether to attach the repeating animation.</param>
    public void SetAnimation(bool active)
    {
        VerifyAccess();
        if (active)
        {
            VerifySessionOpen();
        }

        if (active)
        {
            _rotation.BeginAnimation(AxisAngleRotation3D.AngleProperty, new DoubleAnimation
            {
                From = 0,
                To = FullRotationDegrees,
                Duration = new Duration(TimeSpan.FromSeconds(RotationPeriodSeconds)),
                RepeatBehavior = RepeatBehavior.Forever,
            });
        }
        else
        {
            _rotation.BeginAnimation(AxisAngleRotation3D.AngleProperty, null);
            _rotation.Angle = 0;
        }

        _animationActive = active;
    }

    /// <summary>Queries genuine projected scene picking at the arranged viewport center.</summary>
    public void PickViewportCenter()
    {
        const int CenterDivisor = 2;
        VerifySessionOpen();
        RayMeshGeometry3DHitTestResult? triangle = null;
        VisualTreeHelper.HitTest(
            _viewport,
            null,
            result =>
            {
                if (result is not RayMeshGeometry3DHitTestResult meshResult)
                {
                    return HitTestResultBehavior.Continue;
                }

                triangle = meshResult;
                return HitTestResultBehavior.Stop;
            },
            new PointHitTestParameters(new Point(_viewport.ActualWidth / CenterDivisor, _viewport.ActualHeight / CenterDivisor)));
        _runStatus.Text = triangle is null
            ? "Center pick: no triangle result."
            : string.Format(
                CultureInfo.InvariantCulture,
                PickingFormat,
                triangle.VertexIndex1,
                triangle.VertexIndex2,
                triangle.VertexIndex3,
                triangle.DistanceToRayOrigin,
                triangle.VertexWeight1,
                triangle.VertexWeight2,
                triangle.VertexWeight3);
    }

    /// <summary>Builds the six independently normaled faces of the shared cube mesh.</summary>
    /// <returns>The actual cube geometry before it is frozen.</returns>
    private static MeshGeometry3D CreateCube()
    {
        var mesh = new MeshGeometry3D();
        AddFace(mesh, new Vector3D(0, 0, 1), new(-1, -1, 1), new(1, -1, 1), new(1, 1, 1), new(-1, 1, 1));
        AddFace(mesh, new Vector3D(0, 0, -1), new(1, -1, -1), new(-1, -1, -1), new(-1, 1, -1), new(1, 1, -1));
        AddFace(mesh, new Vector3D(1, 0, 0), new(1, -1, 1), new(1, -1, -1), new(1, 1, -1), new(1, 1, 1));
        AddFace(mesh, new Vector3D(-1, 0, 0), new(-1, -1, -1), new(-1, -1, 1), new(-1, 1, 1), new(-1, 1, -1));
        AddFace(mesh, new Vector3D(0, 1, 0), new(-1, 1, 1), new(1, 1, 1), new(1, 1, -1), new(-1, 1, -1));
        AddFace(mesh, new Vector3D(0, -1, 0), new(-1, -1, -1), new(1, -1, -1), new(1, -1, 1), new(-1, -1, 1));
        return mesh;
    }

    /// <summary>Appends four face vertices, four normals and two genuine triangles.</summary>
    /// <param name="mesh">The mesh supplied to this operation.</param>
    /// <param name="normal">The normal supplied to this operation.</param>
    /// <param name="first">The first supplied to this operation.</param>
    /// <param name="second">The second supplied to this operation.</param>
    /// <param name="third">The third supplied to this operation.</param>
    /// <param name="fourth">The fourth supplied to this operation.</param>
    private static void AddFace(MeshGeometry3D mesh, Vector3D normal, Point3D first, Point3D second, Point3D third, Point3D fourth)
    {
        const int FaceVertices = 4;
        var start = mesh.Positions.Count;
        mesh.Positions.Add(first);
        mesh.Positions.Add(second);
        mesh.Positions.Add(third);
        mesh.Positions.Add(fourth);
        for (var index = 0; index < FaceVertices; index++)
        {
            mesh.Normals.Add(normal);
        }

        int[] indices = [0, 1, 2, 0, 2, 3];
        foreach (var index in indices)
        {
            mesh.TriangleIndices.Add(start + index);
        }
    }

    /// <summary>Creates actual model visuals that share the same mesh, material and mutable rotation.</summary>
    /// <param name="mesh">The frozen shared cube geometry.</param>
    /// <param name="material">The frozen shared diffuse/specular material.</param>
    /// <param name="count">The configured instance count.</param>
    /// <returns>The owned tower visual subtree.</returns>
    private ModelVisual3D CreateTowers(MeshGeometry3D mesh, Material material, int count)
    {
        const int Columns = 8;
        const int HeightCycle = 5;
        const double BaseHeight = 0.4;
        const double HeightIncrement = 0.2;
        const double Footprint = 0.33;
        const double HorizontalCenter = 3.5;
        const double VerticalCenter = 3;
        const double CellPitch = 0.9;
        const double HeightOrigin = 1.5;
        var towers = new ModelVisual3D();
        for (var index = 0; index < count; index++)
        {
            var column = index % Columns;
            var row = index / Columns;
            var height = BaseHeight + ((index % HeightCycle) * HeightIncrement);
            var transform = new Transform3DGroup();
            transform.Children.Add(new ScaleTransform3D(Footprint, height, Footprint));
            transform.Children.Add(new RotateTransform3D(_rotation));
            transform.Children.Add(new TranslateTransform3D((column - HorizontalCenter) * CellPitch, height - HeightOrigin, (row - VerticalCenter) * CellPitch));
            towers.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(mesh, material) { Transform = transform } });
        }

        return towers;
    }

    /// <summary>Switches between the actual perspective and orthographic cameras.</summary>
    private void ToggleProjection() => SelectCamera(!_orthographic);

    /// <summary>Changes the arranged scene column width without replacing its resources.</summary>
    private void ToggleViewportLayout()
    {
        const int ExpandedColumnWeight = 2;
        var first = _sceneLayout.ColumnDefinitions[0];
        first.Width = new GridLength(first.Width.Value > 1 ? 1 : ExpandedColumnWeight, GridUnitType.Star);
    }
}
