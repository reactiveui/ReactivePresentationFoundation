// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>One renderer context: its limits, resources, viewports and frames. Every call must come from the creating thread.</summary>
internal sealed partial class ViewportContext
{
    /// <summary>The handle kind of meshes.</summary>
    private const byte MeshKind = 1;

    /// <summary>The handle kind of materials.</summary>
    private const byte MaterialKind = 2;

    /// <summary>The handle kind of viewports.</summary>
    private const byte ViewportKind = 4;

    /// <summary>The handle kind of frames.</summary>
    private const byte FrameKind = 5;

    /// <summary>The fixed bytes a context charges for itself.</summary>
    private const ulong BaselineBytes = 4096 + 80;

    /// <summary>The device kind value that reports a CPU renderer.</summary>
    private const uint CpuDeviceKind = 4;

    /// <summary>The capability flags the software renderer provides: every feature except GPU texture sharing.</summary>
    private const ulong CapabilityFlags = 511;

    /// <summary>The resident-bytes budget.</summary>
    private readonly ViewportBudget _budget;

    /// <summary>The handle minter.</summary>
    private readonly HandleSpace _handles = new();

    /// <summary>The uploaded meshes.</summary>
    private readonly Dictionary<ulong, MeshResource> _meshes = [];

    /// <summary>The uploaded materials.</summary>
    private readonly Dictionary<ulong, MaterialResource> _materials = [];

    /// <summary>The viewports.</summary>
    private readonly Dictionary<ulong, ViewportState> _viewports = [];

    /// <summary>The frames that have not been released.</summary>
    private readonly Dictionary<ulong, FrameState> _frames = [];

    /// <summary>The charge for the context itself.</summary>
    private readonly BudgetCharge _baseline;

    /// <summary>The limits the context was created with.</summary>
    private NativeContext _config;

    /// <summary>The number of frames rendered.</summary>
    private ulong _rendered;

    /// <summary>The number of draw calls issued.</summary>
    private ulong _draws;

    /// <summary>The bytes of mesh data uploaded over the life of the context.</summary>
    private ulong _meshBytes;

    /// <summary>Initializes a new instance of the <see cref="ViewportContext"/> class.</summary>
    /// <param name="config">The validated limits.</param>
    internal ViewportContext(NativeContext config)
    {
        _config = config;
        _budget = new(config.MaxResidentBytes);
        _baseline = _budget.Reserve(BaselineBytes);
        OwnerThread = Environment.CurrentManagedThreadId;
    }

    /// <summary>Gets the managed thread that owns the context.</summary>
    internal int OwnerThread { get; }

    /// <summary>Requires the current thread to be the owner.</summary>
    internal void RequireOwner() => ViewportStatusException.Require(OwnerThread == Environment.CurrentManagedThreadId, ViewportStatus.WrongThread);

    /// <summary>Reports the renderer's identity and counters.</summary>
    /// <returns>The capabilities record.</returns>
    internal NativeCapabilities Capabilities() => new()
    {
        Header = NativeAbi.Header<NativeCapabilities>(),
        Backend = NativeAbi.SoftwareBackend,
        DeviceKind = CpuDeviceKind,
        Flags = CapabilityFlags,
        DeviceGeneration = _handles.Epoch,
        MaxTextureDimension = _config.MaxTextureDimension,
        MaxBufferBytes = uint.MaxValue,
        ResidentBytes = _budget.Used,
        SubmittedFrames = (ulong)_frames.Count,
        MeshUploadBytes = _meshBytes,
        RenderedFrames = _rendered,
        DrawCalls = _draws,
    };

    /// <summary>Uploads or replaces a mesh.</summary>
    /// <param name="description">The upload record.</param>
    /// <returns>The mesh handle.</returns>
    internal ulong UploadMesh(NativeMesh description)
    {
        ViewportValidation.RequireHeader<NativeMesh>(description.Header);
        CheckUpload(description.Handle, description.Revision, MeshKind, _meshes.Count, _config.MaxMeshes);
        var candidate = MeshResource.Create(description, _config, _budget);
        var handle = description.Handle == 0 ? _handles.Mint(MeshKind) : description.Handle;
        _meshBytes += ((ulong)description.VertexCount * NativeAbi.VertexBytes) + ((ulong)description.IndexCount * sizeof(uint));
        if (_meshes.Remove(handle, out var previous))
        {
            previous.Dispose();
        }

        _meshes[handle] = candidate;
        return handle;
    }

    /// <summary>Uploads or replaces a material.</summary>
    /// <param name="description">The upload record.</param>
    /// <returns>The material handle.</returns>
    internal ulong UploadMaterial(NativeMaterial description)
        => UploadMaterialCore(description, false);

    /// <summary>Uploads a material with independently supplied brush colors.</summary>
    /// <param name="description">The upload record.</param>
    /// <returns>The material handle.</returns>
    internal ulong UploadMaterialExtended(NativeMaterial description)
        => UploadMaterialCore(description, true);

    /// <summary>Uploads or replaces a material whose layers may sample an image.</summary>
    /// <param name="existing">The handle of the material being replaced, or zero for a new one.</param>
    /// <param name="revision">The revision of the upload.</param>
    /// <param name="layers">The managed layers.</param>
    /// <returns>The material handle.</returns>
    internal ulong UploadTexturedMaterial(ulong existing, ulong revision, ReadOnlySpan<ViewportMaterialLayer> layers)
    {
        CheckUpload(existing, revision, MaterialKind, _materials.Count, _config.MaxMaterials);
        ViewportStatusException.Require(!layers.IsEmpty, ViewportStatus.Unsupported);
        var candidate = MaterialResource.CreateManaged(revision, layers, _config.MaxTextureDimension, _budget);
        var handle = existing == 0 ? _handles.Mint(MaterialKind) : existing;
        if (_materials.Remove(handle, out var previous))
        {
            previous.Dispose();
        }

        _materials[handle] = candidate;
        return handle;
    }

    /// <summary>Releases a mesh or material that no instance uses.</summary>
    /// <param name="handle">The resource handle.</param>
    internal void ReleaseResource(ulong handle)
    {
        var kind = HandleSpace.KindOf(handle);
        ViewportStatusException.Require(kind is MeshKind or MaterialKind, ViewportStatus.StaleHandle);
        _ = ResourceRevision(handle, kind);
        foreach (var viewport in _viewports.Values)
        {
            foreach (var instance in viewport.Instances.Values)
            {
                ViewportStatusException.Require(
                    instance.Record.Mesh != handle && instance.Record.FrontMaterial != handle && instance.Record.BackMaterial != handle,
                    ViewportStatus.ResourceInUse);
            }
        }

        if (kind == MeshKind)
        {
            _ = _meshes.Remove(handle, out var mesh);
            mesh!.Dispose();
        }
        else
        {
            _ = _materials.Remove(handle, out var material);
            material!.Dispose();
        }
    }

    /// <summary>Releases every resource, viewport and idle frame, and hands back the frames callers still hold.</summary>
    /// <returns>The frames that remain leased, by handle.</returns>
    internal Dictionary<ulong, FrameState> Retire()
    {
        foreach (var viewport in _viewports.Values)
        {
            viewport.Dispose();
        }

        _viewports.Clear();
        foreach (var mesh in _meshes.Values)
        {
            mesh.Dispose();
        }

        _meshes.Clear();
        foreach (var material in _materials.Values)
        {
            material.Dispose();
        }

        _materials.Clear();
        var frames = new Dictionary<ulong, FrameState>(_frames);
        _frames.Clear();
        _baseline.Dispose();
        return frames;
    }

    /// <summary>Describes a frame's pixels.</summary>
    /// <param name="frame">The frame handle.</param>
    /// <param name="wait">The wait the caller requested in milliseconds.</param>
    /// <returns>The image lease.</returns>
    internal NativeImage AcquireImage(ulong frame, uint wait)
    {
        ViewportStatusException.Require(wait <= _config.MaxWaitMilliseconds, ViewportStatus.InvalidArgument);
        ViewportStatusException.Require(_frames.TryGetValue(frame, out var state), ViewportStatus.StaleHandle);
        return state!.ToImage(frame);
    }

    /// <summary>Releases a frame and its slot.</summary>
    /// <param name="frame">The frame handle.</param>
    internal void ReleaseFrame(ulong frame)
    {
        ViewportStatusException.Require(_frames.Remove(frame, out var state), ViewportStatus.StaleHandle);
        state!.Release();
    }

    /// <summary>Validates and installs a legacy or extended material.</summary>
    /// <param name="description">The upload record.</param>
    /// <param name="extended">Whether the layers include brush colors.</param>
    /// <returns>The material handle.</returns>
    private ulong UploadMaterialCore(NativeMaterial description, bool extended)
    {
        ViewportValidation.RequireHeader<NativeMaterial>(description.Header);
        CheckUpload(description.Handle, description.Revision, MaterialKind, _materials.Count, _config.MaxMaterials);
        ViewportStatusException.Require(description.LayerCount >= 1, ViewportStatus.Unsupported);
        var candidate = extended
            ? MaterialResource.Create(
                description.Revision,
                ViewportValidation.ReadArray<NativeMaterialLayerExtended>(description.Layers, description.LayerCount, description.LayerStride, sizeof(ulong)),
                _budget)
            : MaterialResource.Create(
                description.Revision,
                ViewportValidation.ReadArray<NativeMaterialLayer>(description.Layers, description.LayerCount, description.LayerStride, sizeof(ulong)),
                _budget);
        var handle = description.Handle == 0 ? _handles.Mint(MaterialKind) : description.Handle;
        if (_materials.Remove(handle, out var previous))
        {
            previous.Dispose();
        }

        _materials[handle] = candidate;
        return handle;
    }

    /// <summary>Looks up the revision of a live resource.</summary>
    /// <param name="handle">The resource handle.</param>
    /// <param name="kind">The expected kind.</param>
    /// <returns>The revision.</returns>
    private ulong ResourceRevision(ulong handle, byte kind)
    {
        ViewportStatusException.Require(_handles.Accepts(handle, kind), ViewportStatus.StaleHandle);
        if (kind == MeshKind && _meshes.TryGetValue(handle, out var mesh))
        {
            return mesh.Revision;
        }

        if (kind == MaterialKind && _materials.TryGetValue(handle, out var material))
        {
            return material.Revision;
        }

        throw new ViewportStatusException(ViewportStatus.StaleHandle);
    }

    /// <summary>Checks the handle, revision and count limits of an upload.</summary>
    /// <param name="handle">The handle; zero creates a new resource.</param>
    /// <param name="revision">The proposed revision.</param>
    /// <param name="kind">The resource kind.</param>
    /// <param name="count">The current resource count.</param>
    /// <param name="limit">The count limit.</param>
    private void CheckUpload(ulong handle, ulong revision, byte kind, int count, uint limit)
    {
        ViewportValidation.RequireNewer(revision, handle == 0 ? 0 : ResourceRevision(handle, kind));
        ViewportStatusException.Require(handle != 0 || count < limit, ViewportStatus.BudgetExceeded);
    }
}
