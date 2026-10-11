// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Tests;

/// <summary>Compares ordered material layers under varying vertex illumination with native WPF.</summary>
public sealed class MaterialLayerGradientTests
{
    /// <summary>Checks a repeated specular layer where its interpolated response saturates.</summary>
    /// <param name="x">The horizontal sample position.</param>
    /// <param name="expected">The native WPF grayscale value.</param>
    /// <returns>A task that completes after the assertion.</returns>
    [Test]
    [Arguments(60, 255)]
    [Arguments(80, 255)]
    [Arguments(100, 255)]
    [Arguments(120, 245)]
    [Arguments(140, 191)]
    public async Task RepeatedSpecularLayersMatchWpfGradient(int x, int expected)
    {
        const int size = 200;
        const int row = 100;
        const int bytesPerPixel = 4;
        const int redOffset = 2;
        const int tolerance = 3;
        const int secondVertex = 2;
        const int lastVertex = 3;
        const int cameraDistance = 3;
        const int cameraWidth = 4;
        const byte diffuseChannel = 64;
        const byte specularChannel = 192;
        const double angledX = 0.8660254;
        const double angledZ = 0.5;
        var diffuse = new SolidColorBrush(Color.FromRgb(diffuseChannel, diffuseChannel, diffuseChannel));
        var specular = new SolidColorBrush(Color.FromRgb(specularChannel, specularChannel, specularChannel));
        var materials = new MaterialGroup();
        materials.Children.Add(new DiffuseMaterial(diffuse));
        materials.Children.Add(new SpecularMaterial(specular, 1));
        materials.Children.Add(new SpecularMaterial(specular, 1));
        var mesh = new MeshGeometry3D
        {
            Positions = [new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0)],
            TriangleIndices = [0, 1, secondVertex, 0, secondVertex, lastVertex],
            Normals = [new(0, 0, 1), new(angledX, 0, angledZ), new(angledX, 0, angledZ), new(0, 0, 1)],
        };
        var viewport = new Viewport3DVisual
        {
            Viewport = new(0, 0, size, size),
            Camera = new OrthographicCamera(new(0, 0, cameraDistance), new(0, 0, -1), new(0, 1, 0), cameraWidth),
        };
        viewport.Children.Add(new ModelVisual3D { Content = new DirectionalLight(Colors.White, new(0, 0, -1)) });
        viewport.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(mesh, materials) });
        await using var provider = new SoftwareViewportProvider();
        using var frame = TestViewport.Frame(provider, TestViewport.Source(viewport));
        var actual = Marshal.ReadByte(frame.PixelAddress, (row * frame.RowBytes) + (x * bytesPerPixel) + redOffset);
        await Assert.That((int)actual).IsBetween(Math.Max(0, expected - tolerance), Math.Min(byte.MaxValue, expected + tolerance));
    }
}
