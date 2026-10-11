// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Tests;

/// <summary>Records immutable packet transfers and independently allocated lease lifetimes.</summary>
internal sealed partial class TestNativeApi
{
    /// <summary>Defines marker mask for the retained viewport.</summary>
    private const int MarkerMask = byte.MaxValue;

    /// <summary>Defines invalid version for the retained viewport.</summary>
    private const uint InvalidVersion = 2;

    /// <inheritdoc/>
    public int UploadMesh(ulong context, ref NativeMesh descriptor, out ulong handle)
    {
        Touch();
        handle = descriptor.Handle == 0 ? IncrementHandle() : descriptor.Handle;
        _ = Interlocked.Increment(ref _meshUploads);
        return NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public int UploadMaterial(ulong context, ref NativeMaterial descriptor, out ulong handle)
    {
        Touch();
        handle = descriptor.Handle == 0 ? IncrementHandle() : descriptor.Handle;
        _ = Interlocked.Increment(ref _materialUploads);
        if (Interlocked.Exchange(ref _preparationFailure, null) is { } failure)
        {
            throw failure;
        }

        return FailMaterial ? NativeFailure : NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public int UploadMaterialExtended(ulong context, ref NativeMaterial descriptor, out ulong handle)
        => UploadMaterial(context, ref descriptor, out handle);

    /// <inheritdoc/>
    public int ReleaseResource(ulong context, ulong handle)
    {
        Touch();
        return NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public int SetViewport(ulong context, ref NativeViewport descriptor, out ulong handle)
    {
        Touch();
        handle = descriptor.Handle == 0 ? IncrementHandle() : descriptor.Handle;
        ref var target = ref CollectionsMarshal.GetValueRefOrAddDefault(_targets, handle, out _);
        target ??= new();
        target.Descriptor = descriptor;
        return NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public int ReleaseViewport(ulong context, ulong handle)
    {
        Touch();
        _ = Interlocked.Increment(ref _retirementAttempts);
        if (Interlocked.Exchange(ref _retirementFailure, null) is { } failure)
        {
            throw failure;
        }

        _ = _targets.Remove(handle);
        return NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public int SetCamera(ulong context, ref NativeCamera descriptor)
    {
        Touch();
        if (Interlocked.Exchange(ref _cameraFailure, null) is { } failure)
        {
            throw failure;
        }

        _targets[descriptor.Viewport].CameraRevision = descriptor.Revision;
        Volatile.Write(ref _lastCameraRevision, descriptor.Revision);
        return NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public int SetLights(ulong context, ref NativeLights descriptor)
    {
        Touch();
        _targets[descriptor.Viewport].LightRevision = descriptor.Revision;
        return NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public int SceneDelta(ulong context, ref NativeSceneDelta descriptor)
    {
        Touch();
        _targets[descriptor.Viewport].SceneRevision = descriptor.Revision;
        Volatile.Write(ref _lastUpserts, checked((int)descriptor.UpsertCount));
        return NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public unsafe int Render(ulong context, ulong viewport, out ulong frame)
    {
        Touch();
        var target = _targets[viewport];
        frame = IncrementHandle();
        var bytes = checked((int)(target.Descriptor.Width * target.Descriptor.Height * NativeAbi.PixelBytes));
        var pixels = Marshal.AllocHGlobal(bytes);
        new Span<byte>((void*)pixels, bytes).Fill(checked((byte)(frame & MarkerMask)));
        var image = new NativeImage
        {
            Header = NativeAbi.Header<NativeImage>(), Frame = frame, Viewport = viewport,
            SceneRevision = target.SceneRevision, CameraRevision = target.CameraRevision, LightRevision = target.LightRevision,
            Width = target.Descriptor.Width, Height = target.Descriptor.Height,
            RowBytes = checked(target.Descriptor.Width * NativeAbi.PixelBytes), Pixels = unchecked((ulong)pixels), ByteLength = checked((ulong)bytes),
        };
        _frames[frame] = new(image);
        Volatile.Write(ref _peakFrames, Math.Max(_peakFrames, _frames.Count));
        _ = Interlocked.Increment(ref _renderCalls);
        return NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public int AcquireImage(ulong context, ulong frame, uint waitMilliseconds, out NativeImage image)
    {
        Touch();
        image = default;
        if ((ReadbackReady is { } readiness && !readiness(frame)) || !ReadbackAllowed.IsSet)
        {
            return NativeAbi.Pending;
        }

        if (Interlocked.Exchange(ref _readbackFailure, null) is { } failure)
        {
            throw failure;
        }

        image = _frames[frame].Image;
        if (InvalidImageHeader)
        {
            var header = image.Header;
            header.Version = InvalidVersion;
            image.Header = header;
        }

        return NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public int ReleaseFrame(ulong context, ulong frame)
    {
        Touch();
        if (!_frames.TryRemove(frame, out var allocation))
        {
            return NativeAbi.StaleHandle;
        }

        Marshal.FreeHGlobal(unchecked((nint)allocation.Image.Pixels));
        _ = Interlocked.Increment(ref _releasedFrames);
        return NativeAbi.Ok;
    }
}
