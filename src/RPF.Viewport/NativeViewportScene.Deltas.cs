// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport;

/// <summary>Packs only changed instances and keeps immutable geometry buffers pinned during synchronous uploads.</summary>
internal sealed partial class NativeViewportScene
{
    /// <summary>Transfers only changed instances and removals as one native scene delta.</summary>
    /// <param name="snapshot">The snapshot.</param>
    private unsafe void SetInstances(ViewportSceneSnapshot snapshot)
    {
        var records = snapshot.Instances.Span;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(records.Length, checked((int)NativeInstance.MaximumOrder + 1));
        var desired = new Dictionary<ulong, ViewportInstance>(records.Length);
        var upserts = new List<NativeInstance>();
        uint position = 0;
        foreach (var record in records)
        {
            desired.Add(record.Id, record);
            if (!_instances.TryGetValue(record.Id, out var old) || old != record ||
                !_instancePositions.TryGetValue(record.Id, out var previousPosition) || previousPosition != position)
            {
                upserts.Add(ToInstance(in record, position, snapshot.SceneRevision));
            }

            position++;
        }

        var removals = new List<NativeRemoval>();
        foreach (var record in _instances.Values)
        {
            if (!desired.ContainsKey(record.Id))
            {
                removals.Add(new() { Id = record.Id, Revision = snapshot.SceneRevision });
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
        _instancePositions.Clear();
        position = 0;
        foreach (var record in records)
        {
            _instances.Add(record.Id, record);
            _instancePositions.Add(record.Id, position);
            position++;
        }
    }

    /// <summary>Resolves persistent native resource handles for one prepared instance.</summary>
    /// <param name="record">The record.</param>
    /// <param name="position">The scene traversal position.</param>
    /// <param name="revision">The current scene revision.</param>
    /// <returns>The operation result.</returns>
    private NativeInstance ToInstance(in ViewportInstance record, uint position, ulong revision) => new()
    {
        Id = record.Id, Revision = revision,
        Mesh = resources.Resolve(NativeResourceCache.MeshKind, record.MeshId),
        FrontMaterial = resources.Resolve(NativeResourceCache.MaterialKind, record.FrontMaterialId),
        BackMaterial = resources.Resolve(NativeResourceCache.MaterialKind, record.BackMaterialId),
        Flags = NativeInstance.ExplicitOrderFlag | (position << 1) | 1, FrontFacePolicy = 0, World = ViewportPackets.Matrix(record.World),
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
