// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport;

/// <summary>Retains shared GPU resources once per immutable identity/revision.</summary>
/// <param name="api">The api.</param>
/// <param name="context">The context.</param>
internal sealed class NativeResourceCache(INativeViewportApi api, ulong context)
{
    /// <summary>Defines the native mesh handle kind.</summary>
    internal const uint MeshKind = 1;

    /// <summary>Defines the native material handle kind.</summary>
    internal const uint MaterialKind = 2;

    /// <summary>Bounds temporary material records on the stack.</summary>
    private const int MaximumStackLayers = 3;

    /// <summary>Stores resources for the retained viewport.</summary>
    private readonly Dictionary<NativeResourceKey, NativeResourceState> _resources = [];

    /// <summary>Uploads only changed resource revisions and returns the desired ownership set.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>The resource identities used by this viewport.</returns>
    internal HashSet<NativeResourceKey> Prepare(ViewportSceneSnapshot snapshot)
    {
        var desired = new HashSet<NativeResourceKey>();
        foreach (var mesh in snapshot.Meshes.Span)
        {
            var key = new NativeResourceKey(MeshKind, mesh.Id);
            var state = GetOrCreate(key);
            if (mesh.Revision > state.Revision)
            {
                UploadMesh(mesh, state);
            }

            _ = desired.Add(key);
        }

        foreach (var material in snapshot.Materials.Span)
        {
            var key = new NativeResourceKey(MaterialKind, material.Id);
            var state = GetOrCreate(key);
            if (material.Revision > state.Revision)
            {
                UploadMaterial(material, state);
            }

            _ = desired.Add(key);
        }

        return desired;
    }

    /// <summary>Resolves a prepared resource identity to its current generational native handle.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="id">The id.</param>
    /// <returns>The native handle.</returns>
    internal ulong Resolve(uint kind, ulong id) => id == 0 ? 0 : _resources[new(kind, id)].Handle;

    /// <summary>Commits ownership after a complete native scene publication.</summary>
    /// <param name="oldResources">The old resources.</param>
    /// <param name="newResources">The new resources.</param>
    internal void Commit(HashSet<NativeResourceKey> oldResources, HashSet<NativeResourceKey> newResources)
    {
        foreach (var key in newResources)
        {
            if (!oldResources.Contains(key))
            {
                _resources[key].Users = checked(_resources[key].Users + 1);
            }
        }

        foreach (var key in oldResources)
        {
            if (!newResources.Contains(key))
            {
                _resources[key].Users--;
            }
        }

        PruneUnused();
    }

    /// <summary>Releases resource payloads whose last viewport has detached.</summary>
    internal void PruneUnused()
    {
        var candidates = new KeyValuePair<NativeResourceKey, NativeResourceState>[_resources.Count];
        var index = 0;
        foreach (var pair in _resources)
        {
            candidates[index] = pair;
            index++;
        }

        foreach (var pair in candidates)
        {
            if (pair.Value.Users != 0)
            {
                continue;
            }

            if (pair.Value.Handle != 0)
            {
                ViewportPackets.RequireSuccess(api.ReleaseResource(context, pair.Value.Handle), "resource retirement");
            }

            _ = _resources.Remove(pair.Key);
        }
    }

    /// <summary>Finds or creates the persistent native state for one managed resource identity.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The operation result.</returns>
    private NativeResourceState GetOrCreate(NativeResourceKey key)
    {
        ref var state = ref CollectionsMarshal.GetValueRefOrAddDefault(_resources, key, out _);
        state ??= new();
        return state;
    }

    /// <summary>Pins immutable geometry only for the synchronous native upload.</summary>
    /// <param name="resource">The resource.</param>
    /// <param name="state">The state.</param>
    private void UploadMesh(ViewportMeshResource resource, NativeResourceState state)
    {
        using var vertices = resource.Vertices.Pin();
        using var indices = resource.Indices.Pin();
        var descriptor = new NativeMesh
        {
            Header = NativeAbi.Header<NativeMesh>(), Handle = state.Handle, Revision = resource.Revision,
            VertexCount = checked((uint)resource.Vertices.Length), IndexCount = checked((uint)resource.Indices.Length),
            VertexStride = NativeAbi.VertexBytes, NormalMode = resource.NormalMode,
        };
        unsafe
        {
            descriptor.Vertices = checked((ulong)vertices.Pointer);
            descriptor.Indices = checked((ulong)indices.Pointer);
        }

        ViewportPackets.RequireSuccess(api.UploadMesh(context, ref descriptor, out var handle), "mesh upload");
        state.Handle = handle;
        state.Revision = resource.Revision;
    }

    /// <summary>Packs a changed ordered material group for synchronous native upload.</summary>
    /// <param name="resource">The resource.</param>
    /// <param name="state">The state.</param>
    private unsafe void UploadMaterial(ViewportMaterialResource resource, NativeResourceState state)
    {
        var layers = resource.Layers.Span;
        var hasBrush = false;
        var hasTexture = false;
        foreach (var layer in layers)
        {
            hasBrush |= layer.Brush.HasValue;
            hasTexture |= layer.Texture is not null;
        }

        if (hasTexture)
        {
            UploadTexturedMaterial(resource, state);
            return;
        }

        if (!hasBrush)
        {
            UploadLegacyMaterial(resource, state);
            return;
        }

        if (api is not IExtendedMaterialViewportApi extendedApi)
        {
            throw new NotSupportedException("The viewport provider does not support independent material brushes.");
        }

        Span<NativeMaterialLayerExtended> records = layers.Length <= MaximumStackLayers
            ? stackalloc NativeMaterialLayerExtended[layers.Length]
            : new NativeMaterialLayerExtended[layers.Length];
        for (var index = 0; index < layers.Length; index++)
        {
            records[index] = ViewportPackets.ExtendedLayer(in layers[index]);
        }

        fixed (NativeMaterialLayerExtended* address = records)
        {
            var descriptor = new NativeMaterial
            {
                Header = NativeAbi.Header<NativeMaterial>(), Handle = state.Handle, Revision = resource.Revision,
                Layers = checked((ulong)address), LayerCount = checked((uint)records.Length), LayerStride = NativeAbi.ExtendedLayerBytes,
            };
            ViewportPackets.RequireSuccess(extendedApi.UploadMaterialExtended(context, ref descriptor, out var handle), "extended material upload");
            state.Handle = handle;
            state.Revision = resource.Revision;
        }
    }

    /// <summary>Uploads a material whose layers carry images through the managed texture extension.</summary>
    /// <param name="resource">The resource.</param>
    /// <param name="state">The state.</param>
    private void UploadTexturedMaterial(ViewportMaterialResource resource, NativeResourceState state)
    {
        if (api is not ITexturedMaterialViewportApi texturedApi)
        {
            throw new NotSupportedException("The viewport provider does not support textured materials.");
        }

        ViewportPackets.RequireSuccess(texturedApi.UploadTexturedMaterial(context, state.Handle, resource.Revision, resource.Layers, out var handle), "textured material upload");
        state.Handle = handle;
        state.Revision = resource.Revision;
    }

    /// <summary>Uploads the unchanged version-one layer records.</summary>
    /// <param name="resource">The resource.</param>
    /// <param name="state">The state.</param>
    private unsafe void UploadLegacyMaterial(ViewportMaterialResource resource, NativeResourceState state)
    {
        var layers = resource.Layers.Span;
        Span<NativeMaterialLayer> records = layers.Length <= MaximumStackLayers
            ? stackalloc NativeMaterialLayer[layers.Length]
            : new NativeMaterialLayer[layers.Length];
        for (var index = 0; index < layers.Length; index++)
        {
            records[index] = ViewportPackets.Layer(in layers[index]);
        }

        fixed (NativeMaterialLayer* address = records)
        {
            var descriptor = new NativeMaterial
            {
                Header = NativeAbi.Header<NativeMaterial>(), Handle = state.Handle, Revision = resource.Revision,
                Layers = checked((ulong)address), LayerCount = checked((uint)records.Length), LayerStride = NativeAbi.LayerBytes,
            };
            ViewportPackets.RequireSuccess(api.UploadMaterial(context, ref descriptor, out var handle), "material upload");
            state.Handle = handle;
            state.Revision = resource.Revision;
        }
    }
}
