// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust;

/// <summary>Implements the real native call boundary.</summary>
internal sealed class NativeViewportApi : INativeViewportApi
{
    /// <inheritdoc/>
    public int DefaultContext(out NativeContext descriptor) => NativeMethods.DefaultContext(out descriptor);

    /// <inheritdoc/>
    public int CreateContext(ref NativeContext descriptor, out ulong context) => NativeMethods.CreateContext(ref descriptor, out context);

    /// <inheritdoc/>
    public int DestroyContext(ulong context) => NativeMethods.DestroyContext(context);

    /// <inheritdoc/>
    public int Capabilities(ulong context, out NativeCapabilities capabilities) => NativeMethods.Capabilities(context, out capabilities);

    /// <inheritdoc/>
    public int UploadMesh(ulong context, ref NativeMesh descriptor, out ulong handle) => NativeMethods.UploadMesh(context, ref descriptor, out handle);

    /// <inheritdoc/>
    public int UploadMaterial(ulong context, ref NativeMaterial descriptor, out ulong handle) => NativeMethods.UploadMaterial(context, ref descriptor, out handle);

    /// <inheritdoc/>
    public int ReleaseResource(ulong context, ulong handle) => NativeMethods.ReleaseResource(context, handle);

    /// <inheritdoc/>
    public int SetViewport(ulong context, ref NativeViewport descriptor, out ulong handle) => NativeMethods.SetViewport(context, ref descriptor, out handle);

    /// <inheritdoc/>
    public int ReleaseViewport(ulong context, ulong handle) => NativeMethods.ReleaseViewport(context, handle);

    /// <inheritdoc/>
    public int SetCamera(ulong context, ref NativeCamera descriptor) => NativeMethods.SetCamera(context, ref descriptor);

    /// <inheritdoc/>
    public int SetLights(ulong context, ref NativeLights descriptor) => NativeMethods.SetLights(context, ref descriptor);

    /// <inheritdoc/>
    public int SceneDelta(ulong context, ref NativeSceneDelta descriptor) => NativeMethods.SceneDelta(context, ref descriptor);

    /// <inheritdoc/>
    public int Render(ulong context, ulong viewport, out ulong frame) => NativeMethods.Render(context, viewport, out frame);

    /// <inheritdoc/>
    public int AcquireImage(ulong context, ulong frame, uint waitMilliseconds, out NativeImage image) => NativeMethods.AcquireImage(context, frame, waitMilliseconds, out image);

    /// <inheritdoc/>
    public int ReleaseFrame(ulong context, ulong frame) => NativeMethods.ReleaseFrame(context, frame);

    /// <inheritdoc/>
    public int Poll(ulong context) => NativeMethods.Poll(context);
}
