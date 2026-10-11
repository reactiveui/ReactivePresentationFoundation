// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport;

/// <summary>Owns one actor-thread viewport and publishes only complete prepared snapshots.</summary>
/// <param name="actor">The actor.</param>
/// <param name="api">The api.</param>
/// <param name="context">The context.</param>
/// <param name="resources">The resources.</param>
internal sealed partial class NativeViewportScene(SoftwareViewportActor actor, INativeViewportApi api, ulong context, NativeResourceCache resources)
{
    /// <summary>Stores instances for the retained viewport.</summary>
    private readonly Dictionary<ulong, ViewportInstance> _instances = [];

    /// <summary>Stores the prior scene position of each instance.</summary>
    private readonly Dictionary<ulong, uint> _instancePositions = [];

    /// <summary>Stores owned resources for the retained viewport.</summary>
    private HashSet<NativeResourceKey> _ownedResources = [];

    /// <summary>Stores wanted for the retained viewport.</summary>
    private ViewportSceneSnapshot? _wanted;

    /// <summary>Stores viewport for the retained viewport.</summary>
    private ulong _viewport;

    /// <summary>Stores target revision for the retained viewport.</summary>
    private ulong _targetRevision;

    /// <summary>Stores camera revision for the retained viewport.</summary>
    private ulong _cameraRevision;

    /// <summary>Stores scene revision for the retained viewport.</summary>
    private ulong _sceneRevision;

    /// <summary>Stores pending frame for the retained viewport.</summary>
    private ulong _pendingFrame;

    /// <summary>Stores epoch for the retained viewport.</summary>
    private long _epoch;

    /// <summary>Stores the lifetime generation captured for the prepared submission.</summary>
    private long _generation;

    /// <summary>Gets the immutable snapshot whose submitted frame must finish before compatible updates.</summary>
    internal ViewportSceneSnapshot? PendingSnapshot => _pendingFrame == 0 ? null : _wanted;

    /// <summary>Gets the exact prepared request used by native submission and readback.</summary>
    internal SoftwareViewportSession.Work? PreparedWork => _wanted is { } snapshot ? new(false, snapshot, _epoch, _generation) : null;

    /// <summary>Gets the submitted native frame identity before readback or retirement.</summary>
    internal ulong PendingFrame => _pendingFrame;

    /// <summary>Gets whether this scene retains native target or submission work.</summary>
    internal bool IsActive => _viewport != 0 || _pendingFrame != 0;

    /// <summary>Stages changed immutable resources, target, instances, camera and lights.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="epoch">The monotonic request sequence.</param>
    /// <param name="generation">The source lifetime generation.</param>
    internal void Prepare(ViewportSceneSnapshot snapshot, long epoch, long generation)
    {
        CancelPending();
        var sceneChanged = _sceneRevision != snapshot.SceneRevision;
        if (sceneChanged)
        {
            ViewportSnapshotValidation.Validate(snapshot);
        }
        else
        {
            ViewportSnapshotValidation.ValidateCamera(snapshot);
        }

        var owned = sceneChanged ? resources.Prepare(snapshot) : _ownedResources;
        SetTarget(snapshot);
        if (sceneChanged)
        {
            SetInstances(snapshot);
            SetLights(snapshot);
            _sceneRevision = snapshot.SceneRevision;
        }

        if (_cameraRevision != snapshot.CameraRevision)
        {
            var camera = new NativeCamera
            {
                Header = NativeAbi.Header<NativeCamera>(), Viewport = _viewport, Revision = snapshot.CameraRevision,
                View = ViewportPackets.Matrix(snapshot.View), Projection = ViewportPackets.Matrix(snapshot.Projection),
            };
            ViewportPackets.RequireSuccess(api.SetCamera(context, ref camera), "camera update");
            _cameraRevision = snapshot.CameraRevision;
        }

        if (sceneChanged)
        {
            resources.Commit(_ownedResources, owned);
            _ownedResources = owned;
        }

        _wanted = snapshot;
        _epoch = epoch;
        _generation = generation;
    }

    /// <summary>Submits one frame without waiting for GPU completion.</summary>
    internal void Submit()
    {
        if (_wanted is null || _pendingFrame != 0)
        {
            return;
        }

        var status = api.Render(context, _viewport, out var frame);
        if (status == NativeAbi.Busy)
        {
            return;
        }

        ViewportPackets.RequireSuccess(status, "frame submission");
        actor.TrackFrame(frame);
        _pendingFrame = frame;
    }

    /// <summary>Acquires a completed image with zero native wait and preserves its immutable submission identity.</summary>
    /// <returns>The completed lease, submitted snapshot and fences, or no completed frame.</returns>
    internal (NativeViewportFrameLease? Lease, ViewportSceneSnapshot? Snapshot, long Epoch, long Generation) PollFrame()
    {
        if (_pendingFrame == 0)
        {
            return (null, null, _epoch, _generation);
        }

        var status = api.AcquireImage(context, _pendingFrame, 0, out var image);
        if (status == NativeAbi.Pending)
        {
            return (null, null, _epoch, _generation);
        }

        ViewportPackets.RequireSuccess(status, "frame readback");
        ValidateImage(image);
        var lease = NativeViewportFrameLease.Create(actor, context, image);
        var snapshot = _wanted;
        _pendingFrame = 0;
        _wanted = null;
        return (lease, snapshot, _epoch, _generation);
    }

    /// <summary>Detaches native instances and resources while outstanding frame leases remain independently valid.</summary>
    internal void Close()
    {
        CancelPending();
        if (_viewport != 0)
        {
            ViewportPackets.RequireSuccess(api.ReleaseViewport(context, _viewport), "viewport retirement");
            _viewport = 0;
        }

        resources.Commit(_ownedResources, []);
        _ownedResources = [];
        _instances.Clear();
        _instancePositions.Clear();
        _wanted = null;
        _targetRevision = 0;
        _cameraRevision = 0;
        _sceneRevision = 0;
    }

    /// <summary>Cancels the outstanding frame through its native owner.</summary>
    private void CancelPending()
    {
        if (_pendingFrame == 0)
        {
            return;
        }

        actor.ReleaseFrameNow(context, _pendingFrame);
        _pendingFrame = 0;
    }

    /// <summary>Updates target dimensions only when the target revision changes.</summary>
    /// <param name="snapshot">The snapshot.</param>
    private void SetTarget(ViewportSceneSnapshot snapshot)
    {
        if (_targetRevision == snapshot.TargetRevision)
        {
            return;
        }

        var target = new NativeViewport
        {
            Header = NativeAbi.Header<NativeViewport>(), Handle = _viewport, Revision = snapshot.TargetRevision,
            Width = checked((uint)snapshot.PixelWidth), Height = checked((uint)snapshot.PixelHeight),
        };
        ViewportPackets.RequireSuccess(api.SetViewport(context, ref target, out var handle), "viewport target update");
        _viewport = handle;
        _targetRevision = snapshot.TargetRevision;
    }

    /// <summary>Rejects image metadata from a stale or mismatched scene generation.</summary>
    /// <param name="image">The image.</param>
    private void ValidateImage(NativeImage image)
    {
        if (image.Frame == _pendingFrame && image.Viewport == _viewport && _wanted is not null
            && image.SceneRevision == _wanted.SceneRevision && image.CameraRevision == _wanted.CameraRevision
            && image.LightRevision == _wanted.SceneRevision && image.Width == _wanted.PixelWidth && image.Height == _wanted.PixelHeight)
        {
            return;
        }

        throw new InvalidOperationException("The native viewport returned a mismatched frame generation or snapshot revision.");
    }
}
