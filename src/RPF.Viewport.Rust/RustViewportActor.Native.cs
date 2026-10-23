// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust;

/// <summary>Ensures every native call, release and context destruction executes on the actor.</summary>
internal sealed partial class RustViewportActor
{
    /// <summary>Requires native depth, indexed geometry, front/back, lights, opaque layers, BGRA leases and persistent resources.</summary>
    private const ulong RequiredCapabilities = 239;

    /// <summary>Tracks the unique native frame owner until its queued release is executed.</summary>
    /// <param name="frame">The frame.</param>
    internal void TrackFrame(ulong frame)
    {
        if (frame != 0 && _frames.Add(frame))
        {
            return;
        }

        throw new InvalidOperationException("The native viewport returned a duplicate or empty frame identity.");
    }

    /// <summary>Queues safe-handle/finalizer release without calling native code on the caller.</summary>
    /// <param name="context">The context.</param>
    /// <param name="frame">The frame.</param>
    /// <returns>Whether ownership transferred to the actor.</returns>
    internal bool EnqueueFrameRelease(ulong context, ulong frame)
    {
        try
        {
            _releases.Enqueue(new(context, frame));
            Wake();
            return true;
        }
        catch (Exception)
        {
            // Safe-handle finalization cannot propagate allocator/runtime failure.
            return false;
        }
    }

    /// <summary>Cancels pending native submission ownership on its actor thread.</summary>
    /// <param name="context">The context.</param>
    /// <param name="frame">The frame.</param>
    internal void ReleaseFrameNow(ulong context, ulong frame)
    {
        ViewportPackets.RequireSuccess(_api!.ReleaseFrame(context, frame), "frame retirement");
        _ = _frames.Remove(frame);
    }

    /// <summary>Creates and validates the native device lazily on its owner thread.</summary>
    private void EnsureContext()
    {
        if (_contextFailure is { } failure)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        if (_context != 0)
        {
            return;
        }

        NativeAbi.ValidateLayouts();
        _api ??= factory();
        ViewportPackets.RequireSuccess(_api.DefaultContext(out var descriptor), "default context configuration");
        NativeAbi.ValidateHeader<NativeContext>(descriptor.Header);
        descriptor.MaxViewports = MaximumSources;
        descriptor.MaxWaitMilliseconds = 0;
        ViewportPackets.RequireSuccess(_api.CreateContext(ref descriptor, out var context), "GPU context creation");
        _context = context;
        _resources = new(_api, context);
        UpdateStatistics();
        var statistics = Statistics;
        if (statistics.DeviceGeneration != 0)
        {
            return;
        }

        throw new InvalidOperationException("The viewport native device generation is invalid.");
    }

    /// <summary>Releases queued independent frames on the native owner thread.</summary>
    private void DrainFrameReleases()
    {
        while (_releases.TryDequeue(out var release))
        {
            try
            {
                ReleaseFrameNow(release.Context, release.Frame);
            }
            catch (Exception error)
            {
                FailContext(error);
            }
        }
    }

    /// <summary>Polls bounded native work and publishes real device errors.</summary>
    private void PollNative()
    {
        if (_context == 0)
        {
            return;
        }

        try
        {
            var status = _api!.Poll(_context);
            if (_retiringContext)
            {
                PollRetiredContext(status);
                return;
            }

            ViewportPackets.RequireSuccess(status, "device poll");
            UpdateStatistics();
        }
        catch (Exception error)
        {
            FailContext(error);
        }
    }

    /// <summary>Validates capabilities and publishes the latest native counters.</summary>
    private void UpdateStatistics()
    {
        ViewportPackets.RequireSuccess(_api!.Capabilities(_context, out var capabilities), "device capabilities");
        NativeAbi.ValidateHeader<NativeCapabilities>(capabilities.Header);
        if ((capabilities.Flags & RequiredCapabilities) != RequiredCapabilities || capabilities.Reserved != 0
            || capabilities.DeviceGeneration == 0 || capabilities.Backend is not (NativeAbi.VulkanBackend or NativeAbi.MetalBackend or NativeAbi.Direct3DBackend or NativeAbi.SoftwareBackend))
        {
            throw new NotSupportedException("The selected viewport device lacks indexed depth rendering and BGRA image leases.");
        }

        if (_deviceGeneration != 0 && _deviceGeneration != capabilities.DeviceGeneration)
        {
            throw new InvalidOperationException("The native viewport device generation changed without retiring its cached handles.");
        }

        _deviceGeneration = capabilities.DeviceGeneration;

        Volatile.Write(ref _statistics, new(
            capabilities.DeviceGeneration,
            capabilities.Backend,
            capabilities.DeviceKind,
            capabilities.ResidentBytes,
            capabilities.SubmittedFrames,
            capabilities.MeshUploadBytes,
            capabilities.RenderedFrames));
    }

    /// <summary>Begins logical native destruction after all managed source targets retire.</summary>
    /// <returns>The operation result.</returns>
    private bool TryDestroyContext()
    {
        if (_context == 0)
        {
            _contextFailure = null;
            return true;
        }

        if (_retiringContext)
        {
            return false;
        }

        try
        {
            var status = _api!.DestroyContext(_context);
            if (status is NativeAbi.Pending or NativeAbi.Busy)
            {
                return false;
            }

            ViewportPackets.RequireSuccess(status, "GPU context destruction");
            _retiringContext = true;
            _resources = null;
            _contextFailure = null;
            return false;
        }
        catch (Exception error)
        {
            FailContext(error);
            return false;
        }
    }

    /// <summary>Keeps the native owner alive until independent image ownership has drained.</summary>
    /// <param name="status">The status.</param>
    private void PollRetiredContext(int status)
    {
        if (status == NativeAbi.Pending || (status == NativeAbi.DeviceLost && _frames.Count != 0))
        {
            return;
        }

        if (_frames.Count != 0 || status is not (NativeAbi.Ok or NativeAbi.StaleHandle))
        {
            ViewportPackets.RequireSuccess(status, "retired device poll");
            return;
        }

        _context = 0;
        _deviceGeneration = 0;
        _retiringContext = false;
        _contextFailure = null;
        Volatile.Write(ref _statistics, new(0, 0, 0, 0, 0, 0, 0));
    }
}
