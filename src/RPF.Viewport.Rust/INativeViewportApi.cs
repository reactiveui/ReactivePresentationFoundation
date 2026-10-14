// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust;

/// <summary>Provides an injectable native call boundary; every operation requires the actor thread.</summary>
internal interface INativeViewportApi
{
    /// <summary>Performs the native DefaultContext operation.</summary>
    /// <param name="descriptor">The native descriptor field.</param>
    /// <returns>The signed version-one status.</returns>
    int DefaultContext(out NativeContext descriptor);

    /// <summary>Performs the native CreateContext operation.</summary>
    /// <param name="descriptor">The native descriptor field.</param>
    /// <param name="context">The native context field.</param>
    /// <returns>The signed version-one status.</returns>
    int CreateContext(ref NativeContext descriptor, out ulong context);

    /// <summary>Performs the native DestroyContext operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <returns>The signed version-one status.</returns>
    int DestroyContext(ulong context);

    /// <summary>Performs the native Capabilities operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <param name="capabilities">The native capabilities field.</param>
    /// <returns>The signed version-one status.</returns>
    int Capabilities(ulong context, out NativeCapabilities capabilities);

    /// <summary>Performs the native UploadMesh operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <param name="descriptor">The native descriptor field.</param>
    /// <param name="handle">The native handle field.</param>
    /// <returns>The signed version-one status.</returns>
    int UploadMesh(ulong context, ref NativeMesh descriptor, out ulong handle);

    /// <summary>Performs the native UploadMaterial operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <param name="descriptor">The native descriptor field.</param>
    /// <param name="handle">The native handle field.</param>
    /// <returns>The signed version-one status.</returns>
    int UploadMaterial(ulong context, ref NativeMaterial descriptor, out ulong handle);

    /// <summary>Performs the native ReleaseResource operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <param name="handle">The native handle field.</param>
    /// <returns>The signed version-one status.</returns>
    int ReleaseResource(ulong context, ulong handle);

    /// <summary>Performs the native SetViewport operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <param name="descriptor">The native descriptor field.</param>
    /// <param name="handle">The native handle field.</param>
    /// <returns>The signed version-one status.</returns>
    int SetViewport(ulong context, ref NativeViewport descriptor, out ulong handle);

    /// <summary>Performs the native ReleaseViewport operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <param name="handle">The native handle field.</param>
    /// <returns>The signed version-one status.</returns>
    int ReleaseViewport(ulong context, ulong handle);

    /// <summary>Performs the native SetCamera operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <param name="descriptor">The native descriptor field.</param>
    /// <returns>The signed version-one status.</returns>
    int SetCamera(ulong context, ref NativeCamera descriptor);

    /// <summary>Performs the native SetLights operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <param name="descriptor">The native descriptor field.</param>
    /// <returns>The signed version-one status.</returns>
    int SetLights(ulong context, ref NativeLights descriptor);

    /// <summary>Performs the native SceneDelta operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <param name="descriptor">The native descriptor field.</param>
    /// <returns>The signed version-one status.</returns>
    int SceneDelta(ulong context, ref NativeSceneDelta descriptor);

    /// <summary>Performs the native Render operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <param name="viewport">The native viewport field.</param>
    /// <param name="frame">The native frame field.</param>
    /// <returns>The signed version-one status.</returns>
    int Render(ulong context, ulong viewport, out ulong frame);

    /// <summary>Performs the native AcquireImage operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <param name="frame">The native frame field.</param>
    /// <param name="waitMilliseconds">The native waitMilliseconds field.</param>
    /// <param name="image">The native image field.</param>
    /// <returns>The signed version-one status.</returns>
    int AcquireImage(ulong context, ulong frame, uint waitMilliseconds, out NativeImage image);

    /// <summary>Performs the native ReleaseFrame operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <param name="frame">The native frame field.</param>
    /// <returns>The signed version-one status.</returns>
    int ReleaseFrame(ulong context, ulong frame);

    /// <summary>Performs the native Poll operation.</summary>
    /// <param name="context">The native context field.</param>
    /// <returns>The signed version-one status.</returns>
    int Poll(ulong context);
}
