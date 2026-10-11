// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Tests;

/// <summary>Compares additive material composition and depth with native WPF.</summary>
public sealed class MaterialAdditiveCompositingTests
{
    /// <summary>Checks two overlapping materials in both scene submission orders.</summary>
    /// <param name="front">The front material kind.</param>
    /// <param name="back">The back material kind, or zero when absent.</param>
    /// <param name="reverse">Whether to submit the front model first.</param>
    /// <param name="red">The expected red component.</param>
    /// <param name="blue">The expected blue component.</param>
    /// <param name="alpha">The expected alpha component.</param>
    /// <returns>A task that completes after the assertions.</returns>
    [Test]
    [Arguments(1, 0, false, 127, 0, 0)]
    [Arguments(2, 0, false, 0, 127, 254)]
    [Arguments(1, 2, false, 127, 127, 254)]
    [Arguments(1, 2, true, 0, 127, 254)]
    [Arguments(2, 1, false, 0, 127, 254)]
    [Arguments(2, 1, true, 0, 127, 254)]
    [Arguments(1, 1, false, 254, 0, 0)]
    [Arguments(1, 1, true, 254, 0, 0)]
    [Arguments(3, 0, false, 124, 0, 0)]
    [Arguments(3, 2, false, 124, 127, 254)]
    [Arguments(3, 2, true, 0, 127, 254)]
    [Arguments(2, 3, false, 0, 127, 254)]
    [Arguments(2, 3, true, 0, 127, 254)]
    [Arguments(3, 1, false, 251, 0, 0)]
    [Arguments(3, 1, true, 251, 0, 0)]
    [Arguments(1, 3, false, 252, 0, 0)]
    [Arguments(1, 3, true, 252, 0, 0)]
    [Arguments(4, 2, false, 127, 127, 254)]
    [Arguments(4, 2, true, 127, 127, 254)]
    [Arguments(2, 4, false, 0, 127, 254)]
    [Arguments(2, 4, true, 0, 127, 254)]
    [Arguments(4, 1, false, 127, 127, 254)]
    [Arguments(4, 1, true, 127, 127, 254)]
    [Arguments(1, 4, false, 254, 127, 254)]
    [Arguments(1, 4, true, 127, 127, 254)]
    public async Task EmissiveAndDiffuseDepthMatchesWpf(int front, int back, bool reverse, int red, int blue, int alpha)
    {
        const int center = 100;
        const int bytesPerPixel = 4;
        const int greenOffset = 1;
        const int redOffset = 2;
        const int alphaOffset = 3;
        const int tolerance = 3;
        var mesh = CreateMesh();
        var viewport = CreateViewport();
        var near = CreateModel(front, mesh, 0);
        var far = back == 0 ? null : CreateModel(back, mesh, -1);
        AddModels(viewport, near, far, reverse);
        await using var provider = new SoftwareViewportProvider();
        using var frame = TestViewport.Frame(provider, TestViewport.Source(viewport));
        var offset = (center * frame.RowBytes) + (center * bytesPerPixel);
        var actualRed = Marshal.ReadByte(frame.PixelAddress, offset + redOffset);
        var actualBlue = Marshal.ReadByte(frame.PixelAddress, offset);
        var actualGreen = Marshal.ReadByte(frame.PixelAddress, offset + greenOffset);
        var actualAlpha = Marshal.ReadByte(frame.PixelAddress, offset + alphaOffset);
        await Assert.That((int)actualRed).IsBetween(Math.Max(0, red - tolerance), Math.Min(byte.MaxValue, red + tolerance));
        await Assert.That((int)actualBlue).IsBetween(Math.Max(0, blue - tolerance), Math.Min(byte.MaxValue, blue + tolerance));
        await Assert.That((int)actualGreen).IsEqualTo(0);
        await Assert.That((int)actualAlpha).IsBetween(Math.Max(0, alpha - tolerance), Math.Min(byte.MaxValue, alpha + tolerance));
    }

    /// <summary>Reordering retained visuals changes additive composition on the next frame.</summary>
    /// <returns>A task that completes after the assertions.</returns>
    [Test]
    public async Task ReorderedVisualsUseCurrentSceneOrder()
    {
        const int additiveKind = 1;
        const int diffuseKind = 2;
        const int frontIndex = 1;
        const int expectedColor = 127;
        const int tolerance = 3;
        var mesh = CreateMesh();
        var viewport = CreateViewport();
        var near = CreateModel(additiveKind, mesh, 0);
        var far = CreateModel(diffuseKind, mesh, -1);
        viewport.Children.Add(far);
        viewport.Children.Add(near);
        var source = TestViewport.Source(viewport);
        var initialInstances = source.Prepare(1, 1)!.Instances.ToArray();
        await using var provider = new SoftwareViewportProvider();
        using var first = TestViewport.Frame(provider, source);
        var initial = ReadRed(first);
        _ = viewport.Children.Remove(near);
        viewport.Children.Insert(frontIndex, near);
        var reorderedInstances = source.Prepare(1, 1)!.Instances.ToArray();
        using var reordered = TestViewport.Frame(provider, source, first.Sequence);
        var afterReorder = ReadRed(reordered);
        _ = viewport.Children.Remove(near);
        viewport.Children.Add(near);
        using var restored = TestViewport.Frame(provider, source, reordered.Sequence);
        var afterRestore = ReadRed(restored);

        await Assert.That((int)initial).IsBetween(expectedColor - tolerance, expectedColor + tolerance);
        await Assert.That((int)afterReorder).IsLessThanOrEqualTo(tolerance);
        await Assert.That((int)afterRestore).IsBetween(expectedColor - tolerance, expectedColor + tolerance);
        await Assert.That(reorderedInstances[1]).IsEqualTo(initialInstances[0]);
    }

    /// <summary>Reads the center red channel from a frame.</summary>
    /// <param name="frame">The viewport frame.</param>
    /// <returns>The red channel.</returns>
    private static byte ReadRed(IViewportFrameLease frame)
    {
        const int center = 100;
        const int bytesPerPixel = 4;
        const int redOffset = 2;
        return Marshal.ReadByte(frame.PixelAddress, (center * frame.RowBytes) + (center * bytesPerPixel) + redOffset);
    }

    /// <summary>Appends models in the requested scene submission order.</summary>
    /// <param name="viewport">The viewport.</param>
    /// <param name="near">The front model.</param>
    /// <param name="far">The optional back model.</param>
    /// <param name="reverse">Whether to add the front model first.</param>
    private static void AddModels(Viewport3DVisual viewport, ModelVisual3D near, ModelVisual3D? far, bool reverse)
    {
        if (reverse)
        {
            viewport.Children.Add(near);
        }

        if (far is not null)
        {
            viewport.Children.Add(far);
        }

        if (reverse)
        {
            return;
        }

        viewport.Children.Add(near);
    }

    /// <summary>Creates the shared square mesh.</summary>
    /// <returns>The mesh.</returns>
    private static MeshGeometry3D CreateMesh()
    {
        const int secondVertex = 2;
        const int lastVertex = 3;
        return new()
        {
            Positions = [new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0)],
            TriangleIndices = [0, 1, secondVertex, 0, secondVertex, lastVertex],
            Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)],
        };
    }

    /// <summary>Creates an orthographic view with white frontal light.</summary>
    /// <returns>The viewport.</returns>
    private static Viewport3DVisual CreateViewport()
    {
        const int size = 200;
        const int cameraDistance = 3;
        const int cameraWidth = 4;
        var viewport = new Viewport3DVisual
        {
            Viewport = new(0, 0, size, size),
            Camera = new OrthographicCamera(new(0, 0, cameraDistance), new(0, 0, -1), new(0, 1, 0), cameraWidth),
        };
        viewport.Children.Add(new ModelVisual3D { Content = new DirectionalLight(Colors.White, new(0, 0, -1)) });
        return viewport;
    }

    /// <summary>Creates one translated square with the requested material.</summary>
    /// <param name="kind">One for emissive, two for diffuse, three for specular, or four for mixed.</param>
    /// <param name="mesh">The shared mesh.</param>
    /// <param name="depth">The Z displacement.</param>
    /// <returns>The model visual.</returns>
    private static ModelVisual3D CreateModel(int kind, MeshGeometry3D mesh, double depth)
    {
        const byte channel = 128;
        const int specularKind = 3;
        const int mixedKind = 4;
        var red = new SolidColorBrush(Color.FromRgb(channel, 0, 0));
        var blue = new SolidColorBrush(Color.FromRgb(0, 0, channel));
        Material material;
        if (kind == mixedKind)
        {
            var group = new MaterialGroup();
            group.Children.Add(new DiffuseMaterial(blue));
            group.Children.Add(new EmissiveMaterial(red));
            material = group;
        }
        else
        {
            material = kind switch
            {
                1 => new EmissiveMaterial(red),
                specularKind => new SpecularMaterial(red, 1),
                _ => new DiffuseMaterial(blue),
            };
        }

        return new() { Content = new GeometryModel3D(mesh, material) { Transform = new TranslateTransform3D(0, 0, depth) } };
    }
}
