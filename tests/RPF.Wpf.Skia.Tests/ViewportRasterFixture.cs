// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Creates original public viewport geometry for genuine renderer lifetime fixtures.</summary>
internal static class ViewportRasterFixture
{
    /// <summary>Defines the small copied-image fixture dimension.</summary>
    internal const int Dimension = 8;

    /// <summary>Defines last vertex for the retained viewport.</summary>
    private const int LastVertex = 2;

    /// <summary>Defines camera distance for the retained viewport.</summary>
    private const double CameraDistance = 2;

    /// <summary>Defines camera width for the retained viewport.</summary>
    private const double CameraWidth = 2;

    /// <summary>Defines near distance for the retained viewport.</summary>
    private const double NearDistance = 0.1;

    /// <summary>Defines far distance for the retained viewport.</summary>
    private const double FarDistance = 10;

    /// <summary>Defines half extent for the retained viewport.</summary>
    private const double HalfExtent = 0.7;

    /// <summary>Creates a real owner-thread viewport visual.</summary>
    /// <returns>The public three-dimensional visual.</returns>
    internal static Viewport3DVisual Visual()
    {
        var visual = new Viewport3DVisual
        {
            Viewport = new(0, 0, Dimension, Dimension),
            Camera = new OrthographicCamera
            {
                Position = new(0, 0, CameraDistance), LookDirection = new(0, 0, -1), UpDirection = new(0, 1, 0),
                Width = CameraWidth, NearPlaneDistance = NearDistance, FarPlaneDistance = FarDistance,
            },
        };
        var mesh = new MeshGeometry3D
        {
            Positions = [new(-HalfExtent, -HalfExtent, 0), new(HalfExtent, -HalfExtent, 0), new(0, HalfExtent, 0)],
            Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)], TriangleIndices = [0, 1, LastVertex],
        };
        var material = new EmissiveMaterial { Brush = new SolidColorBrush(Colors.Red) };
        var model = new GeometryModel3D { Geometry = mesh, Material = material };
        visual.Children.Add(new ModelVisual3D { Content = model });
        return visual;
    }

    /// <summary>Returns a source via the actual retained drawing contract.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>The neutral source.</returns>
    internal static ViewportSceneSource Source(Viewport3DVisual visual)
    {
        using var drawing = new DrawingRecorder();
        visual.RenderDrawing(drawing);
        return ((ViewportDrawCommand)drawing.Commands[0]).Source;
    }

    /// <summary>Creates a normal ancestor wrapper around an actual framework viewport control.</summary>
    /// <returns>The root ancestor.</returns>
    internal static Controls.Border Ancestor()
    {
        var visual = Visual();
        var control = new Controls.Viewport3D { Camera = visual.Camera };
        control.Children.Add(new ModelVisual3D { Content = ((ModelVisual3D)visual.Children[0]).Content });
        var ancestor = new Controls.Border { Child = control };
        ancestor.Measure(new(Dimension, Dimension));
        ancestor.Arrange(new(0, 0, Dimension, Dimension));
        return ancestor;
    }
}
