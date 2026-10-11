// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;
using RPF.Viewport;
using static RPF.Wpf.Skia.Tests.SoftwareViewportFrames;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies that the pixels of a hosted visual are drawn on the surface by the software viewport renderer.</summary>
[NotInParallel]
public sealed class Viewport2DVisual3DRenderingTests
{
    /// <summary>The side of the square viewport in pixels.</summary>
    private const int Side = 64;

    /// <summary>The side of the hosted drawing in device independent pixels.</summary>
    private const double ContentSide = 64;

    /// <summary>The alpha of a half transparent pixel.</summary>
    private const byte HalfAlpha = 128;

    /// <summary>Half the side of the hosted drawing.</summary>
    private const double HalfSide = 32;

    /// <summary>The camera distance from the surface.</summary>
    private const double CameraDistance = 2;

    /// <summary>The width of the orthographic view that exactly covers the unit square of the surface.</summary>
    private const double CameraWidth = 2;

    /// <summary>The index of the third vertex of a triangle.</summary>
    private const int ThirdVertex = 2;

    /// <summary>The index of the fourth vertex of the quad.</summary>
    private const int FourthVertex = 3;

    /// <summary>A column well inside the left half.</summary>
    private const int LeftColumn = 16;

    /// <summary>A column well inside the right half.</summary>
    private const int RightColumn = 48;

    /// <summary>A row well inside the upper half.</summary>
    private const int UpperRow = 16;

    /// <summary>A row well inside the lower half.</summary>
    private const int LowerRow = 48;

    /// <summary>The near plane distance of the camera.</summary>
    private const double NearPlane = 0.1;

    /// <summary>The far plane distance of the camera.</summary>
    private const double FarPlane = 10;

    /// <summary>The rasterizer that was registered before the test.</summary>
    private IVisualRasterizer? _previous;

    /// <summary>Installs the Skia rasterizer that renders the hosted visual.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = ImageServices.VisualRasterizer;
        ImageServices.VisualRasterizer = new SkiaVisualRasterizer();
    }

    /// <summary>Restores the rasterizer of the process.</summary>
    [After(Test)]
    public void AfterTest() => ImageServices.VisualRasterizer = _previous;

    /// <summary>The four quadrants of the hosted drawing appear in the same place on a surface that faces the camera.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedDrawingAppearsOnTheSurfaceWithTheTextureOrientation()
    {
        var viewport = CreateViewport(new DiffuseMaterial(Brushes.White), true);
        await using var provider = new SoftwareViewportProvider();
        using var frame = Frame(provider, ViewportRasterFixture.Source(viewport));

        AssertChannels(Pixel(frame, LeftColumn, UpperRow), Full, 0, 0, Full);
        AssertChannels(Pixel(frame, RightColumn, UpperRow), 0, 0, Full, Full);
        AssertChannels(Pixel(frame, LeftColumn, LowerRow), 0, Full, 0, Full);
        AssertChannels(Pixel(frame, RightColumn, LowerRow), Full, Full, Full, Full);
        await Assert.That(frame.PixelWidth).IsEqualTo(Side);
    }

    /// <summary>Changing the hosted drawing draws the new content on the next frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangedHostedDrawingIsDrawnOnTheNextFrame()
    {
        var viewport = CreateViewport(new DiffuseMaterial(Brushes.White), true);
        var surface = (Viewport2DVisual3D)viewport.Children[1];
        await using var provider = new SoftwareViewportProvider();
        var source = ViewportRasterFixture.Source(viewport);
        using var first = Frame(provider, source);
        var before = Pixel(first, LeftColumn, UpperRow);

        var replacement = new DrawingVisual();
        using (var context = replacement.RenderOpen())
        {
            context.DrawRectangle(Brushes.Lime, null, new(0, 0, ContentSide, ContentSide));
        }

        surface.Visual = replacement;
        using var second = Frame(provider, source, first.Sequence);
        var after = Pixel(second, LeftColumn, UpperRow);

        AssertChannels(before, Full, 0, 0, Full);
        AssertChannels(after, 0, Full, 0, Full);
        await Assert.That(second.Sequence).IsNotEqualTo(first.Sequence);
    }

    /// <summary>A pixel of the hosted drawing that is half transparent blends over the frame, which is clear, and leaves the depth open.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HalfTransparentPixelsBlendOverTheClearFrame()
    {
        var viewport = CreateViewport(new DiffuseMaterial(Brushes.White), true);
        var surface = (Viewport2DVisual3D)viewport.Children[1];
        var replacement = new DrawingVisual();
        using (var context = replacement.RenderOpen())
        {
            context.DrawRectangle(new SolidColorBrush(Color.FromArgb(HalfAlpha, Full, 0, 0)), null, new(0, 0, ContentSide, ContentSide));
        }

        surface.Visual = replacement;
        await using var provider = new SoftwareViewportProvider();
        using var frame = Frame(provider, ViewportRasterFixture.Source(viewport));

        AssertChannels(Pixel(frame, LeftColumn, UpperRow), HalfAlpha, 0, 0, HalfAlpha);
        await Assert.That(frame.PixelWidth).IsEqualTo(Side);
    }

    /// <summary>Without the host marker the brush of the material is painted and the hosted drawing is not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaterialWithoutTheHostMarkerKeepsItsBrush()
    {
        var viewport = CreateViewport(new DiffuseMaterial(Brushes.Blue), false);
        await using var provider = new SoftwareViewportProvider();
        using var frame = Frame(provider, ViewportRasterFixture.Source(viewport));

        AssertChannels(Pixel(frame, LeftColumn, UpperRow), 0, 0, Full, Full);
        AssertChannels(Pixel(frame, RightColumn, LowerRow), 0, 0, Full, Full);
        await Assert.That(frame.PixelHeight).IsEqualTo(Side);
    }

    /// <summary>Creates a viewport with an ambient light and a surface that hosts a drawing in four colored quadrants.</summary>
    /// <param name="material">The material of the surface.</param>
    /// <param name="host">Whether the material is marked as the visual host.</param>
    /// <returns>The viewport visual.</returns>
    private static Viewport3DVisual CreateViewport(Material material, bool host)
    {
        Viewport2DVisual3D.SetIsVisualHostMaterial(material, host);
        var drawing = new DrawingVisual();
        using (var context = drawing.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(0, 0, HalfSide, HalfSide));
            context.DrawRectangle(Brushes.Blue, null, new(HalfSide, 0, HalfSide, HalfSide));
            context.DrawRectangle(Brushes.Lime, null, new(0, HalfSide, HalfSide, HalfSide));
            context.DrawRectangle(Brushes.White, null, new(HalfSide, HalfSide, HalfSide, HalfSide));
        }

        var mesh = new MeshGeometry3D
        {
            Positions = [new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0)],
            Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)],
            TextureCoordinates = [new(0, 1), new(1, 1), new(1, 0), new(0, 0)],
            TriangleIndices = [0, 1, ThirdVertex, 0, ThirdVertex, FourthVertex],
        };
        var viewport = new Viewport3DVisual
        {
            Viewport = new(0, 0, Side, Side),
            Camera = new OrthographicCamera
            {
                Position = new(0, 0, CameraDistance), LookDirection = new(0, 0, -1), UpDirection = new(0, 1, 0),
                Width = CameraWidth, NearPlaneDistance = NearPlane, FarPlaneDistance = FarPlane,
            },
        };
        viewport.Children.Add(new ModelVisual3D { Content = new AmbientLight(Colors.White) });
        viewport.Children.Add(new Viewport2DVisual3D { Geometry = mesh, Material = material, Visual = drawing });
        return viewport;
    }
}
