// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Builds viewports with input elements of three dimensions, arranged in a row with two buttons, for the focus and navigation tests.</summary>
internal static class UIElement3DSceneFixtures
{
    /// <summary>The width and height of a viewport in device independent pixels.</summary>
    internal const double ViewportSize = 200;

    /// <summary>The world distance between the centers of neighboring elements.</summary>
    internal const double Step = 0.6;

    /// <summary>The surface of a layout the row is arranged in.</summary>
    private const double Surface = 600;

    /// <summary>The camera distance from the plane of the elements.</summary>
    private const double CameraDistance = 2;

    /// <summary>The width of the orthographic view that spans two world units.</summary>
    private const double CameraWidth = 2;

    /// <summary>The near plane distance of the camera.</summary>
    private const double NearPlane = 0.1;

    /// <summary>The far plane distance of the camera.</summary>
    private const double FarPlane = 10;

    /// <summary>Half the side of the square that an element shows.</summary>
    private const double HalfExtent = 0.15;

    /// <summary>The index of the third vertex of a quad.</summary>
    private const int ThirdVertex = 2;

    /// <summary>The index of the fourth vertex of a quad.</summary>
    private const int FourthVertex = 3;

    /// <summary>The width of a button.</summary>
    private const double ButtonSize = 40;

    /// <summary>Creates an element that shows a small square at a place of the plane.</summary>
    /// <param name="column">The column of the place, in steps from the middle.</param>
    /// <param name="row">The row of the place, in steps from the middle; positive is up.</param>
    /// <param name="focusable">Whether the element takes keyboard focus.</param>
    /// <returns>The element.</returns>
    internal static ModelUIElement3D CreateElement(double column, double row, bool focusable = true)
    {
        var centerX = column * Step;
        var centerY = row * Step;
        var mesh = new MeshGeometry3D
        {
            Positions = Quad(centerX, centerY),
            Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)],
            TriangleIndices = [0, 1, ThirdVertex, 0, ThirdVertex, FourthVertex],
        };
        return new() { Focusable = focusable, Model = new GeometryModel3D { Geometry = mesh, Material = new DiffuseMaterial(Brushes.Red) } };
    }

    /// <summary>Creates a surface that hosts a visual on a small square at a place of the plane.</summary>
    /// <param name="content">The visual to host.</param>
    /// <param name="column">The column of the place, in steps from the middle.</param>
    /// <param name="row">The row of the place, in steps from the middle; positive is up.</param>
    /// <returns>The surface.</returns>
    internal static Viewport2DVisual3D CreateSurface(Visual content, double column, double row)
    {
        var centerX = column * Step;
        var centerY = row * Step;
        var material = new DiffuseMaterial(Brushes.White);
        Viewport2DVisual3D.SetIsVisualHostMaterial(material, true);
        return new()
        {
            Geometry = new MeshGeometry3D
            {
                Positions = Quad(centerX, centerY),
                Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)],
                TextureCoordinates = [new(0, 1), new(1, 1), new(1, 0), new(0, 0)],
                TriangleIndices = [0, 1, ThirdVertex, 0, ThirdVertex, FourthVertex],
            },
            Material = material,
            Visual = content,
        };
    }

    /// <summary>Creates a viewport that looks at the plane of the elements.</summary>
    /// <param name="children">The three-dimensional visuals of the viewport.</param>
    /// <returns>The viewport.</returns>
    internal static Viewport3D CreateViewport(params Visual3D[] children)
    {
        var viewport = new Viewport3D
        {
            Width = ViewportSize,
            Height = ViewportSize,
            Camera = new OrthographicCamera
            {
                Position = new(0, 0, CameraDistance), LookDirection = new(0, 0, -1), UpDirection = new(0, 1, 0), Width = CameraWidth, NearPlaneDistance = NearPlane, FarPlaneDistance = FarPlane,
            },
        };
        viewport.Children.Add(new ModelVisual3D { Content = new AmbientLight(Colors.White) });
        for (var index = 0; index < children.Length; index++)
        {
            viewport.Children.Add(children[index]);
        }

        return viewport;
    }

    /// <summary>Creates a row of a button, a viewport and a button, arranged.</summary>
    /// <param name="children">The three-dimensional visuals of the viewport.</param>
    /// <returns>The row, the buttons and the viewport.</returns>
    internal static (StackPanel Row, Button Before, Viewport3D Viewport, Button After) CreateRow(params Visual3D[] children)
    {
        var before = new Button { Width = ButtonSize, Height = ButtonSize };
        var after = new Button { Width = ButtonSize, Height = ButtonSize };
        var viewport = CreateViewport(children);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        _ = row.Children.Add(before);
        _ = row.Children.Add(viewport);
        _ = row.Children.Add(after);
        row.Measure(new(Surface, Surface));
        row.Arrange(new(0, 0, Surface, Surface));
        return (row, before, viewport, after);
    }

    /// <summary>Gets the corners of a small square of the plane, counter-clockwise from the lower left.</summary>
    /// <param name="centerX">The horizontal center.</param>
    /// <param name="centerY">The vertical center.</param>
    /// <returns>The four corners.</returns>
    private static Point3DCollection Quad(double centerX, double centerY) =>
    [
        new(centerX - HalfExtent, centerY - HalfExtent, 0),
        new(centerX + HalfExtent, centerY - HalfExtent, 0),
        new(centerX + HalfExtent, centerY + HalfExtent, 0),
        new(centerX - HalfExtent, centerY + HalfExtent, 0),
    ];
}
