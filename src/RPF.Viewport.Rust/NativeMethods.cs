// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust;

/// <summary>Calls the exact frozen optional native viewport ABI without eager loading.</summary>
internal static partial class NativeMethods
{
    /// <summary>Defines library name for the retained viewport.</summary>
    private const string LibraryName = "rpf_viewport_native";

    /// <summary>Registers the shared resolver without loading the optional native module.</summary>
    static NativeMethods() => RPF.Internal.NativeLibraryResolver.Initialize(typeof(NativeMethods).Assembly);

    /// <summary>Performs the native DefaultContext operation.</summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int DefaultContext(out NativeContext descriptor) => DefaultContextNative(out descriptor);

    /// <summary>Performs the native CreateContext operation.</summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <param name="context">The context.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int CreateContext(ref NativeContext descriptor, out ulong context) => CreateContextNative(ref descriptor, out context);

    /// <summary>Performs the native DestroyContext operation.</summary>
    /// <param name="context">The context.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int DestroyContext(ulong context) => DestroyContextNative(context);

    /// <summary>Performs the native Capabilities operation.</summary>
    /// <param name="context">The context.</param>
    /// <param name="capabilities">The capabilities.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int Capabilities(ulong context, out NativeCapabilities capabilities) => CapabilitiesNative(context, out capabilities);

    /// <summary>Performs the native UploadMesh operation.</summary>
    /// <param name="context">The context.</param>
    /// <param name="descriptor">The descriptor.</param>
    /// <param name="handle">The handle.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int UploadMesh(ulong context, ref NativeMesh descriptor, out ulong handle) => UploadMeshNative(context, ref descriptor, out handle);

    /// <summary>Performs the native UploadMaterial operation.</summary>
    /// <param name="context">The context.</param>
    /// <param name="descriptor">The descriptor.</param>
    /// <param name="handle">The handle.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int UploadMaterial(ulong context, ref NativeMaterial descriptor, out ulong handle) => UploadMaterialNative(context, ref descriptor, out handle);

    /// <summary>Performs the native ReleaseResource operation.</summary>
    /// <param name="context">The context.</param>
    /// <param name="handle">The handle.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int ReleaseResource(ulong context, ulong handle) => ReleaseResourceNative(context, handle);

    /// <summary>Performs the native SetViewport operation.</summary>
    /// <param name="context">The context.</param>
    /// <param name="descriptor">The descriptor.</param>
    /// <param name="handle">The handle.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int SetViewport(ulong context, ref NativeViewport descriptor, out ulong handle) => SetViewportNative(context, ref descriptor, out handle);

    /// <summary>Performs the native ReleaseViewport operation.</summary>
    /// <param name="context">The context.</param>
    /// <param name="handle">The handle.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int ReleaseViewport(ulong context, ulong handle) => ReleaseViewportNative(context, handle);

    /// <summary>Performs the native SetCamera operation.</summary>
    /// <param name="context">The context.</param>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int SetCamera(ulong context, ref NativeCamera descriptor) => SetCameraNative(context, ref descriptor);

    /// <summary>Performs the native SetLights operation.</summary>
    /// <param name="context">The context.</param>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int SetLights(ulong context, ref NativeLights descriptor) => SetLightsNative(context, ref descriptor);

    /// <summary>Performs the native SceneDelta operation.</summary>
    /// <param name="context">The context.</param>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int SceneDelta(ulong context, ref NativeSceneDelta descriptor) => SceneDeltaNative(context, ref descriptor);

    /// <summary>Performs the native Render operation.</summary>
    /// <param name="context">The context.</param>
    /// <param name="viewport">The viewport.</param>
    /// <param name="frame">The frame.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int Render(ulong context, ulong viewport, out ulong frame) => RenderNative(context, viewport, out frame);

    /// <summary>Performs the native AcquireImage operation.</summary>
    /// <param name="context">The context.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="waitMilliseconds">The wait milliseconds.</param>
    /// <param name="image">The image.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int AcquireImage(ulong context, ulong frame, uint waitMilliseconds, out NativeImage image) => AcquireImageNative(context, frame, waitMilliseconds, out image);

    /// <summary>Performs the native ReleaseFrame operation.</summary>
    /// <param name="context">The context.</param>
    /// <param name="frame">The frame.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int ReleaseFrame(ulong context, ulong frame) => ReleaseFrameNative(context, frame);

    /// <summary>Performs the native Poll operation.</summary>
    /// <param name="context">The context.</param>
    /// <returns>The signed version-one status.</returns>
    internal static int Poll(ulong context) => PollNative(context);

    /// <summary>Imports the native DefaultContext entry point.</summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_default_context_desc")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int DefaultContextNative(out NativeContext descriptor);

    /// <summary>Imports the native CreateContext entry point.</summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <param name="context">The context.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_context_create")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int CreateContextNative(ref NativeContext descriptor, out ulong context);

    /// <summary>Imports the native DestroyContext entry point.</summary>
    /// <param name="context">The context.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_context_destroy")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int DestroyContextNative(ulong context);

    /// <summary>Imports the native Capabilities entry point.</summary>
    /// <param name="context">The context.</param>
    /// <param name="capabilities">The capabilities.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_context_capabilities")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int CapabilitiesNative(ulong context, out NativeCapabilities capabilities);

    /// <summary>Imports the native UploadMesh entry point.</summary>
    /// <param name="context">The context.</param>
    /// <param name="descriptor">The descriptor.</param>
    /// <param name="handle">The handle.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_mesh_upload")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int UploadMeshNative(ulong context, ref NativeMesh descriptor, out ulong handle);

    /// <summary>Imports the native UploadMaterial entry point.</summary>
    /// <param name="context">The context.</param>
    /// <param name="descriptor">The descriptor.</param>
    /// <param name="handle">The handle.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_material_upload")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int UploadMaterialNative(ulong context, ref NativeMaterial descriptor, out ulong handle);

    /// <summary>Imports the native ReleaseResource entry point.</summary>
    /// <param name="context">The context.</param>
    /// <param name="handle">The handle.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_resource_release")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int ReleaseResourceNative(ulong context, ulong handle);

    /// <summary>Imports the native SetViewport entry point.</summary>
    /// <param name="context">The context.</param>
    /// <param name="descriptor">The descriptor.</param>
    /// <param name="handle">The handle.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_viewport_set")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int SetViewportNative(ulong context, ref NativeViewport descriptor, out ulong handle);

    /// <summary>Imports the native ReleaseViewport entry point.</summary>
    /// <param name="context">The context.</param>
    /// <param name="handle">The handle.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_viewport_release")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int ReleaseViewportNative(ulong context, ulong handle);

    /// <summary>Imports the native SetCamera entry point.</summary>
    /// <param name="context">The context.</param>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_camera_set")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int SetCameraNative(ulong context, ref NativeCamera descriptor);

    /// <summary>Imports the native SetLights entry point.</summary>
    /// <param name="context">The context.</param>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_lights_set")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int SetLightsNative(ulong context, ref NativeLights descriptor);

    /// <summary>Imports the native SceneDelta entry point.</summary>
    /// <param name="context">The context.</param>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_scene_delta")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int SceneDeltaNative(ulong context, ref NativeSceneDelta descriptor);

    /// <summary>Imports the native Render entry point.</summary>
    /// <param name="context">The context.</param>
    /// <param name="viewport">The viewport.</param>
    /// <param name="frame">The frame.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_render")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int RenderNative(ulong context, ulong viewport, out ulong frame);

    /// <summary>Imports the native AcquireImage entry point.</summary>
    /// <param name="context">The context.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="waitMilliseconds">The wait milliseconds.</param>
    /// <param name="image">The image.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_frame_acquire_image")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int AcquireImageNative(ulong context, ulong frame, uint waitMilliseconds, out NativeImage image);

    /// <summary>Imports the native ReleaseFrame entry point.</summary>
    /// <param name="context">The context.</param>
    /// <param name="frame">The frame.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_frame_release")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int ReleaseFrameNative(ulong context, ulong frame);

    /// <summary>Imports the native Poll entry point.</summary>
    /// <param name="context">The context.</param>
    /// <returns>The signed version-one status.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf3d_poll")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int PollNative(ulong context);
}
