// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;
using RPF.Viewport;
using static RPF.Wpf.Skia.Tests.SoftwareViewportFrames;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies point and spot light attenuation and the diffuse material colors through a rendered viewport.</summary>
/// <remarks>
/// The expected channels follow the lighting terms of WPF: the diffuse response times the normal dot product,
/// over constant plus linear times distance plus quadratic times squared distance.
/// </remarks>
public sealed class Viewport3DLightingRenderingTests
{
    /// <summary>The side of the square viewport in pixels.</summary>
    private const int Side = 64;

    /// <summary>The pixel in the middle of the viewport.</summary>
    private const int Middle = 32;

    /// <summary>The camera distance from the surface.</summary>
    private const double CameraDistance = 2;

    /// <summary>The width of the orthographic view.</summary>
    private const double CameraWidth = 2;

    /// <summary>The near plane distance of the camera.</summary>
    private const double NearPlane = 0.1;

    /// <summary>The far plane distance of the camera.</summary>
    private const double FarPlane = 10;

    /// <summary>The index of the third vertex of a triangle.</summary>
    private const int ThirdVertex = 2;

    /// <summary>The index of the fourth vertex of the quad.</summary>
    private const int FourthVertex = 3;

    /// <summary>The half extent of the large surface.</summary>
    private const double LargeHalfExtent = 1;

    /// <summary>The half extent of the small surface, which stays inside the cones of the spot light.</summary>
    private const double SmallHalfExtent = 0.5;

    /// <summary>The channel of a surface that a point light reaches at the corners at distance root six, without attenuation: the cosine 2 over root six.</summary>
    private const int Unattenuated = 208;

    /// <summary>The channel when the linear attenuation of one divides the response by one plus root six.</summary>
    private const int LinearlyAttenuated = 60;

    /// <summary>The channel when the quadratic attenuation of one divides the response by six.</summary>
    private const int QuadraticallyAttenuated = 35;

    /// <summary>The channel of the spot light between the inner and the outer cone.</summary>
    private const int InsideTheFalloff = 155;

    /// <summary>The channel of the spot light inside the inner cone.</summary>
    private const int InsideTheInnerCone = 240;

    /// <summary>The range that is shorter than the distance to the corners.</summary>
    private const double ShortRange = 2;

    /// <summary>The inner cone angle of the spot light in degrees.</summary>
    private const double InnerCone = 20;

    /// <summary>The outer cone angle of the spot light in degrees.</summary>
    private const double OuterCone = 60;

    /// <summary>The narrow inner cone angle in degrees.</summary>
    private const double NarrowInnerCone = 70;

    /// <summary>The narrow outer cone angle in degrees.</summary>
    private const double NarrowOuterCone = 90;

    /// <summary>The attenuation of a point light changes the response with the distance.</summary>
    /// <param name="constant">The constant attenuation.</param>
    /// <param name="linear">The linear attenuation.</param>
    /// <param name="quadratic">The quadratic attenuation.</param>
    /// <param name="expected">The expected channel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1.0, 0.0, 0.0, Unattenuated)]
    [Arguments(1.0, 1.0, 0.0, LinearlyAttenuated)]
    [Arguments(0.0, 0.0, 1.0, QuadraticallyAttenuated)]
    public async Task PointLightAttenuationScalesTheResponse(double constant, double linear, double quadratic, int expected)
    {
        var light = new PointLight(Colors.White, new(0, 0, CameraDistance))
        {
            ConstantAttenuation = constant,
            LinearAttenuation = linear,
            QuadraticAttenuation = quadratic,
        };
        var viewport = CreateViewport(light, LargeHalfExtent, new DiffuseMaterial(Brushes.White));
        await using var provider = new SoftwareViewportProvider();
        using var frame = Frame(provider, ViewportRasterFixture.Source(viewport));

        AssertChannels(Pixel(frame, Middle, Middle), expected, expected, expected, Full);
        await Assert.That(frame.PixelWidth).IsEqualTo(Side);
    }

    /// <summary>A point light does not reach a surface that lies beyond its range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointLightDoesNotReachBeyondItsRange()
    {
        var light = new PointLight(Colors.White, new(0, 0, CameraDistance)) { Range = ShortRange };
        var viewport = CreateViewport(light, LargeHalfExtent, new DiffuseMaterial(Brushes.White));
        await using var provider = new SoftwareViewportProvider();
        using var frame = Frame(provider, ViewportRasterFixture.Source(viewport));

        AssertChannels(Pixel(frame, Middle, Middle), 0, 0, 0, Full);
        await Assert.That(frame.PixelHeight).IsEqualTo(Side);
    }

    /// <summary>A spot light falls off linearly in the cosine between its inner and outer cone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpotLightFallsOffBetweenTheCones()
    {
        var light = new SpotLight(Colors.White, new(0, 0, CameraDistance), new(0, 0, -1), OuterCone, InnerCone);
        var viewport = CreateViewport(light, SmallHalfExtent, new DiffuseMaterial(Brushes.White));
        await using var provider = new SoftwareViewportProvider();
        using var frame = Frame(provider, ViewportRasterFixture.Source(viewport));

        AssertChannels(Pixel(frame, Middle, Middle), InsideTheFalloff, InsideTheFalloff, InsideTheFalloff, Full);
        await Assert.That(frame.PixelWidth).IsEqualTo(Side);
    }

    /// <summary>A spot light lights a surface inside its inner cone without falloff.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpotLightInsideTheInnerConeHasNoFalloff()
    {
        var light = new SpotLight(Colors.White, new(0, 0, CameraDistance), new(0, 0, -1), NarrowOuterCone, NarrowInnerCone);
        var viewport = CreateViewport(light, SmallHalfExtent, new DiffuseMaterial(Brushes.White));
        await using var provider = new SoftwareViewportProvider();
        using var frame = Frame(provider, ViewportRasterFixture.Source(viewport));

        AssertChannels(Pixel(frame, Middle, Middle), InsideTheInnerCone, InsideTheInnerCone, InsideTheInnerCone, Full);
        await Assert.That(frame.PixelHeight).IsEqualTo(Side);
    }

    /// <summary>The ambient color of a diffuse material filters ambient light, and its color filters other light.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AmbientColorFiltersAmbientLightAndColorFiltersDiffuseLight()
    {
        var material = new DiffuseMaterial(Brushes.White) { AmbientColor = Colors.Red, Color = Colors.Lime };
        var ambient = CreateViewport(new AmbientLight(Colors.White), LargeHalfExtent, material);
        var directional = CreateViewport(new DirectionalLight(Colors.White, new(0, 0, -1)), LargeHalfExtent, material);
        await using var provider = new SoftwareViewportProvider();
        using var ambientFrame = Frame(provider, ViewportRasterFixture.Source(ambient));
        using var directionalFrame = Frame(provider, ViewportRasterFixture.Source(directional));

        AssertChannels(Pixel(ambientFrame, Middle, Middle), Full, 0, 0, Full);
        AssertChannels(Pixel(directionalFrame, Middle, Middle), 0, Full, 0, Full);
        await Assert.That(ambientFrame.PixelWidth).IsEqualTo(Side);
    }

    /// <summary>Creates a viewport that shows a square surface lit by one light.</summary>
    /// <param name="light">The light.</param>
    /// <param name="halfExtent">The half extent of the surface.</param>
    /// <param name="material">The material of the surface.</param>
    /// <returns>The viewport visual.</returns>
    private static Viewport3DVisual CreateViewport(Light light, double halfExtent, Material material)
    {
        var mesh = new MeshGeometry3D
        {
            Positions = [new(-halfExtent, -halfExtent, 0), new(halfExtent, -halfExtent, 0), new(halfExtent, halfExtent, 0), new(-halfExtent, halfExtent, 0)],
            Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)],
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
        viewport.Children.Add(new ModelVisual3D { Content = light });
        viewport.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(mesh, material) });
        return viewport;
    }
}
