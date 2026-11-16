// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>Viewport, camera, light, scene and frame operations.</summary>
internal sealed partial class ViewportContext
{
    /// <summary>The bytes charged per instance or removal while a scene change is validated.</summary>
    private const ulong ValidationBytes = 32;

    /// <summary>Creates a viewport or updates the size and clear colour of an existing one.</summary>
    /// <param name="description">The viewport record.</param>
    /// <returns>The viewport handle.</returns>
    internal ulong SetViewport(NativeViewport description)
    {
        ViewportValidation.RequireHeader<NativeViewport>(description.Header);
        ViewportValidation.RequireColor(description.Clear, false);
        ViewportStatusException.Require(
            description.Reserved0 == 0 && description.Reserved1 == 0
            && description.Width <= _config.MaxViewportDimension && description.Height <= _config.MaxViewportDimension,
            ViewportStatus.InvalidArgument);
        var existing = description.Handle == 0 ? null : FindViewport(description.Handle);
        ViewportValidation.RequireNewer(description.Revision, existing?.Revision ?? 0);
        ViewportStatusException.Require(existing is not null || _viewports.Count < _config.MaxViewports, ViewportStatus.BudgetExceeded);
        var targets = ResolveTargets(existing, description);
        if (existing is not null)
        {
            existing.Targets = targets;
            existing.Revision = description.Revision;
            existing.Clear = description.Clear;
            return description.Handle;
        }

        return AddViewport(description, targets);
    }

    /// <summary>Releases a viewport and its scene.</summary>
    /// <param name="handle">The viewport handle.</param>
    internal void ReleaseViewport(ulong handle)
    {
        ViewportStatusException.Require(_viewports.Remove(handle, out var viewport), ViewportStatus.StaleHandle);
        viewport!.Dispose();
    }

    /// <summary>Sets a viewport's camera.</summary>
    /// <param name="description">The camera record.</param>
    internal void SetCamera(NativeCamera description)
    {
        ViewportValidation.RequireHeader<NativeCamera>(description.Header);
        var viewport = FindViewport(description.Viewport);
        ViewportValidation.RequireNewer(description.Revision, viewport.CameraRevision);
        var view = MatrixConversion.ToRowMajor(description.View);
        var projection = MatrixConversion.ToRowMajor(description.Projection);
        ViewportValidation.RequireMatrix(view);
        ViewportValidation.RequireMatrix(projection);
        var inverse = ViewportMath.AffineInverse(view);
        ViewportValidation.RequireMatrix(inverse);
        var combined = ViewportMath.Multiply(view, projection);
        ViewportMath.RequireNarrowable(combined);
        var eye = new Vector3((float)inverse[ViewportMath.TranslationX], (float)inverse[ViewportMath.TranslationY], (float)inverse[ViewportMath.TranslationZ]);
        viewport.SetCamera(combined, eye, ViewportMath.Determinant3(view) < 0, description.Revision);
    }

    /// <summary>Replaces a viewport's lights.</summary>
    /// <param name="description">The lights record.</param>
    internal void SetLights(NativeLights description)
    {
        ViewportValidation.RequireHeader<NativeLights>(description.Header);
        var viewport = FindViewport(description.Viewport);
        ViewportValidation.RequireNewer(description.Revision, viewport.LightRevision);
        ViewportStatusException.Require(description.Count <= _config.MaxLights, ViewportStatus.BudgetExceeded);
        var lights = ViewportValidation.ReadArray<NativeLight>(description.Lights, description.Count, description.Stride, sizeof(float));
        var values = new LightValues[lights.Length];
        for (var i = 0; i < lights.Length; i++)
        {
            values[i] = LightValues.From(lights[i]);
        }

        viewport.SetLights(values, description.Revision);
    }

    /// <summary>Applies a batch of scene upserts and removals atomically.</summary>
    /// <param name="description">The scene change record.</param>
    internal void ApplySceneDelta(NativeSceneDelta description)
    {
        ViewportValidation.RequireHeader<NativeSceneDelta>(description.Header);
        var viewport = FindViewport(description.Viewport);
        ViewportValidation.RequireNewer(description.Revision, viewport.SceneRevision);
        ViewportStatusException.Require(description.UpsertCount <= _config.MaxInstances && description.RemovalCount <= _config.MaxInstances, ViewportStatus.BudgetExceeded);
        var upserts = ViewportValidation.ReadArray<NativeInstance>(description.Upserts, description.UpsertCount, description.UpsertStride, sizeof(ulong));
        var removals = ViewportValidation.ReadArray<NativeRemoval>(description.Removals, description.RemovalCount, description.RemovalStride, sizeof(ulong));
        foreach (var upsert in upserts)
        {
            ValidateUpsert(viewport, upsert);
        }

        foreach (var removal in removals)
        {
            ViewportStatusException.Require(removal.Id != 0, ViewportStatus.InvalidArgument);
            ViewportValidation.RequireNewer(removal.Revision, viewport.RevisionOf(removal.Id));
        }

        using var validation = _budget.Reserve(((ulong)upserts.Length + (ulong)removals.Length) * ValidationBytes);
        RequireDistinctIdentities(upserts, removals);
        RequireSceneCounts(viewport, upserts, removals);
        var candidates = BuildInstances(upserts);
        CommitScene(viewport, candidates, removals);
        viewport.SceneRevision = description.Revision;
    }

    /// <summary>Renders a viewport into a free slot.</summary>
    /// <param name="handle">The viewport handle.</param>
    /// <returns>The frame handle.</returns>
    internal ulong Render(ulong handle)
    {
        ViewportStatusException.Require(_frames.Count < (int)(_config.MaxViewports * _config.ReadbackSlotsPerViewport), ViewportStatus.Busy);
        var viewport = FindViewport(handle);
        ViewportStatusException.Require(viewport.CameraRevision != 0, ViewportStatus.MissingResource);
        var targets = viewport.Targets;
        ViewportStatusException.Require(targets is not null, ViewportStatus.Unsupported);
        var draws = CollectDraws(viewport);
        var frame = _handles.Mint(FrameKind);
        var slot = targets!.Claim();
        try
        {
            var renderer = new FrameRenderer(viewport, targets, slot);
            renderer.Clear();
            foreach (var draw in draws)
            {
                renderer.Draw(draw);
            }
        }
        catch
        {
            slot.Busy = false;
            throw;
        }

        targets.Retain();
        _frames[frame] = new(handle, (viewport.SceneRevision, viewport.CameraRevision, viewport.LightRevision), targets, slot, OwnerThread, _config.MaxWaitMilliseconds);
        _rendered++;
        _draws += (ulong)draws.Count;
        return frame;
    }

    /// <summary>Requires that no object appears twice in a batch.</summary>
    /// <param name="upserts">The upserts.</param>
    /// <param name="removals">The removals.</param>
    private static void RequireDistinctIdentities(ReadOnlySpan<NativeInstance> upserts, ReadOnlySpan<NativeRemoval> removals)
    {
        var identities = new HashSet<ulong>(upserts.Length + removals.Length);
        foreach (var upsert in upserts)
        {
            ViewportStatusException.Require(identities.Add(upsert.Id), ViewportStatus.InvalidArgument);
        }

        foreach (var removal in removals)
        {
            ViewportStatusException.Require(identities.Add(removal.Id), ViewportStatus.InvalidArgument);
        }
    }

    /// <summary>Orders explicit scene positions before legacy identity-ordered instances.</summary>
    /// <param name="left">The first instance.</param>
    /// <param name="right">The second instance.</param>
    /// <returns>The ordering comparison.</returns>
    private static int CompareDrawOrder(SceneInstance left, SceneInstance right)
    {
        if (left.HasExplicitOrder != right.HasExplicitOrder)
        {
            return left.HasExplicitOrder ? -1 : 1;
        }

        if (left.HasExplicitOrder)
        {
            var order = left.Order.CompareTo(right.Order);
            if (order != 0)
            {
                return order;
            }
        }

        return left.Record.Id.CompareTo(right.Record.Id);
    }

    /// <summary>Applies validated changes to a viewport.</summary>
    /// <param name="viewport">The viewport.</param>
    /// <param name="candidates">The new instances.</param>
    /// <param name="removals">The removals.</param>
    private static void CommitScene(ViewportState viewport, List<SceneInstance> candidates, ReadOnlySpan<NativeRemoval> removals)
    {
        foreach (var removal in removals)
        {
            if (viewport.Instances.Remove(removal.Id, out var removed))
            {
                removed.Dispose();
            }

            viewport.Tombstones[removal.Id] = removal.Revision;
        }

        foreach (var candidate in candidates)
        {
            var id = candidate.Record.Id;
            _ = viewport.Tombstones.Remove(id);
            if (viewport.Instances.Remove(id, out var replaced))
            {
                replaced.Dispose();
            }

            viewport.Instances[id] = candidate;
        }
    }

    /// <summary>Builds instances for validated upserts, disposing any built so far if one fails.</summary>
    /// <param name="upserts">The upserts.</param>
    /// <returns>The instances.</returns>
    private List<SceneInstance> BuildInstances(ReadOnlySpan<NativeInstance> upserts)
    {
        var candidates = new List<SceneInstance>(upserts.Length);
        try
        {
            foreach (var upsert in upserts)
            {
                candidates.Add(SceneInstance.Create(upsert, _budget));
            }
        }
        catch
        {
            foreach (var instance in candidates)
            {
                instance.Dispose();
            }

            throw;
        }

        return candidates;
    }

    /// <summary>Adds a viewport that does not exist yet.</summary>
    /// <param name="description">The viewport record.</param>
    /// <param name="targets">The targets the new viewport takes ownership of; may be null.</param>
    /// <returns>The viewport handle.</returns>
    private ulong AddViewport(NativeViewport description, RenderTargets? targets)
    {
        BudgetCharge charge;
        try
        {
            charge = _budget.Reserve(ViewportState.RecordBytes(_config.MaxLights));
        }
        catch
        {
            targets?.Release();
            throw;
        }

        var handle = _handles.Mint(ViewportKind);
        _viewports[handle] = new(description.Revision, description.Clear, targets, charge);
        return handle;
    }

    /// <summary>Finds a viewport.</summary>
    /// <param name="handle">The viewport handle.</param>
    /// <returns>The viewport.</returns>
    private ViewportState FindViewport(ulong handle)
    {
        ViewportStatusException.Require(_viewports.TryGetValue(handle, out var viewport), ViewportStatus.StaleHandle);
        return viewport!;
    }

    /// <summary>Chooses the targets for a viewport description: keep, replace or none.</summary>
    /// <param name="existing">The viewport being updated, or null for a new one.</param>
    /// <param name="description">The description.</param>
    /// <returns>The targets the viewport should own.</returns>
    private RenderTargets? ResolveTargets(ViewportState? existing, NativeViewport description)
    {
        var current = existing?.Targets;
        if (current is not null && current.Width == description.Width && current.Height == description.Height)
        {
            return current;
        }

        var created = description.Width == 0 || description.Height == 0
            ? null
            : RenderTargets.Create(_budget, checked((int)description.Width), checked((int)description.Height), checked((int)_config.ReadbackSlotsPerViewport));
        current?.Release();
        return created;
    }

    /// <summary>Checks one upsert against the viewport's history and the uploaded resources.</summary>
    /// <param name="viewport">The viewport.</param>
    /// <param name="upsert">The record.</param>
    private void ValidateUpsert(ViewportState viewport, NativeInstance upsert)
    {
        SceneInstance.ValidateScalars(upsert);
        if ((upsert.Flags & NativeInstance.ExplicitOrderFlag) != 0)
        {
            ViewportStatusException.Require(((upsert.Flags & ~NativeInstance.ExplicitOrderFlag) >> 1) < _config.MaxInstances, ViewportStatus.InvalidArgument);
        }

        ViewportValidation.RequireNewer(upsert.Revision, viewport.RevisionOf(upsert.Id));
        _ = SceneInstance.ReadWorld(upsert);
        ViewportStatusException.Require(
            _meshes.ContainsKey(upsert.Mesh)
            && (upsert.FrontMaterial == 0 || _materials.ContainsKey(upsert.FrontMaterial))
            && (upsert.BackMaterial == 0 || _materials.ContainsKey(upsert.BackMaterial)),
            ViewportStatus.MissingResource);
    }

    /// <summary>Requires the scene to stay within the instance limit after the batch.</summary>
    /// <param name="viewport">The viewport.</param>
    /// <param name="upserts">The upserts.</param>
    /// <param name="removals">The removals.</param>
    private void RequireSceneCounts(ViewportState viewport, ReadOnlySpan<NativeInstance> upserts, ReadOnlySpan<NativeRemoval> removals)
    {
        var instances = viewport.Instances.Count;
        var tombstones = viewport.Tombstones.Count;
        foreach (var upsert in upserts)
        {
            instances += viewport.Instances.ContainsKey(upsert.Id) ? 0 : 1;
            tombstones -= viewport.Tombstones.ContainsKey(upsert.Id) ? 1 : 0;
        }

        foreach (var removal in removals)
        {
            instances -= viewport.Instances.ContainsKey(removal.Id) ? 1 : 0;
            tombstones += viewport.Tombstones.ContainsKey(removal.Id) ? 0 : 1;
        }

        ViewportStatusException.Require(instances <= _config.MaxInstances && tombstones <= _config.MaxInstances, ViewportStatus.BudgetExceeded);
    }

    /// <summary>Resolves the visible instances of a viewport in a stable order.</summary>
    /// <param name="viewport">The viewport.</param>
    /// <returns>The draws, ordered by explicit scene position or legacy object identity.</returns>
    private List<DrawItem> CollectDraws(ViewportState viewport)
    {
        var instances = new List<SceneInstance>(viewport.Instances.Values);
        instances.Sort(CompareDrawOrder);
        var draws = new List<DrawItem>(instances.Count);
        foreach (var instance in instances)
        {
            if (instance.Visible)
            {
                draws.Add(new(_meshes[instance.Record.Mesh], MaterialFor(instance.Record.FrontMaterial), MaterialFor(instance.Record.BackMaterial), instance));
            }
        }

        return draws;
    }

    /// <summary>Resolves a material handle; zero means the side draws nothing.</summary>
    /// <param name="handle">The material handle.</param>
    /// <returns>The shading inputs.</returns>
    private MaterialValues[] MaterialFor(ulong handle)
    {
        if (handle == 0)
        {
            return [];
        }

        ViewportStatusException.Require(_materials.TryGetValue(handle, out var material), ViewportStatus.MissingResource);
        return material!.Values;
    }
}
