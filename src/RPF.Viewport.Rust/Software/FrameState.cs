// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>A finished frame whose pixels the caller may lease until it releases the frame.</summary>
internal sealed class FrameState
{
    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The targets this frame holds a reference to.</summary>
    private readonly RenderTargets _targets;

    /// <summary>The slot holding the pixels.</summary>
    private readonly FrameSlot _slot;

    /// <summary>The viewport the frame was rendered from.</summary>
    private readonly ulong _viewport;

    /// <summary>The scene revision at render time.</summary>
    private readonly ulong _sceneRevision;

    /// <summary>The camera revision at render time.</summary>
    private readonly ulong _cameraRevision;

    /// <summary>The light revision at render time.</summary>
    private readonly ulong _lightRevision;

    /// <summary>Initializes a new instance of the <see cref="FrameState"/> class.</summary>
    /// <param name="viewport">The viewport handle.</param>
    /// <param name="revisions">The scene, camera and light revisions.</param>
    /// <param name="targets">The targets, retained for the life of the frame.</param>
    /// <param name="slot">The claimed slot.</param>
    /// <param name="ownerThread">The managed thread that may release the frame.</param>
    /// <param name="maximumWait">The longest wait a caller may request when acquiring the image.</param>
    internal FrameState(ulong viewport, (ulong Scene, ulong Camera, ulong Light) revisions, RenderTargets targets, FrameSlot slot, int ownerThread, uint maximumWait)
    {
        _viewport = viewport;
        _sceneRevision = revisions.Scene;
        _cameraRevision = revisions.Camera;
        _lightRevision = revisions.Light;
        _targets = targets;
        _slot = slot;
        OwnerThread = ownerThread;
        MaximumWait = maximumWait;
    }

    /// <summary>Gets the managed thread that may release the frame.</summary>
    internal int OwnerThread { get; }

    /// <summary>Gets the longest wait a caller may request when acquiring the image, in milliseconds.</summary>
    internal uint MaximumWait { get; }

    /// <summary>Describes the frame's pixels.</summary>
    /// <param name="handle">The frame handle.</param>
    /// <returns>The image lease record.</returns>
    internal NativeImage ToImage(ulong handle) => new()
    {
        Header = NativeAbi.Header<NativeImage>(),
        Frame = handle,
        Viewport = _viewport,
        SceneRevision = _sceneRevision,
        CameraRevision = _cameraRevision,
        LightRevision = _lightRevision,
        Pixels = _slot.Address,
        ByteLength = (ulong)_slot.Pixels.Length,
        Width = (uint)_targets.Width,
        Height = (uint)_targets.Height,
        RowBytes = (uint)(_targets.Width * BytesPerPixel),
    };

    /// <summary>Frees the slot and drops the frame's reference to the targets.</summary>
    internal void Release()
    {
        _slot.Busy = false;
        _targets.Release();
    }
}
