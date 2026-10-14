// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust;

/// <summary>Packs only changed instances and keeps immutable geometry buffers pinned during synchronous uploads.</summary>
internal sealed partial class NativeViewportScene
{
    /// <summary>Transfers only changed instances and removals as one native scene delta.</summary>
    /// <param name="snapshot">The snapshot.</param>
    private unsafe void SetInstances(ViewportSceneSnapshot snapshot)
    {
        var records = snapshot.Instances.Span;
        var desired = new Dictionary<ulong, ViewportInstance>(records.Length);
        var upserts = new List<NativeInstance>();
        foreach (var record in records)
        {
            desired.Add(record.Id, record);
            if (!_instances.TryGetValue(record.Id, out var old) || old != record)
            {
                upserts.Add(ToInstance(in record));
            }
        }

        var removals = new List<NativeRemoval>();
        foreach (var record in _instances.Values)
        {
            if (!desired.ContainsKey(record.Id))
            {
                removals.Add(new() { Id = record.Id, Revision = checked(record.Revision + 1) });
            }
        }

        var added = CollectionsMarshal.AsSpan(upserts);
        var removed = CollectionsMarshal.AsSpan(removals);
        fixed (NativeInstance* upsertAddress = added)
        {
            fixed (NativeRemoval* removalAddress = removed)
            {
                var delta = new NativeSceneDelta
                {
                    Header = NativeAbi.Header<NativeSceneDelta>(), Viewport = _viewport, Revision = snapshot.SceneRevision,
                    Upserts = checked((ulong)upsertAddress), Removals = checked((ulong)removalAddress),
                    UpsertCount = checked((uint)upserts.Count), UpsertStride = NativeAbi.InstanceBytes,
                    RemovalCount = checked((uint)removals.Count), RemovalStride = NativeAbi.RemovalBytes,
                };
                ViewportPackets.RequireSuccess(api.SceneDelta(context, ref delta), "instance delta");
            }
        }

        _instances.Clear();
        foreach (var pair in desired)
        {
            _instances.Add(pair.Key, pair.Value);
        }
    }

    /// <summary>Resolves persistent native resource handles for one prepared instance.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The operation result.</returns>
    private NativeInstance ToInstance(in ViewportInstance record) => new()
    {
        Id = record.Id, Revision = record.Revision,
        Mesh = resources.Resolve(NativeResourceCache.MeshKind, record.MeshId),
        FrontMaterial = resources.Resolve(NativeResourceCache.MaterialKind, record.FrontMaterialId),
        BackMaterial = resources.Resolve(NativeResourceCache.MaterialKind, record.BackMaterialId),
        Flags = 1, FrontFacePolicy = 0, World = ViewportPackets.Matrix(record.World),
    };

    /// <summary>Transfers changed immutable world-space light records.</summary>
    /// <param name="snapshot">The snapshot.</param>
    private unsafe void SetLights(ViewportSceneSnapshot snapshot)
    {
        var lights = snapshot.Lights.Span;
        var records = new NativeLight[lights.Length];
        for (var index = 0; index < records.Length; index++)
        {
            records[index] = ViewportPackets.Light(in lights[index]);
        }

        fixed (NativeLight* address = records)
        {
            var descriptor = new NativeLights
            {
                Header = NativeAbi.Header<NativeLights>(), Viewport = _viewport, Revision = snapshot.SceneRevision,
                Lights = checked((ulong)address), Count = checked((uint)records.Length), Stride = NativeAbi.LightBytes,
            };
            ViewportPackets.RequireSuccess(api.SetLights(context, ref descriptor), "light update");
        }
    }
}
