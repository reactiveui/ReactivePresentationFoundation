// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Media3D;
using RPF.Presentation;

namespace ViewportPerformanceProbe;

/// <summary>Owns one original small public scene on its actual dispatcher thread.</summary>
internal sealed class ProbeScene
{
    /// <summary>The bounded native image dimension.</summary>
    internal const int Dimension = 64;

    /// <summary>The finite camera distance.</summary>
    private const double CameraDistance = 2;

    /// <summary>Initializes a new instance of the <see cref="ProbeScene"/> class.</summary>
    /// <param name="mutableGeometry">Whether the positions-replacement workload requires writable mesh properties.</param>
    internal ProbeScene(bool mutableGeometry)
    {
        const int LastVertex = 2;
        const double NearPlane = 0.1;
        const double FarPlane = 10;
        Camera = new OrthographicCamera
        {
            Position = new(0, 0, CameraDistance), LookDirection = new(0, 0, -1), UpDirection = new(0, 1, 0),
            Width = CameraDistance, NearPlaneDistance = NearPlane, FarPlaneDistance = FarPlane,
        };
        Mesh = new MeshGeometry3D
        {
            Positions = Positions(0), Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)], TriangleIndices = [0, 1, LastVertex],
        };
        if (!mutableGeometry)
        {
            Mesh.Freeze();
        }

        var material = new EmissiveMaterial { Brush = new SolidColorBrush(Colors.Red) };
        material.Freeze();
        Transform = new();
        Visual = new Viewport3DVisual { Camera = Camera, Viewport = new(0, 0, Dimension, Dimension) };
        Visual.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(Mesh, material), Transform = Transform });
        Visual.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(Mesh, material), Transform = new TranslateTransform3D(0, 0, -1) });
        using var drawing = new DrawingRecorder();
        Visual.RenderDrawing(drawing);
        Source = ((ViewportDrawCommand)drawing.Commands[0]).Source;
    }

    /// <summary>Gets the real viewport owner.</summary>
    internal Viewport3DVisual Visual { get; }

    /// <summary>Gets the mutable camera used by camera-only operations.</summary>
    internal OrthographicCamera Camera { get; }

    /// <summary>Gets the shared mesh whose identity remains stable.</summary>
    internal MeshGeometry3D Mesh { get; }

    /// <summary>Gets the mutable transform of the front instance.</summary>
    internal TranslateTransform3D Transform { get; }

    /// <summary>Gets the source obtained through the actual retained drawing contract.</summary>
    internal ViewportSceneSource Source { get; }

    /// <summary>Mutates only the intended public scene value before a real provider acquisition.</summary>
    /// <param name="workload">The selected independent workload.</param>
    /// <param name="iteration">The deterministic mutation index.</param>
    internal void Update(ProbeWorkload workload, int iteration)
    {
        const double Shift = 0.1;
        const int AlternatingPeriod = 2;
        var offset = iteration % AlternatingPeriod == 0 ? Shift : -Shift;
        if (workload == ProbeWorkload.Camera)
        {
            Camera.Position = new(offset, 0, CameraDistance);
            return;
        }

        if (workload == ProbeWorkload.Transform)
        {
            Transform.OffsetX = offset;
            return;
        }

        if (workload == ProbeWorkload.GeometryBuffers)
        {
            Mesh.Positions = Positions(offset);
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(workload));
    }

    /// <summary>Creates one independent positions collection for a finite original triangle.</summary>
    /// <param name="offset">The small horizontal translation of the geometry.</param>
    /// <returns>The replacement positions buffer.</returns>
    private static Point3DCollection Positions(double offset)
    {
        const double HalfExtent = 0.7;
        return [new(-HalfExtent + offset, -HalfExtent, 0), new(HalfExtent + offset, -HalfExtent, 0), new(offset, HalfExtent, 0)];
    }
}
