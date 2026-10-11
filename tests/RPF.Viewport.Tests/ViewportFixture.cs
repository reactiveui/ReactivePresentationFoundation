// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Viewport.Software;

namespace RPF.Viewport.Tests;

/// <summary>Drives the managed software renderer through the same records a native engine would receive.</summary>
internal sealed class ViewportFixture : IDisposable
{
    /// <summary>The viewport size in pixels.</summary>
    internal const int Size = 64;

    /// <summary>The bytes per BGRA pixel.</summary>
    internal const int BytesPerPixel = 4;

    /// <summary>The default resident byte limit.</summary>
    internal const ulong DefaultBudget = 256UL * 1024 * 1024;

    /// <summary>The z coordinate of the test triangle's vertices unless a test says otherwise.</summary>
    internal const float DefaultDepth = 0.5F;

    /// <summary>The corner offset of the test triangle.</summary>
    internal const float Corner = 0.7F;

    /// <summary>The first revision.</summary>
    internal const ulong FirstRevision = 1;

    /// <summary>The index of the test triangle's last vertex.</summary>
    private const uint LastIndex = 2;

    /// <summary>The emissive layer kind.</summary>
    private const uint EmissiveKind = 2;

    /// <summary>The specular power used by test materials.</summary>
    private const float SpecularPower = 16;

    /// <summary>The limits applied to the viewport and texture dimensions.</summary>
    private const uint DimensionLimit = 256;

    /// <summary>The texture coordinate of the triangle's apex.</summary>
    private const float ApexU = 0.5F;

    /// <summary>The frames the fixture has not released.</summary>
    private readonly List<ulong> _frames = [];

    /// <summary>The last scene revision used.</summary>
    private ulong _sceneRevision;

    /// <summary>Initializes a new instance of the <see cref="ViewportFixture"/> class.</summary>
    /// <param name="slots">The readback slots per viewport.</param>
    /// <param name="budget">The resident byte limit.</param>
    internal ViewportFixture(uint slots, ulong budget)
    {
        Api = new();
        _ = Api.DefaultContext(out var config);
        config.BackendMask = 1;
        config.ReadbackSlotsPerViewport = slots;
        config.MaxViewportDimension = DimensionLimit;
        config.MaxTextureDimension = DimensionLimit;
        config.MaxResidentBytes = budget;
        Require(Api.CreateContext(ref config, out var context));
        Context = context;
        var viewport = new NativeViewport
        {
            Header = NativeAbi.Header<NativeViewport>(),
            Revision = FirstRevision,
            Width = Size,
            Height = Size,
        };
        Require(Api.SetViewport(Context, ref viewport, out var handle));
        Viewport = handle;
        SetCamera(ViewportMath.Identity(), ViewportMath.Identity(), FirstRevision);
    }

    /// <summary>Gets the indices of the single test triangle.</summary>
    internal static uint[] SingleTriangle => [0, 1, LastIndex];

    /// <summary>Gets the renderer.</summary>
    internal SoftwareViewportApi Api { get; }

    /// <summary>Gets the context handle.</summary>
    internal ulong Context { get; }

    /// <summary>Gets the viewport handle.</summary>
    internal ulong Viewport { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var frame in _frames)
        {
            _ = Api.ReleaseFrame(Context, frame);
        }

        _ = Api.DestroyContext(Context);
    }

    /// <summary>Converts a status to success or throws.</summary>
    /// <param name="status">The status.</param>
    internal static void Require(int status)
    {
        if (status == ViewportStatus.Ok)
        {
            return;
        }

        throw new InvalidOperationException($"Unexpected viewport status {status}.");
    }

    /// <summary>Builds a record from a row-major matrix.</summary>
    /// <param name="m">Sixteen row-major elements.</param>
    /// <returns>The record.</returns>
    internal static NativeMatrix ToRecord(double[] m) => new()
    {
        M11 = m[0], M12 = m[1], M13 = m[2], M14 = m[3],
        M21 = m[4], M22 = m[5], M23 = m[6], M24 = m[7],
        M31 = m[8], M32 = m[9], M33 = m[10], M34 = m[11],
        OffsetX = m[12], OffsetY = m[13], OffsetZ = m[14], M44 = m[15],
    };

    /// <summary>Builds a colour record.</summary>
    /// <param name="r">Red.</param>
    /// <param name="g">Green.</param>
    /// <param name="b">Blue.</param>
    /// <param name="a">Alpha.</param>
    /// <returns>The colour.</returns>
    internal static NativeColor Color(float r, float g, float b, float a) => new() { Red = r, Green = g, Blue = b, Alpha = a };

    /// <summary>Reads one BGRA pixel of an image lease.</summary>
    /// <param name="image">The lease.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>Blue, green, red, alpha.</returns>
    internal static byte[] Pixel(NativeImage image, int x, int y)
    {
        var pixel = new byte[BytesPerPixel];
        Marshal.Copy((nint)image.Pixels + (int)((y * image.RowBytes) + (x * BytesPerPixel)), pixel, 0, BytesPerPixel);
        return pixel;
    }

    /// <summary>Builds the test triangle: counter-clockwise with y up, so it is a front face.</summary>
    /// <param name="z">The depth.</param>
    /// <returns>The vertices.</returns>
    internal static ViewportVertex[] TriangleAt(float z) =>
    [
        new(-Corner, -Corner, z, 0, 0, 1, 0, 1),
        new(Corner, -Corner, z, 0, 0, 1, 1, 1),
        new(0, Corner, z, 0, 0, 1, ApexU, 0),
    ];

    /// <summary>Builds a material layer.</summary>
    /// <param name="kind">The layer kind.</param>
    /// <param name="color">The layer colour.</param>
    /// <param name="ambient">The ambient colour.</param>
    /// <returns>The layer.</returns>
    internal static NativeMaterialLayer Layer(uint kind, NativeColor color, NativeColor ambient) => new()
    {
        Kind = kind,
        Color = color,
        Ambient = ambient,
        SpecularPower = SpecularPower,
    };

    /// <summary>Builds an instance record.</summary>
    /// <param name="id">The object identity.</param>
    /// <param name="mesh">The mesh handle.</param>
    /// <param name="front">The front material handle.</param>
    /// <param name="back">The back material handle.</param>
    /// <returns>The instance.</returns>
    internal static NativeInstance Instance(ulong id, ulong mesh, ulong front, ulong back) => new()
    {
        Id = id,
        Revision = FirstRevision,
        Mesh = mesh,
        FrontMaterial = front,
        BackMaterial = back,
        Flags = 1,
        World = ToRecord(ViewportMath.Identity()),
    };

    /// <summary>Uploads a one-triangle mesh facing the camera at depth <paramref name="z"/>.</summary>
    /// <param name="z">The depth.</param>
    /// <returns>The mesh handle.</returns>
    internal ulong Mesh(float z) => UploadMesh(0, FirstRevision, TriangleAt(z), SingleTriangle, 0, out _);

    /// <summary>Uploads a one-triangle mesh at the default depth.</summary>
    /// <returns>The mesh handle.</returns>
    internal ulong Mesh() => Mesh(DefaultDepth);

    /// <summary>Uploads or replaces a mesh.</summary>
    /// <param name="handle">The handle; zero to create.</param>
    /// <param name="revision">The revision.</param>
    /// <param name="vertices">The vertices.</param>
    /// <param name="indices">The indices.</param>
    /// <param name="normalMode">The normal mode.</param>
    /// <param name="status">Receives the status.</param>
    /// <returns>The mesh handle.</returns>
    internal ulong UploadMesh(ulong handle, ulong revision, ViewportVertex[] vertices, uint[] indices, uint normalMode, out int status)
    {
        var pinnedVertices = GC.AllocateArray<ViewportVertex>(vertices.Length, pinned: true);
        var pinnedIndices = GC.AllocateArray<uint>(indices.Length, pinned: true);
        vertices.CopyTo(pinnedVertices, 0);
        indices.CopyTo(pinnedIndices, 0);
        var mesh = new NativeMesh
        {
            Header = NativeAbi.Header<NativeMesh>(),
            Handle = handle,
            Revision = revision,
            Vertices = Address(pinnedVertices),
            Indices = Address(pinnedIndices),
            VertexCount = (uint)vertices.Length,
            IndexCount = (uint)indices.Length,
            VertexStride = NativeAbi.VertexBytes,
            NormalMode = normalMode,
        };
        status = Api.UploadMesh(Context, ref mesh, out var created);
        GC.KeepAlive(pinnedVertices);
        GC.KeepAlive(pinnedIndices);
        return created;
    }

    /// <summary>Uploads a single-layer material.</summary>
    /// <param name="kind">The layer kind.</param>
    /// <param name="color">The layer colour.</param>
    /// <returns>The material handle.</returns>
    internal ulong Material(uint kind, NativeColor color) => UploadMaterial(0, FirstRevision, [Layer(kind, color, color)], out _);

    /// <summary>Uploads an emissive material of a colour.</summary>
    /// <param name="color">The colour.</param>
    /// <returns>The material handle.</returns>
    internal ulong Emissive(NativeColor color) => Material(EmissiveKind, color);

    /// <summary>Uploads or replaces a material.</summary>
    /// <param name="handle">The handle; zero to create.</param>
    /// <param name="revision">The revision.</param>
    /// <param name="layers">The layers.</param>
    /// <param name="status">Receives the status.</param>
    /// <returns>The material handle.</returns>
    internal ulong UploadMaterial(ulong handle, ulong revision, NativeMaterialLayer[] layers, out int status)
    {
        var pinned = GC.AllocateArray<NativeMaterialLayer>(layers.Length, pinned: true);
        layers.CopyTo(pinned, 0);
        var material = new NativeMaterial
        {
            Header = NativeAbi.Header<NativeMaterial>(),
            Handle = handle,
            Revision = revision,
            Layers = Address(pinned),
            LayerCount = (uint)layers.Length,
            LayerStride = NativeAbi.LayerBytes,
        };
        status = Api.UploadMaterial(Context, ref material, out var created);
        GC.KeepAlive(pinned);
        return created;
    }

    /// <summary>Uploads an extended material through either the legacy or opt-in entry point.</summary>
    /// <param name="handle">The handle to replace, or zero.</param>
    /// <param name="revision">The revision.</param>
    /// <param name="layer">The extended layer.</param>
    /// <param name="extended">Whether to use the extension entry point.</param>
    /// <param name="status">Receives the status.</param>
    /// <returns>The created or replaced handle.</returns>
    internal ulong UploadExtendedMaterial(ulong handle, ulong revision, in NativeMaterialLayerExtended layer, bool extended, out int status)
    {
        var pinned = GC.AllocateArray<NativeMaterialLayerExtended>(1, pinned: true);
        pinned[0] = layer;
        var material = new NativeMaterial
        {
            Header = NativeAbi.Header<NativeMaterial>(),
            Handle = handle,
            Revision = revision,
            Layers = Address(pinned),
            LayerCount = 1,
            LayerStride = NativeAbi.ExtendedLayerBytes,
        };
        status = extended
            ? Api.UploadMaterialExtended(Context, ref material, out var created)
            : Api.UploadMaterial(Context, ref material, out created);
        GC.KeepAlive(pinned);
        return created;
    }

    /// <summary>Applies a scene change and returns its status.</summary>
    /// <param name="revision">The scene revision.</param>
    /// <param name="upserts">The upserts.</param>
    /// <param name="removals">The removals.</param>
    /// <returns>The status.</returns>
    internal int ApplyScene(ulong revision, NativeInstance[] upserts, NativeRemoval[] removals)
    {
        var pinnedUpserts = GC.AllocateArray<NativeInstance>(upserts.Length, pinned: true);
        var pinnedRemovals = GC.AllocateArray<NativeRemoval>(removals.Length, pinned: true);
        upserts.CopyTo(pinnedUpserts, 0);
        removals.CopyTo(pinnedRemovals, 0);
        var delta = new NativeSceneDelta
        {
            Header = NativeAbi.Header<NativeSceneDelta>(),
            Viewport = Viewport,
            Revision = revision,
            Upserts = upserts.Length == 0 ? 0 : Address(pinnedUpserts),
            Removals = removals.Length == 0 ? 0 : Address(pinnedRemovals),
            UpsertCount = (uint)upserts.Length,
            UpsertStride = NativeAbi.InstanceBytes,
            RemovalCount = (uint)removals.Length,
            RemovalStride = NativeAbi.RemovalBytes,
        };
        var status = Api.SceneDelta(Context, ref delta);
        GC.KeepAlive(pinnedUpserts);
        GC.KeepAlive(pinnedRemovals);
        return status;
    }

    /// <summary>Applies the given instances using the next scene revision.</summary>
    /// <param name="instances">The instances.</param>
    internal void Scene(params NativeInstance[] instances)
    {
        _sceneRevision++;
        Require(ApplyScene(_sceneRevision, instances, []));
    }

    /// <summary>Removes instances using the next scene revision.</summary>
    /// <param name="removals">The removals.</param>
    internal void Remove(params NativeRemoval[] removals)
    {
        _sceneRevision++;
        Require(ApplyScene(_sceneRevision, [], removals));
    }

    /// <summary>Sets the camera.</summary>
    /// <param name="view">The view matrix.</param>
    /// <param name="projection">The projection matrix.</param>
    /// <param name="revision">The camera revision.</param>
    internal void SetCamera(double[] view, double[] projection, ulong revision)
    {
        var camera = new NativeCamera
        {
            Header = NativeAbi.Header<NativeCamera>(),
            Viewport = Viewport,
            Revision = revision,
            View = ToRecord(view),
            Projection = ToRecord(projection),
        };
        Require(Api.SetCamera(Context, ref camera));
    }

    /// <summary>Sets the lights.</summary>
    /// <param name="revision">The light revision.</param>
    /// <param name="lights">The lights.</param>
    internal void SetLights(ulong revision, params NativeLight[] lights)
    {
        var pinned = GC.AllocateArray<NativeLight>(lights.Length, pinned: true);
        lights.CopyTo(pinned, 0);
        var record = new NativeLights
        {
            Header = NativeAbi.Header<NativeLights>(),
            Viewport = Viewport,
            Revision = revision,
            Lights = lights.Length == 0 ? 0 : Address(pinned),
            Count = (uint)lights.Length,
            Stride = NativeAbi.LightBytes,
        };
        Require(Api.SetLights(Context, ref record));
        GC.KeepAlive(pinned);
    }

    /// <summary>Renders the viewport and tracks the frame for cleanup.</summary>
    /// <returns>The frame handle.</returns>
    internal ulong Render()
    {
        Require(Api.Render(Context, Viewport, out var frame));
        _frames.Add(frame);
        return frame;
    }

    /// <summary>Acquires the image of a frame.</summary>
    /// <param name="frame">The frame handle.</param>
    /// <returns>The lease.</returns>
    internal NativeImage Image(ulong frame)
    {
        Require(Api.AcquireImage(Context, frame, 0, out var image));
        return image;
    }

    /// <summary>Releases a frame.</summary>
    /// <param name="frame">The frame handle.</param>
    internal void Release(ulong frame)
    {
        Require(Api.ReleaseFrame(Context, frame));
        _ = _frames.Remove(frame);
    }

    /// <summary>Resizes the viewport.</summary>
    /// <param name="width">The new width.</param>
    /// <param name="height">The new height.</param>
    /// <param name="revision">The viewport revision.</param>
    internal void Resize(uint width, uint height, ulong revision)
    {
        var viewport = new NativeViewport
        {
            Header = NativeAbi.Header<NativeViewport>(),
            Handle = Viewport,
            Revision = revision,
            Width = width,
            Height = height,
        };
        Require(Api.SetViewport(Context, ref viewport, out _));
    }

    /// <summary>Gets the address of the first element of a pinned array.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="array">The pinned array.</param>
    /// <returns>The address.</returns>
    private static ulong Address<T>(T[] array) => (ulong)Marshal.UnsafeAddrOfPinnedArrayElement(array, 0);
}
