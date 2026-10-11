// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Viewport.Software;

namespace RPF.Viewport.Tests;

/// <summary>Renders real scenes through the managed software renderer and checks pixels, revisions, limits and lifetimes.</summary>
public sealed class SoftwareRendererTests
{
    /// <summary>The centre pixel of the default viewport.</summary>
    private const int Center = ViewportFixture.Size / 2;

    /// <summary>The depth of the near triangle.</summary>
    private const float NearDepth = 0.2F;

    /// <summary>The depth of the far triangle.</summary>
    private const float FarDepth = 0.8F;

    /// <summary>The second revision.</summary>
    private const ulong Second = 2;

    /// <summary>The third revision.</summary>
    private const ulong Third = 3;

    /// <summary>The viewport size after a resize.</summary>
    private const uint SmallSize = 32;

    /// <summary>The centre pixel after the viewport shrinks.</summary>
    private const int SmallCenter = 16;

    /// <summary>The vertex and index count of the one-triangle test mesh.</summary>
    private const uint TriangleVertices = 3;

    /// <summary>The ordinary readback slot count.</summary>
    private const uint Slots = 2;

    /// <summary>The number of light kinds: ambient, directional, point, spot.</summary>
    private const uint LightKinds = 4;

    /// <summary>The column inside the triangle after the world transform places it.</summary>
    private const int PlacedColumn = 48;

    /// <summary>The row inside the triangle after the world transform places it.</summary>
    private const int PlacedRow = 24;

    /// <summary>The x scale of the placing transform.</summary>
    private const double PlacedScaleX = 0.25;

    /// <summary>The y scale of the placing transform.</summary>
    private const double PlacedScaleY = 0.5;

    /// <summary>The x translation of the placing transform.</summary>
    private const double PlacedOffsetX = 0.5;

    /// <summary>The y translation of the placing transform.</summary>
    private const double PlacedOffsetY = 0.25;

    /// <summary>The camera shift in the camera-only change.</summary>
    private const double CameraShift = 0.25;

    /// <summary>The column inside the triangle after the camera shift.</summary>
    private const int ShiftedColumn = 40;

    /// <summary>The lowest red value a fully lit pixel must reach.</summary>
    private const byte FullyLit = 250;

    /// <summary>The fully opaque alpha value.</summary>
    private const byte Opaque = 255;

    /// <summary>The smallest channel value the layered specular scene produces.</summary>
    private const byte LayeredMinimum = 134;

    /// <summary>The largest channel value the layered specular scene produces.</summary>
    private const byte LayeredMaximum = 138;

    /// <summary>The strength of each layer in the layered scene.</summary>
    private const float LayerStrength = 0.25F;

    /// <summary>The x stretch of the layered scene's world matrix.</summary>
    private const double Stretch = 2;

    /// <summary>The squared length of the stretched normal (0.5, 0, 1).</summary>
    private const float StretchedNormalSquared = 1.25F;

    /// <summary>The unstretched normal x component.</summary>
    private const float NormalComponent = 0.5F;

    /// <summary>The depth where the layered triangle sits before it is moved.</summary>
    private const double LayerDepth = 0.5;

    /// <summary>The depth range clip scale used by the layered projection.</summary>
    private const double ProjectionDepthScale = -0.25;

    /// <summary>The element index of the projection's third diagonal term.</summary>
    private const int ProjectionDepthIndex = 10;

    /// <summary>The depth behind the near plane.</summary>
    private const double BehindNear = -0.2;

    /// <summary>The depth beyond the far plane.</summary>
    private const double BeyondFar = 1.2;

    /// <summary>The overlay viewport width.</summary>
    private const uint OverlayWidth = 16;

    /// <summary>The overlay viewport height.</summary>
    private const uint OverlayHeight = 8;

    /// <summary>The overlay column that is sampled.</summary>
    private const int OverlayColumn = 8;

    /// <summary>The overlay row that is sampled.</summary>
    private const int OverlayRow = 4;

    /// <summary>The half alpha of the overlay clear colour.</summary>
    private const float HalfAlpha = 0.5F;

    /// <summary>The resident byte limit that fits the ordinary scene but not a large extra mesh.</summary>
    private const ulong TightBudget = 56 * 1024;

    /// <summary>The vertex count of the oversized mesh.</summary>
    private const int OversizedVertices = 1024;

    /// <summary>The device kind of a CPU renderer.</summary>
    private const uint CpuDevice = 4;

    /// <summary>The light cone angle of the inner spot cone, in degrees.</summary>
    private const float InnerCone = 30;

    /// <summary>The light cone angle of the outer spot cone, in degrees.</summary>
    private const float OuterCone = 90;

    /// <summary>The kind of the emissive material layer.</summary>
    private const uint EmissiveLayer = 2;

    /// <summary>The identity of the far object.</summary>
    private const ulong FarObject = 2;

    /// <summary>The distance of point and spot lights from the surface plane.</summary>
    private const float LightHeight = 2;

    /// <summary>Opaque red as blue, green, red, alpha.</summary>
    private static readonly byte[] RedPixel = [0, 0, 255, 255];

    /// <summary>Opaque blue as blue, green, red, alpha.</summary>
    private static readonly byte[] BluePixel = [255, 0, 0, 255];

    /// <summary>Opaque magenta as blue, green, red, alpha.</summary>
    private static readonly byte[] MagentaPixel = [255, 0, 255, 255];

    /// <summary>Additive red as blue, green, red, alpha.</summary>
    private static readonly byte[] AdditiveRedPixel = [0, 0, 255, 0];

    /// <summary>Additive blue as blue, green, red, alpha.</summary>
    private static readonly byte[] AdditiveBluePixel = [255, 0, 0, 0];

    /// <summary>Overlapping additive red and green as blue, green, red, alpha.</summary>
    private static readonly byte[] AdditiveYellowPixel = [0, 255, 255, 0];

    /// <summary>A transparent black pixel.</summary>
    private static readonly byte[] ClearPixel = [0, 0, 0, 0];

    /// <summary>The premultiplied pixel of a half-transparent blue clear colour after sRGB encoding.</summary>
    private static readonly byte[] HalfBluePixel = [128, 0, 0, 128];

    /// <summary>Gets opaque red as a colour record.</summary>
    private static NativeColor Red => ViewportFixture.Color(1, 0, 0, 1);

    /// <summary>Gets opaque green as a colour record.</summary>
    private static NativeColor Green => ViewportFixture.Color(0, 1, 0, 1);

    /// <summary>Gets opaque blue as a colour record.</summary>
    private static NativeColor BlueColor => ViewportFixture.Color(0, 0, 1, 1);

    /// <summary>A nearer triangle hides a farther one, revisions are enforced, and a lease survives resource release and resize.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DepthOrderRevisionsAndRetirement()
    {
        using var f = new ViewportFixture(Slots + 1, ViewportFixture.DefaultBudget);
        var near = f.Mesh(NearDepth);
        var far = f.Mesh(FarDepth);
        var red = f.Emissive(Red);
        var green = f.Emissive(Green);
        f.Scene(ViewportFixture.Instance(1, near, red, 0), ViewportFixture.Instance(FarObject, far, green, 0));
        var first = f.Render();
        var image = f.Image(first);
        var centerPixel = ViewportFixture.Pixel(image, Center, Center);
        var cornerPixel = ViewportFixture.Pixel(image, 0, 0);

        var bad = new NativeMesh
        {
            Header = NativeAbi.Header<NativeMesh>(),
            Handle = near,
            Revision = Second,
            VertexCount = TriangleVertices,
            IndexCount = TriangleVertices,
            VertexStride = NativeAbi.VertexBytes,
        };
        var invalidStatus = f.Api.UploadMesh(f.Context, ref bad, out var unchanged);
        bad.Revision = 1;
        var staleStatus = f.Api.UploadMesh(f.Context, ref bad, out _);
        var inUse = f.Api.ReleaseResource(f.Context, near);
        f.Remove(new NativeRemoval { Id = 1, Revision = Second }, new NativeRemoval { Id = FarObject, Revision = Second });
        var released = f.Api.ReleaseResource(f.Context, near);
        var releasedAgain = f.Api.ReleaseResource(f.Context, near);
        f.Resize(SmallSize, SmallSize, Second);
        var secondFrame = f.Render();
        var clearPixel = ViewportFixture.Pixel(f.Image(secondFrame), SmallCenter, SmallCenter);
        var survivingPixel = ViewportFixture.Pixel(image, Center, Center);
        f.Release(first);
        f.Release(secondFrame);
        var releasedFrameAgain = f.Api.ReleaseFrame(f.Context, first);

        await Assert.That(centerPixel.SequenceEqual(AdditiveYellowPixel)).IsTrue();
        await Assert.That(cornerPixel).IsEquivalentTo(ClearPixel);
        await Assert.That(invalidStatus).IsEqualTo(ViewportStatus.InvalidArgument);
        await Assert.That(unchanged).IsEqualTo(0UL);
        await Assert.That(staleStatus).IsEqualTo(ViewportStatus.StaleRevision);
        await Assert.That(inUse).IsEqualTo(ViewportStatus.ResourceInUse);
        await Assert.That(released).IsEqualTo(ViewportStatus.Ok);
        await Assert.That(releasedAgain).IsEqualTo(ViewportStatus.StaleHandle);
        await Assert.That(clearPixel).IsEquivalentTo(ClearPixel);
        await Assert.That(survivingPixel.SequenceEqual(AdditiveYellowPixel)).IsTrue();
        await Assert.That(releasedFrameAgain).IsEqualTo(ViewportStatus.StaleHandle);
    }

    /// <summary>Translation and scale place the triangle, and a mirroring world swaps front and back unless the face policy flips it again.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task WorldTransformsAndFrontBackReflection()
    {
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        var mesh = f.Mesh();
        var instance = ViewportFixture.Instance(1, mesh, f.Emissive(Red), f.Emissive(BlueColor));
        instance.World = PlacingTransform(PlacedScaleX);
        f.Scene(instance);
        var placed = Render(f, PlacedColumn, PlacedRow);
        var empty = Render(f, Center, Center);

        instance.Revision = Second;
        instance.World = PlacingTransform(-PlacedScaleX);
        f.Scene(instance);
        var mirrored = Render(f, PlacedColumn, PlacedRow);

        instance.Revision = Third;
        instance.FrontFacePolicy = 1;
        f.Scene(instance);
        var flipped = Render(f, PlacedColumn, PlacedRow);

        await Assert.That(placed.SequenceEqual(AdditiveRedPixel)).IsTrue();
        await Assert.That(empty).IsEquivalentTo(ClearPixel);
        await Assert.That(mirrored.SequenceEqual(AdditiveBluePixel)).IsTrue();
        await Assert.That(flipped.SequenceEqual(AdditiveRedPixel)).IsTrue();
    }

    /// <summary>Each light kind contributes its vertex-interpolated diffuse response.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EveryLightKindLightsADiffuseSurface()
    {
        const byte pointMinimum = 220;
        const byte pointMaximum = 224;
        const byte spotMinimum = 138;
        const byte spotMaximum = 142;
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        var mesh = f.Mesh();
        f.Scene(ViewportFixture.Instance(1, mesh, f.Material(0, Red), 0));
        var pixels = new List<byte[]>();
        for (uint kind = 0; kind < LightKinds; kind++)
        {
            f.SetLights(kind + 1, TestLight(kind));
            pixels.Add(Render(f, Center, Center));
        }

        foreach (var pixel in pixels)
        {
            await Assert.That(pixel[0]).IsEqualTo((byte)0);
        }

        await Assert.That(pixels[0][2]).IsGreaterThanOrEqualTo(FullyLit);
        await Assert.That(pixels[1][2]).IsGreaterThanOrEqualTo(FullyLit);
        await Assert.That(pixels[2][2]).IsBetween(pointMinimum, pointMaximum);
        await Assert.That(pixels[3][2]).IsBetween(spotMinimum, spotMaximum);
    }

    /// <summary>A half-facing diffuse surface uses WPF's sRGB lighting response.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task HalfFacingDiffuseSurfaceUsesSrgbLighting()
    {
        const float horizontal = 0.8660254F;
        const float vertical = 0.5F;
        const byte lower = 126;
        const byte upper = 129;
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        f.Scene(ViewportFixture.Instance(1, f.Mesh(), f.Material(0, Red), 0));
        var light = TestLight(LightValues.Directional);
        light.Direction = new() { X = -horizontal, Y = 0, Z = -vertical };
        f.SetLights(1, light);

        var pixel = Render(f, Center, Center);

        await Assert.That(pixel[2]).IsBetween(lower, upper);
        await Assert.That(pixel[1]).IsEqualTo((byte)0);
        await Assert.That(pixel[0]).IsEqualTo((byte)0);
    }

    /// <summary>Interpolates diffuse lighting calculated at the vertices rather than renormalizing an interpolated normal.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DiffuseLightingInterpolatesVertexResponses()
    {
        const byte lower = 128;
        const byte upper = 132;
        const float clippedDepth = -0.5F;
        const int clippedRow = 16;
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        var vertices = ViewportFixture.TriangleAt(ViewportFixture.DefaultDepth);
        vertices[2] = vertices[2] with { NormalX = 1, NormalZ = 0 };
        var mesh = f.UploadMesh(0, 1, vertices, ViewportFixture.SingleTriangle, 0, out _);
        f.Scene(ViewportFixture.Instance(1, mesh, f.Material(0, Red), 0));
        f.SetLights(1, TestLight(LightValues.Directional));

        var pixel = Render(f, Center, Center);
        vertices[2] = vertices[2] with { Z = clippedDepth };
        _ = f.UploadMesh(mesh, Second, vertices, ViewportFixture.SingleTriangle, 0, out _);
        var clippedPixel = Render(f, Center, Center);
        var clippedAway = Render(f, Center, clippedRow);

        await Assert.That(pixel[2]).IsBetween(lower, upper);
        await Assert.That(pixel[1]).IsEqualTo((byte)0);
        await Assert.That(pixel[0]).IsEqualTo((byte)0);
        await Assert.That(clippedPixel[2]).IsEqualTo(pixel[2]);
        await Assert.That(clippedAway).IsEquivalentTo(ClearPixel);
    }

    /// <summary>Zero normals are accepted and receive no directional diffuse light.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ZeroNormalsProduceNoDirectionalDiffuseLight()
    {
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        var vertices = ViewportFixture.TriangleAt(ViewportFixture.DefaultDepth);
        for (var index = 0; index < vertices.Length; index++)
        {
            vertices[index] = vertices[index] with { NormalZ = 0 };
        }

        var mesh = f.UploadMesh(0, 1, vertices, ViewportFixture.SingleTriangle, 0, out var status);
        f.Scene(ViewportFixture.Instance(1, mesh, f.Material(0, Red), 0));
        f.SetLights(1, TestLight(LightValues.Directional));
        var pixel = Render(f, Center, Center);

        await Assert.That(status).IsEqualTo(ViewportStatus.Ok);
        await Assert.That(pixel[2]).IsEqualTo((byte)0);
        await Assert.That(pixel[3]).IsEqualTo(Opaque);
    }

    /// <summary>Public scene colors combine like native WPF before being displayed.</summary>
    /// <param name="brushChannel">The gray brush channel.</param>
    /// <param name="filterChannel">The gray material filter channel.</param>
    /// <param name="lightChannel">The gray light channel.</param>
    /// <param name="expected">The native WPF channel.</param>
    /// <param name="ambient">Whether the material is lit by an ambient light.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments((byte)128, (byte)128, (byte)255, (byte)64, false)]
    [Arguments((byte)128, (byte)255, (byte)128, (byte)64, false)]
    [Arguments((byte)255, (byte)255, (byte)128, (byte)127, false)]
    [Arguments((byte)128, (byte)128, (byte)255, (byte)64, true)]
    [Arguments((byte)128, (byte)255, (byte)128, (byte)64, true)]
    [Arguments((byte)255, (byte)128, (byte)255, (byte)127, true)]
    public async Task PublicDiffuseSceneCombinesSrgbColors(byte brushChannel, byte filterChannel, byte lightChannel, byte expected, bool ambient)
    {
        const byte tolerance = 2;
        const int centerDivisor = 2;
        const int bytesPerPixel = 4;
        const int redOffset = 2;
        var viewport = TestViewport.Create();
        var visual = (ModelVisual3D)viewport.Children[0];
        var model = (GeometryModel3D)visual.Content!;
        var brush = Color.FromRgb(brushChannel, brushChannel, brushChannel);
        var filter = Color.FromRgb(filterChannel, filterChannel, filterChannel);
        var lightColor = Color.FromRgb(lightChannel, lightChannel, lightChannel);
        model.Material = new DiffuseMaterial(new SolidColorBrush(brush)) { Color = filter, AmbientColor = filter };
        Light light = ambient ? new AmbientLight(lightColor) : new DirectionalLight(lightColor, new(0, 0, -1));
        viewport.Children.Add(new ModelVisual3D { Content = light });
        var source = TestViewport.Source(viewport);
        await using var provider = new SoftwareViewportProvider();
        using var frame = TestViewport.Frame(provider, source);
        var offset = ((frame.PixelHeight / centerDivisor) * frame.RowBytes) + ((frame.PixelWidth / centerDivisor) * bytesPerPixel);
        var blue = Marshal.ReadByte(frame.PixelAddress, offset);
        var green = Marshal.ReadByte(frame.PixelAddress, offset + 1);
        var red = Marshal.ReadByte(frame.PixelAddress, offset + redOffset);
        frame.Dispose();
        provider.Dispose();

        await Assert.That(red).IsBetween((byte)(expected - tolerance), (byte)(expected + tolerance));
        await Assert.That(green).IsEqualTo(red);
        await Assert.That(blue).IsEqualTo(red);
    }

    /// <summary>Multiple lights saturate before the diffuse brush is applied, as in native WPF.</summary>
    /// <param name="mixed">Whether ambient and filtered directional light are combined.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DiffuseBrushLimitsAccumulatedLight(bool mixed)
    {
        const byte gray = 128;
        const byte minimum = 126;
        const byte maximum = 130;
        const int centerDivisor = 2;
        const int bytesPerPixel = 4;
        const int redOffset = 2;
        const byte lightChannel = 192;
        var viewport = TestViewport.Create();
        var model = (GeometryModel3D)((ModelVisual3D)viewport.Children[0]).Content!;
        var grayColor = Color.FromRgb(gray, gray, gray);
        var lightColor = mixed ? Color.FromRgb(lightChannel, lightChannel, lightChannel) : Colors.White;
        model.Material = new DiffuseMaterial(new SolidColorBrush(grayColor)) { Color = mixed ? grayColor : Colors.White };
        Light firstLight = mixed ? new AmbientLight(lightColor) : new DirectionalLight(lightColor, new(0, 0, -1));
        viewport.Children.Add(new ModelVisual3D { Content = firstLight });
        viewport.Children.Add(new ModelVisual3D { Content = new DirectionalLight(lightColor, new(0, 0, -1)) });
        var source = TestViewport.Source(viewport);
        await using var provider = new SoftwareViewportProvider();
        using var frame = TestViewport.Frame(provider, source);
        var offset = ((frame.PixelHeight / centerDivisor) * frame.RowBytes) + ((frame.PixelWidth / centerDivisor) * bytesPerPixel);
        var red = Marshal.ReadByte(frame.PixelAddress, offset + redOffset);
        frame.Dispose();
        provider.Dispose();

        await Assert.That(red).IsBetween(minimum, maximum);
    }

    /// <summary>The extended upload is opt-in, and invalid brush data cannot replace a live material.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ExtendedMaterialValidationPreservesLegacyAndExistingResources()
    {
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        var white = ViewportFixture.Color(1, 1, 1, 1);
        var layer = new NativeMaterialLayerExtended(ViewportFixture.Layer(0, Red, Red), white);
        _ = f.UploadExtendedMaterial(0, 1, layer, false, out var legacyStatus);
        var material = f.UploadExtendedMaterial(0, 1, layer, true, out var createdStatus);
        f.Scene(ViewportFixture.Instance(1, f.Mesh(), material, 0));
        f.SetLights(1, TestLight(LightValues.Directional));
        var original = Render(f, Center, Center);
        var invalid = layer with { Brush = ViewportFixture.Color(float.NaN, 1, 1, 1) };
        _ = f.UploadExtendedMaterial(material, Second, invalid, true, out var invalidStatus);
        var inconsistent = layer with { Brush = ViewportFixture.Color(0, 1, 1, 1) };
        _ = f.UploadExtendedMaterial(material, Second, inconsistent, true, out var inconsistentStatus);
        var preserved = Render(f, Center, Center);

        await Assert.That(legacyStatus).IsEqualTo(ViewportStatus.AbiMismatch);
        await Assert.That(createdStatus).IsEqualTo(ViewportStatus.Ok);
        await Assert.That(invalidStatus).IsEqualTo(ViewportStatus.InvalidArgument);
        await Assert.That(inconsistentStatus).IsEqualTo(ViewportStatus.InvalidArgument);
        await Assert.That(original.SequenceEqual(RedPixel)).IsTrue();
        await Assert.That(preserved.SequenceEqual(RedPixel)).IsTrue();
    }

    /// <summary>Diffuse and specular layers produce the native WPF response for a lit plane.</summary>
    /// <param name="includeSpecular">Whether the specular layer is included.</param>
    /// <param name="separateBrushes">Whether diffuse and specular use different color channels.</param>
    /// <param name="order">The specular layer order and repetition.</param>
    /// <param name="expectedRed">The expected red channel.</param>
    /// <param name="expectedBlue">The expected blue channel.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(false, false, 0, (byte)96, (byte)96)]
    [Arguments(true, false, 0, (byte)189, (byte)189)]
    [Arguments(true, true, 0, (byte)96, (byte)93)]
    [Arguments(true, false, 1, (byte)96, (byte)96)]
    [Arguments(true, false, 2, (byte)254, (byte)254)]
    public async Task DiffuseAndSpecularLayersMatchWpf(bool includeSpecular, bool separateBrushes, int order, byte expectedRed, byte expectedBlue)
    {
        const int size = 200;
        const int cameraDistance = 3;
        const int cameraWidth = 4;
        const int centerDivisor = 2;
        const int bytesPerPixel = 4;
        const int redOffset = 2;
        const int secondVertex = 2;
        const int lastVertex = 3;
        const byte brushChannel = 128;
        const byte lightChannel = 192;
        const byte tolerance = 3;
        var mesh = new MeshGeometry3D
        {
            Positions = [new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0)],
            TriangleIndices = [0, 1, secondVertex, 0, secondVertex, lastVertex],
            Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)],
        };
        var diffuseColor = separateBrushes ? Color.FromRgb(brushChannel, 0, 0) : Color.FromRgb(brushChannel, brushChannel, brushChannel);
        var specularColor = separateBrushes ? Color.FromRgb(0, 0, brushChannel) : diffuseColor;
        var material = CreateSpecularLayers(diffuseColor, specularColor, includeSpecular, order);

        var viewport = new Viewport3DVisual
        {
            Viewport = new(0, 0, size, size),
            Camera = new OrthographicCamera(new(0, 0, cameraDistance), new(0, 0, -1), new(0, 1, 0), cameraWidth),
        };
        var light = Color.FromRgb(lightChannel, lightChannel, lightChannel);
        viewport.Children.Add(new ModelVisual3D { Content = new DirectionalLight(light, new(0, 0, -1)) });
        viewport.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(mesh, material) });
        var source = TestViewport.Source(viewport);
        await using var provider = new SoftwareViewportProvider();
        using var frame = TestViewport.Frame(provider, source);
        var offset = ((frame.PixelHeight / centerDivisor) * frame.RowBytes) + ((frame.PixelWidth / centerDivisor) * bytesPerPixel);
        var red = Marshal.ReadByte(frame.PixelAddress, offset + redOffset);
        var blue = Marshal.ReadByte(frame.PixelAddress, offset);
        frame.Dispose();
        provider.Dispose();

        await Assert.That(red).IsBetween((byte)(expectedRed - tolerance), (byte)Math.Min(byte.MaxValue, expectedRed + tolerance));
        await Assert.That(blue).IsBetween((byte)(expectedBlue - tolerance), (byte)Math.Min(byte.MaxValue, expectedBlue + tolerance));
    }

    /// <summary>Opaque material layers are applied in their declared order, including repeated kinds.</summary>
    /// <param name="scenario">The layer sequence.</param>
    /// <param name="expected">The native WPF center channel.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(0, (byte)96)]
    [Arguments(1, (byte)223)]
    [Arguments(2, (byte)254)]
    [Arguments(3, (byte)223)]
    public async Task MaterialGroupPreservesLayerOrder(int scenario, byte expected)
    {
        const byte brushChannel = 128;
        const byte lightChannel = 192;
        const int centerDivisor = 2;
        const int bytesPerPixel = 4;
        const int redOffset = 2;
        const byte tolerance = 3;
        const int repeated = 2;
        const int longSequence = 3;
        var viewport = TestViewport.Create();
        var model = (GeometryModel3D)((ModelVisual3D)viewport.Children[0]).Content!;
        var brush = new SolidColorBrush(Color.FromRgb(brushChannel, brushChannel, brushChannel));
        var group = new MaterialGroup();
        if (scenario is 0 or longSequence)
        {
            group.Children.Add(new EmissiveMaterial(brush));
        }

        group.Children.Add(new DiffuseMaterial(brush));
        if (scenario is not 0)
        {
            group.Children.Add(new EmissiveMaterial(brush));
        }

        if (scenario is repeated or longSequence)
        {
            group.Children.Add(new EmissiveMaterial(brush));
        }

        if (scenario is longSequence)
        {
            var nested = new MaterialGroup();
            nested.Children.Add(new DiffuseMaterial(brush));
            nested.Children.Add(new EmissiveMaterial(brush));
            group.Children.Add(nested);
        }

        model.Material = group;
        var light = Color.FromRgb(lightChannel, lightChannel, lightChannel);
        viewport.Children.Add(new ModelVisual3D { Content = new DirectionalLight(light, new(0, 0, -1)) });
        var source = TestViewport.Source(viewport);
        await using var provider = new SoftwareViewportProvider();
        using var frame = TestViewport.Frame(provider, source);
        var offset = ((frame.PixelHeight / centerDivisor) * frame.RowBytes) + ((frame.PixelWidth / centerDivisor) * bytesPerPixel);
        var red = Marshal.ReadByte(frame.PixelAddress, offset + redOffset);
        frame.Dispose();
        provider.Dispose();

        await Assert.That(red).IsBetween((byte)(expected - tolerance), (byte)Math.Min(byte.MaxValue, expected + tolerance));
    }

    /// <summary>Legacy material uploads retain order and reject an invalid later layer without changing the live resource.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task LegacyOrderedMaterialReplacementIsAtomic()
    {
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        var material = f.Emissive(Red);
        f.Scene(ViewportFixture.Instance(1, f.Mesh(), material, 0));
        f.SetLights(1, TestLight(LightValues.Directional));
        var original = Render(f, Center, Center);
        _ = f.Api.Capabilities(f.Context, out var before);
        var invalid = ViewportFixture.Layer(0, Red, Red);
        invalid.Reserved = 1;
        NativeMaterialLayer[] layers =
        [
            ViewportFixture.Layer(EmissiveLayer, BlueColor, BlueColor),
            ViewportFixture.Layer(EmissiveLayer, Green, Green),
            ViewportFixture.Layer(0, Red, Red),
            ViewportFixture.Layer(EmissiveLayer, BlueColor, BlueColor),
            invalid,
        ];
        _ = f.UploadMaterial(material, Second, layers, out var rejected);
        var preserved = Render(f, Center, Center);
        _ = f.Api.Capabilities(f.Context, out var after);
        layers[^1] = ViewportFixture.Layer(0, Red, Red);
        _ = f.UploadMaterial(material, Second, layers, out var accepted);
        var replaced = Render(f, Center, Center);

        await Assert.That(rejected).IsEqualTo(ViewportStatus.InvalidArgument);
        await Assert.That(after.ResidentBytes).IsEqualTo(before.ResidentBytes);
        await Assert.That(original.SequenceEqual(AdditiveRedPixel)).IsTrue();
        await Assert.That(preserved.SequenceEqual(AdditiveRedPixel)).IsTrue();
        await Assert.That(accepted).IsEqualTo(ViewportStatus.Ok);
        await Assert.That(replaced.SequenceEqual(RedPixel)).IsTrue();
    }

    /// <summary>Point and spot attenuation cannot amplify light, but larger denominators still dim it.</summary>
    /// <param name="kind">The light kind.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(2U)]
    [Arguments(3U)]
    public async Task PointAndSpotAttenuationNeverAmplifiesLight(uint kind)
    {
        const float materialStrength = 0.25F;
        const float belowOneAttenuation = 0.5F;
        const float aboveOneAttenuation = 2;
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        var material = f.Material(0, ViewportFixture.Color(materialStrength, 0, 0, 1));
        f.Scene(ViewportFixture.Instance(1, f.Mesh(), material, 0));
        var light = TestLight(kind);
        light.ConstantAttenuation = belowOneAttenuation;
        f.SetLights(1, light);
        var belowOne = Render(f, Center, Center);
        light.ConstantAttenuation = 1;
        f.SetLights(Second, light);
        var one = Render(f, Center, Center);
        light.ConstantAttenuation = aboveOneAttenuation;
        f.SetLights(Third, light);
        var aboveOne = Render(f, Center, Center);

        await Assert.That(belowOne[2]).IsEqualTo(one[2]);
        await Assert.That(aboveOne[2]).IsLessThan(one[2]);
        await Assert.That(aboveOne[2]).IsGreaterThan((byte)0);
    }

    /// <summary>With one slot a second frame is refused until the first is released, other threads are rejected, and a new camera moves the image.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SlotsThreadsAndCameraOnlyChanges()
    {
        using var f = new ViewportFixture(1, ViewportFixture.DefaultBudget);
        f.Scene(ViewportFixture.Instance(1, f.Mesh(), f.Emissive(Red), 0));
        var first = f.Render();
        var old = f.Image(first);
        var busy = f.Api.Render(f.Context, f.Viewport, out var untouched);
        var wrongThread = OnAnotherThread(f.Api, f.Context, static (api, context) => api.Poll(context));
        _ = f.Api.Capabilities(f.Context, out var before);
        f.Release(first);
        var view = ViewportMath.Identity();
        view[ViewportMath.TranslationX] = CameraShift;
        f.SetCamera(view, ViewportMath.Identity(), Second);
        var second = f.Render();
        var shifted = f.Image(second);
        var shiftedPixel = ViewportFixture.Pixel(shifted, ShiftedColumn, Center);
        f.Release(second);
        _ = f.Api.Capabilities(f.Context, out var after);

        await Assert.That(busy).IsEqualTo(ViewportStatus.Busy);
        await Assert.That(untouched).IsEqualTo(0UL);
        await Assert.That(wrongThread).IsEqualTo(ViewportStatus.WrongThread);
        await Assert.That(before.Backend).IsEqualTo(NativeAbi.SoftwareBackend);
        await Assert.That(before.DeviceKind).IsEqualTo(CpuDevice);
        await Assert.That(before.DeviceGeneration).IsNotEqualTo(0UL);
        await Assert.That(shiftedPixel.SequenceEqual(AdditiveRedPixel)).IsTrue();
        await Assert.That(after.MeshUploadBytes).IsEqualTo(before.MeshUploadBytes);
        await Assert.That(old.CameraRevision).IsEqualTo(1UL);
        await Assert.That(shifted.CameraRevision).IsEqualTo(Second);
    }

    /// <summary>A scene change with one invalid record changes nothing.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FailedSceneChangeIsAtomic()
    {
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        var mesh = f.Mesh();
        var red = f.Emissive(Red);
        f.Scene(ViewportFixture.Instance(1, mesh, red, 0));
        var replacement = ViewportFixture.Instance(1, mesh, red, 0);
        replacement.Revision = Second;
        replacement.World = PlacingTransform(1);
        var invalid = ViewportFixture.Instance(Second, mesh, red, 0);
        var broken = ViewportMath.Identity();
        broken[0] = double.NaN;
        invalid.World = ViewportFixture.ToRecord(broken);
        var status = f.ApplyScene(Second, [replacement, invalid], []);
        var image = f.Image(f.Render());
        var pixel = ViewportFixture.Pixel(image, Center, Center);

        await Assert.That(status).IsEqualTo(ViewportStatus.InvalidArgument);
        await Assert.That(image.SceneRevision).IsEqualTo(1UL);
        await Assert.That(pixel.SequenceEqual(AdditiveRedPixel)).IsTrue();
    }

    /// <summary>Explicit native ordering is validated atomically and leaves legacy flags intact.</summary>
    /// <returns>A task that completes after the assertions.</returns>
    [Test]
    public async Task ExplicitSceneOrderRejectsInvalidPositionsAtomically()
    {
        const uint secondPositionFlag = 3;
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        var black = ViewportFixture.Color(0, 0, 0, 1);
        var diffuse = f.UploadMaterial(0, 1, [ViewportFixture.Layer(0, BlueColor, black)], out var created);
        var near = ViewportFixture.Instance(1, f.Mesh(NearDepth), f.Emissive(Red), 0);
        var far = ViewportFixture.Instance(FarObject, f.Mesh(FarDepth), diffuse, 0);
        near.Flags = NativeInstance.ExplicitOrderFlag | 1;
        far.Flags = NativeInstance.ExplicitOrderFlag | secondPositionFlag;
        f.SetLights(1, TestLight(LightValues.Directional));
        f.Scene(near, far);
        var first = Render(f, Center, Center);
        near.Revision = Second;
        far.Revision = Second;
        near.Flags = NativeInstance.ExplicitOrderFlag | secondPositionFlag;
        far.Flags = NativeInstance.ExplicitOrderFlag | 1;
        f.Scene(near, far);
        var reordered = Render(f, Center, Center);
        near.Revision = Third;
        near.Flags = uint.MaxValue;
        var rejected = f.ApplyScene(Third, [near], []);
        var preserved = Render(f, Center, Center);
        near.Flags = NativeInstance.ExplicitOrderFlag | secondPositionFlag;
        var accepted = f.ApplyScene(Third, [near], []);

        await Assert.That(created).IsEqualTo(ViewportStatus.Ok);
        await Assert.That(first.SequenceEqual(BluePixel)).IsTrue();
        await Assert.That(reordered.SequenceEqual(MagentaPixel)).IsTrue();
        await Assert.That(rejected).IsEqualTo(ViewportStatus.InvalidArgument);
        await Assert.That(preserved.SequenceEqual(reordered)).IsTrue();
        await Assert.That(accepted).IsEqualTo(ViewportStatus.Ok);
    }

    /// <summary>A layer group blends diffuse, specular and emissive terms with inverse-transposed normals.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task LayerGroupWithNonUniformNormals()
    {
        const byte specularMinimum = 81;
        const byte specularMaximum = 85;
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        var instance = LayeredInstance(f);
        f.Scene(instance);

        // The inverse transpose turns (1, 0, 1) into (0.5, 0, 1). The camera aligns at the centre, while vertex specular responses are lower.
        var length = MathF.Sqrt(StretchedNormalSquared);
        var normalX = NormalComponent / length;
        var normalZ = 1F / length;
        var light = TestLight(LightValues.Directional);
        light.Direction = new() { X = -normalX, Y = 0, Z = -normalZ };
        f.SetLights(1, light);
        var view = ViewportMath.Identity();
        view[ViewportMath.TranslationX] = -normalX * Stretch;
        view[ViewportMath.TranslationZ] = -(LayerDepth + (normalZ * Stretch));
        var projection = ViewportMath.Identity();
        projection[ProjectionDepthIndex] = ProjectionDepthScale;
        projection[ViewportMath.TranslationX] = normalX * Stretch;
        f.SetCamera(view, projection, Second);
        var lit = Render(f, Center, Center);

        await Assert.That(lit[0]).IsBetween(LayeredMinimum, LayeredMaximum);
        await Assert.That(lit[1]).IsBetween(specularMinimum, specularMaximum);
        await Assert.That(lit[2]).IsBetween(LayeredMinimum, LayeredMaximum);
        await Assert.That(lit[3]).IsEqualTo(Opaque);
    }

    /// <summary>Geometry behind the near plane or beyond the far plane is clipped away.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DepthRangeClipsGeometry()
    {
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        var instance = LayeredInstance(f);
        var world = ViewportMath.Identity();
        var clipped = new List<byte[]>();
        var revision = 0UL;
        foreach (var z in new[] { BehindNear, BeyondFar })
        {
            revision++;
            instance.Revision = revision;
            world[ViewportMath.TranslationZ] = z - LayerDepth;
            instance.World = ViewportFixture.ToRecord(world);
            f.Scene(instance);
            clipped.Add(Render(f, Center, Center));
        }

        foreach (var pixel in clipped)
        {
            await Assert.That(pixel).IsEquivalentTo(ClearPixel);
        }
    }

    /// <summary>Two viewports render independent images, and releasing one leaves the other's lease intact.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SimultaneousViewportsKeepIndependentImages()
    {
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        f.Scene(ViewportFixture.Instance(1, f.Mesh(), f.Emissive(Red), 0));
        var frame = f.Render();
        var first = f.Image(frame);
        var overlay = new NativeViewport
        {
            Header = NativeAbi.Header<NativeViewport>(),
            Revision = 1,
            Width = OverlayWidth,
            Height = OverlayHeight,
            Clear = ViewportFixture.Color(0, 0, 1, HalfAlpha),
        };
        ViewportFixture.Require(f.Api.SetViewport(f.Context, ref overlay, out var overlayViewport));
        var camera = new NativeCamera
        {
            Header = NativeAbi.Header<NativeCamera>(),
            Viewport = overlayViewport,
            Revision = 1,
            View = ViewportFixture.ToRecord(ViewportMath.Identity()),
            Projection = ViewportFixture.ToRecord(ViewportMath.Identity()),
        };
        ViewportFixture.Require(f.Api.SetCamera(f.Context, ref camera));
        ViewportFixture.Require(f.Api.Render(f.Context, overlayViewport, out var overlayFrame));
        ViewportFixture.Require(f.Api.AcquireImage(f.Context, overlayFrame, 0, out var overlayImage));
        var overlayPixel = ViewportFixture.Pixel(overlayImage, OverlayColumn, OverlayRow);
        var releasedViewport = f.Api.ReleaseViewport(f.Context, overlayViewport);
        var firstPixel = ViewportFixture.Pixel(first, Center, Center);
        var overlayPixelAfter = ViewportFixture.Pixel(overlayImage, OverlayColumn, OverlayRow);
        f.Release(frame);
        ViewportFixture.Require(f.Api.ReleaseFrame(f.Context, overlayFrame));

        await Assert.That(overlayPixel).IsEquivalentTo(HalfBluePixel);
        await Assert.That(releasedViewport).IsEqualTo(ViewportStatus.Ok);
        await Assert.That(firstPixel.SequenceEqual(AdditiveRedPixel)).IsTrue();
        await Assert.That(overlayPixelAfter).IsEquivalentTo(HalfBluePixel);
    }

    /// <summary>A mesh upload that would exceed the budget fails without disturbing the scene, and image memory is counted.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task BudgetFailurePreservesTheExistingRender()
    {
        using var f = new ViewportFixture(1, TightBudget);
        var mesh = f.Mesh();
        f.Scene(ViewportFixture.Instance(1, mesh, f.Emissive(Red), 0));
        var oversized = new ViewportVertex[OversizedVertices];
        Array.Fill(oversized, new(0, 0, ViewportFixture.DefaultDepth, 0, 0, 1, 0, 0));
        _ = f.UploadMesh(mesh, Second, oversized, ViewportFixture.SingleTriangle, 0, out var status);
        var frame = f.Render();
        var pixel = ViewportFixture.Pixel(f.Image(frame), Center, Center);
        _ = f.Api.Capabilities(f.Context, out var caps);
        f.Release(frame);
        var imageBytes = (ulong)ViewportFixture.Size * ViewportFixture.Size * ViewportFixture.BytesPerPixel;

        await Assert.That(status).IsEqualTo(ViewportStatus.BudgetExceeded);
        await Assert.That(pixel.SequenceEqual(AdditiveRedPixel)).IsTrue();
        await Assert.That(caps.ResidentBytes).IsGreaterThanOrEqualTo(imageBytes * Second);
        await Assert.That(caps.ResidentBytes).IsLessThanOrEqualTo(TightBudget);
    }

    /// <summary>A material exceeding the resident budget leaves the previous revision usable.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task OversizedMaterialReplacementPreservesTheExistingRender()
    {
        using var f = new ViewportFixture(1, TightBudget);
        var material = f.Emissive(Red);
        f.Scene(ViewportFixture.Instance(1, f.Mesh(), material, 0));
        var original = Render(f, Center, Center);
        _ = f.Api.Capabilities(f.Context, out var before);
        var layers = new NativeMaterialLayer[OversizedVertices];
        Array.Fill(layers, ViewportFixture.Layer(EmissiveLayer, BlueColor, BlueColor));
        _ = f.UploadMaterial(material, Second, layers, out var rejected);
        _ = f.Api.Capabilities(f.Context, out var after);
        var preserved = Render(f, Center, Center);
        _ = f.UploadMaterial(material, Second, [ViewportFixture.Layer(EmissiveLayer, BlueColor, BlueColor)], out var accepted);
        var replaced = Render(f, Center, Center);

        await Assert.That(rejected).IsEqualTo(ViewportStatus.BudgetExceeded);
        await Assert.That(after.ResidentBytes).IsEqualTo(before.ResidentBytes);
        await Assert.That(original.SequenceEqual(AdditiveRedPixel)).IsTrue();
        await Assert.That(preserved.SequenceEqual(AdditiveRedPixel)).IsTrue();
        await Assert.That(accepted).IsEqualTo(ViewportStatus.Ok);
        await Assert.That(replaced.SequenceEqual(AdditiveBluePixel)).IsTrue();
    }

    /// <summary>Destroying a context keeps outstanding images valid until the owner thread releases them.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DestroyedContextKeepsLeasedImages()
    {
        using var f = new ViewportFixture(Slots, ViewportFixture.DefaultBudget);
        var mesh = f.Mesh();
        f.Scene(ViewportFixture.Instance(1, mesh, f.Emissive(Red), 0));
        var frame = f.Render();
        var image = f.Image(frame);
        var destroyed = f.Api.DestroyContext(f.Context);
        var pixel = ViewportFixture.Pixel(image, Center, Center);
        var acquiredStatus = f.Api.AcquireImage(f.Context, frame, 0, out var reacquired);
        var otherThread = OnAnotherThread(f.Api, f.Context, (api, context) => api.ReleaseFrame(context, frame));
        var staleResource = f.Api.ReleaseResource(f.Context, mesh);
        var pollPending = f.Api.Poll(f.Context);
        var released = f.Api.ReleaseFrame(f.Context, frame);
        var releasedAgain = f.Api.ReleaseFrame(f.Context, frame);
        var destroyedAgain = f.Api.DestroyContext(f.Context);
        var pollStale = f.Api.Poll(f.Context);

        await Assert.That(destroyed).IsEqualTo(ViewportStatus.Ok);
        await Assert.That(pixel.SequenceEqual(AdditiveRedPixel)).IsTrue();
        await Assert.That(acquiredStatus).IsEqualTo(ViewportStatus.Ok);
        await Assert.That(reacquired.Pixels).IsEqualTo(image.Pixels);
        await Assert.That(otherThread).IsEqualTo(ViewportStatus.WrongThread);
        await Assert.That(staleResource).IsEqualTo(ViewportStatus.StaleHandle);
        await Assert.That(pollPending).IsEqualTo(ViewportStatus.Pending);
        await Assert.That(released).IsEqualTo(ViewportStatus.Ok);
        await Assert.That(releasedAgain).IsEqualTo(ViewportStatus.StaleHandle);
        await Assert.That(destroyedAgain).IsEqualTo(ViewportStatus.StaleHandle);
        await Assert.That(pollStale).IsEqualTo(ViewportStatus.StaleHandle);
    }

    /// <summary>Creates the ordered diffuse and specular layers used by the lighting test.</summary>
    /// <param name="diffuse">The diffuse brush color.</param>
    /// <param name="specular">The specular brush color.</param>
    /// <param name="includeSpecular">Whether to add specular layers.</param>
    /// <param name="order">The layer ordering and repetition.</param>
    /// <returns>The material group.</returns>
    private static MaterialGroup CreateSpecularLayers(Color diffuse, Color specular, bool includeSpecular, int order)
    {
        const int reverseOrder = 1;
        const int repeated = 2;
        var material = new MaterialGroup();
        if (includeSpecular && order == reverseOrder)
        {
            material.Children.Add(new SpecularMaterial(new SolidColorBrush(specular), 1));
        }

        material.Children.Add(new DiffuseMaterial(new SolidColorBrush(diffuse)));
        if (includeSpecular && order != reverseOrder)
        {
            material.Children.Add(new SpecularMaterial(new SolidColorBrush(specular), 1));
        }

        if (includeSpecular && order == repeated)
        {
            material.Children.Add(new SpecularMaterial(new SolidColorBrush(specular), 1));
        }

        return material;
    }

    /// <summary>Renders a frame, reads one pixel and releases the frame.</summary>
    /// <param name="f">The fixture.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The pixel.</returns>
    private static byte[] Render(ViewportFixture f, int x, int y)
    {
        var frame = f.Render();
        var pixel = ViewportFixture.Pixel(f.Image(frame), x, y);
        f.Release(frame);
        return pixel;
    }

    /// <summary>Runs a call on a different thread and returns its status.</summary>
    /// <param name="api">The renderer.</param>
    /// <param name="context">The context handle.</param>
    /// <param name="call">The call to make.</param>
    /// <returns>The status the call returned.</returns>
    private static int OnAnotherThread(SoftwareViewportApi api, ulong context, Func<SoftwareViewportApi, ulong, int> call)
    {
        var status = 0;
        var thread = new Thread(() => status = call(api, context));
        thread.Start();
        thread.Join();
        return status;
    }

    /// <summary>Builds a world matrix that scales and moves the test triangle into a corner.</summary>
    /// <param name="scaleX">The x scale; negative values mirror the triangle.</param>
    /// <returns>The matrix record.</returns>
    private static NativeMatrix PlacingTransform(double scaleX)
    {
        var matrix = ViewportMath.Identity();
        matrix[0] = scaleX;
        matrix[5] = PlacedScaleY;
        matrix[ViewportMath.TranslationX] = PlacedOffsetX;
        matrix[ViewportMath.TranslationY] = PlacedOffsetY;
        return ViewportFixture.ToRecord(matrix);
    }

    /// <summary>Uploads the layered material and a mesh with a non-uniform normal, and returns an instance that stretches it.</summary>
    /// <param name="f">The fixture.</param>
    /// <returns>The instance.</returns>
    private static NativeInstance LayeredInstance(ViewportFixture f)
    {
        var vertices = new ViewportVertex[]
        {
            new(-ViewportFixture.Corner, -ViewportFixture.Corner, ViewportFixture.DefaultDepth, 1, 0, 1, 0, 0),
            new(ViewportFixture.Corner, -ViewportFixture.Corner, ViewportFixture.DefaultDepth, 1, 0, 1, 0, 0),
            new(0, ViewportFixture.Corner, ViewportFixture.DefaultDepth, 1, 0, 1, 0, 0),
        };
        var mesh = f.UploadMesh(0, 1, vertices, ViewportFixture.SingleTriangle, 0, out _);
        var black = ViewportFixture.Color(0, 0, 0, 1);
        var material = f.UploadMaterial(
            0,
            1,
            [
                ViewportFixture.Layer(0, ViewportFixture.Color(LayerStrength, 0, 0, 1), black),
                ViewportFixture.Layer(1, ViewportFixture.Color(0, LayerStrength, 0, 1), black),
                ViewportFixture.Layer(EmissiveLayer, ViewportFixture.Color(0, 0, LayerStrength, 1), black),
            ],
            out _);
        var instance = ViewportFixture.Instance(1, mesh, material, 0);
        var world = ViewportMath.Identity();
        world[0] = Stretch;
        instance.World = ViewportFixture.ToRecord(world);
        return instance;
    }

    /// <summary>Builds a light that lights the test triangle head on.</summary>
    /// <param name="kind">The light kind.</param>
    /// <returns>The light.</returns>
    private static NativeLight TestLight(uint kind) => new()
    {
        Kind = kind,
        Color = new() { X = 1, Y = 1, Z = 1 },
        Position = new() { X = 0, Y = 0, Z = LightHeight },
        ConstantAttenuation = 1,
        Direction = new() { X = 0, Y = 0, Z = -1 },
        InnerCone = InnerCone,
        OuterCone = OuterCone,
    };
}
