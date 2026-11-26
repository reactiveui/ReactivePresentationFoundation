// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>Renders Viewport3D scenes on the CPU behind the version-one viewport contract, so no native engine is needed.</summary>
internal sealed class SoftwareViewportApi : INativeViewportApi, IExtendedMaterialViewportApi, ITexturedMaterialViewportApi
{
    /// <summary>The default resident byte limit.</summary>
    private const ulong DefaultResidentBytes = 256UL * 1024 * 1024;

    /// <summary>The default mesh limit.</summary>
    private const uint DefaultMeshes = 1024;

    /// <summary>The default material limit.</summary>
    private const uint DefaultMaterials = 1024;

    /// <summary>The default texture limit.</summary>
    private const uint DefaultTextures = 256;

    /// <summary>The default instance limit.</summary>
    private const uint DefaultInstances = 4096;

    /// <summary>The default light limit.</summary>
    private const uint DefaultLights = 32;

    /// <summary>The default viewport limit.</summary>
    private const uint DefaultViewports = 8;

    /// <summary>The default vertex limit per mesh.</summary>
    private const uint DefaultVertices = 1_000_000;

    /// <summary>The default index limit per mesh.</summary>
    private const uint DefaultIndices = 3_000_000;

    /// <summary>The default texture dimension limit.</summary>
    private const uint DefaultTextureDimension = 8192;

    /// <summary>The default viewport dimension limit.</summary>
    private const uint DefaultViewportDimension = 4096;

    /// <summary>The default number of image slots per viewport.</summary>
    private const uint DefaultSlots = 3;

    /// <summary>The default longest wait in milliseconds.</summary>
    private const uint DefaultWait = 50;

    /// <summary>The default backend mask: every backend.</summary>
    private const uint DefaultBackendMask = 7;

    /// <summary>The live contexts.</summary>
    private readonly Dictionary<ulong, ViewportContext> _contexts = [];

    /// <summary>The frames of destroyed contexts that callers still hold.</summary>
    private readonly Dictionary<(ulong Context, ulong Frame), FrameState> _orphans = [];

    /// <summary>The handle of the next context.</summary>
    private ulong _nextContext = 1;

    /// <inheritdoc />
    public int DefaultContext(out NativeContext descriptor)
    {
        descriptor = new()
        {
            Header = NativeAbi.Header<NativeContext>(),
            BackendMask = DefaultBackendMask,
            MaxResidentBytes = DefaultResidentBytes,
            MaxMeshes = DefaultMeshes,
            MaxMaterials = DefaultMaterials,
            MaxTextures = DefaultTextures,
            MaxInstances = DefaultInstances,
            MaxLights = DefaultLights,
            MaxViewports = DefaultViewports,
            MaxVerticesPerMesh = DefaultVertices,
            MaxIndicesPerMesh = DefaultIndices,
            MaxTextureDimension = DefaultTextureDimension,
            MaxViewportDimension = DefaultViewportDimension,
            ReadbackSlotsPerViewport = DefaultSlots,
            MaxWaitMilliseconds = DefaultWait,
        };
        return ViewportStatus.Ok;
    }

    /// <inheritdoc />
    public int CreateContext(ref NativeContext descriptor, out ulong context)
    {
        var config = descriptor;
        var created = 0UL;
        var status = Run(() =>
        {
            ViewportValidation.RequireContext(config);
            var handle = _nextContext;
            _contexts[handle] = new(config);
            _nextContext++;
            created = handle;
        });
        context = status == ViewportStatus.Ok ? created : 0;
        return status;
    }

    /// <inheritdoc />
    public int DestroyContext(ulong context) => Run(() =>
    {
        var live = Find(context);
        _ = _contexts.Remove(context);
        foreach (var (frame, state) in live.Retire())
        {
            _orphans[(context, frame)] = state;
        }
    });

    /// <inheritdoc />
    public int Capabilities(ulong context, out NativeCapabilities capabilities)
    {
        var value = default(NativeCapabilities);
        var status = Run(() => value = Find(context).Capabilities());
        capabilities = value;
        return status;
    }

    /// <inheritdoc />
    public int UploadMesh(ulong context, ref NativeMesh descriptor, out ulong handle)
    {
        var mesh = descriptor;
        var created = 0UL;
        var status = Run(() => created = Find(context).UploadMesh(mesh));
        handle = status == ViewportStatus.Ok ? created : 0;
        return status;
    }

    /// <inheritdoc />
    public int UploadMaterial(ulong context, ref NativeMaterial descriptor, out ulong handle)
    {
        var material = descriptor;
        var created = 0UL;
        var status = Run(() => created = Find(context).UploadMaterial(material));
        handle = status == ViewportStatus.Ok ? created : 0;
        return status;
    }

    /// <inheritdoc />
    public int UploadMaterialExtended(ulong context, ref NativeMaterial descriptor, out ulong handle)
    {
        var material = descriptor;
        var created = 0UL;
        var status = Run(() => created = Find(context).UploadMaterialExtended(material));
        handle = status == ViewportStatus.Ok ? created : 0;
        return status;
    }

    /// <inheritdoc />
    public int UploadTexturedMaterial(ulong context, ulong existing, ulong revision, ReadOnlyMemory<ViewportMaterialLayer> layers, out ulong handle)
    {
        var created = 0UL;
        var status = Run(() => created = Find(context).UploadTexturedMaterial(existing, revision, layers.Span));
        handle = status == ViewportStatus.Ok ? created : 0;
        return status;
    }

    /// <inheritdoc />
    public int ReleaseResource(ulong context, ulong handle) => Run(() => Find(context).ReleaseResource(handle));

    /// <inheritdoc />
    public int SetViewport(ulong context, ref NativeViewport descriptor, out ulong handle)
    {
        var viewport = descriptor;
        var created = 0UL;
        var status = Run(() => created = Find(context).SetViewport(viewport));
        handle = status == ViewportStatus.Ok ? created : 0;
        return status;
    }

    /// <inheritdoc />
    public int ReleaseViewport(ulong context, ulong handle) => Run(() => Find(context).ReleaseViewport(handle));

    /// <inheritdoc />
    public int SetCamera(ulong context, ref NativeCamera descriptor)
    {
        var camera = descriptor;
        return Run(() => Find(context).SetCamera(camera));
    }

    /// <inheritdoc />
    public int SetLights(ulong context, ref NativeLights descriptor)
    {
        var lights = descriptor;
        return Run(() => Find(context).SetLights(lights));
    }

    /// <inheritdoc />
    public int SceneDelta(ulong context, ref NativeSceneDelta descriptor)
    {
        var delta = descriptor;
        return Run(() => Find(context).ApplySceneDelta(delta));
    }

    /// <inheritdoc />
    public int Render(ulong context, ulong viewport, out ulong frame)
    {
        var rendered = 0UL;
        var status = Run(() => rendered = Find(context).Render(viewport));
        frame = status == ViewportStatus.Ok ? rendered : 0;
        return status;
    }

    /// <inheritdoc />
    public int AcquireImage(ulong context, ulong frame, uint waitMilliseconds, out NativeImage image)
    {
        var lease = default(NativeImage);
        var status = Run(() => lease = AcquireCore(context, frame, waitMilliseconds));
        image = lease;
        return status;
    }

    /// <inheritdoc />
    public int ReleaseFrame(ulong context, ulong frame) => Run(() =>
    {
        if (_orphans.TryGetValue((context, frame), out var orphan))
        {
            RequireThread(orphan.OwnerThread);
            _ = _orphans.Remove((context, frame));
            orphan.Release();
            return;
        }

        Find(context).ReleaseFrame(frame);
    });

    /// <inheritdoc />
    public int Poll(ulong context) => Run(() =>
    {
        if (_contexts.TryGetValue(context, out var live))
        {
            live.RequireOwner();
            return;
        }

        foreach (var (key, orphan) in _orphans)
        {
            if (key.Context == context)
            {
                RequireThread(orphan.OwnerThread);
                throw new ViewportStatusException(ViewportStatus.Pending);
            }
        }

        throw new ViewportStatusException(ViewportStatus.StaleHandle);
    });

    /// <summary>Runs an operation and turns failures into status codes.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The status.</returns>
    private static int Run(Action operation)
    {
        try
        {
            operation();
            return ViewportStatus.Ok;
        }
        catch (ViewportStatusException error)
        {
            return error.Status;
        }
        catch (Exception error) when (error is OutOfMemoryException or OverflowException or InvalidOperationException or ArgumentException)
        {
            return ViewportStatus.InternalError;
        }
    }

    /// <summary>Requires the current thread to be a given owner.</summary>
    /// <param name="owner">The owner's managed thread identifier.</param>
    private static void RequireThread(int owner) => ViewportStatusException.Require(owner == Environment.CurrentManagedThreadId, ViewportStatus.WrongThread);

    /// <summary>Finds a live context and checks the caller owns it.</summary>
    /// <param name="handle">The context handle.</param>
    /// <returns>The context.</returns>
    private ViewportContext Find(ulong handle)
    {
        ViewportStatusException.Require(_contexts.TryGetValue(handle, out var context), ViewportStatus.StaleHandle);
        context!.RequireOwner();
        return context;
    }

    /// <summary>Describes a frame's pixels, looking in destroyed contexts first.</summary>
    /// <param name="context">The context handle.</param>
    /// <param name="frame">The frame handle.</param>
    /// <param name="wait">The requested wait.</param>
    /// <returns>The image lease.</returns>
    private NativeImage AcquireCore(ulong context, ulong frame, uint wait)
    {
        if (!_orphans.TryGetValue((context, frame), out var orphan))
        {
            return Find(context).AcquireImage(frame, wait);
        }

        RequireThread(orphan.OwnerThread);
        ViewportStatusException.Require(wait <= orphan.MaximumWait, ViewportStatus.InvalidArgument);
        return orphan.ToImage(frame);
    }
}
