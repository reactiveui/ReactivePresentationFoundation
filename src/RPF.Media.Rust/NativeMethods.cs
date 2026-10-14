// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Rust;

/// <summary>Blittable calls to the optional native runtime, with no eager library load.</summary>
internal static partial class NativeMethods
{
    /// <summary>The supported native protocol version.</summary>
    internal const uint AbiVersion = 1;

    /// <summary>A successful native operation.</summary>
    internal const uint Ok = 0;

    /// <summary>An empty native event or presentation slot.</summary>
    internal const uint Empty = 1;

    /// <summary>A bounded native queue or lease registry with no available capacity.</summary>
    internal const uint Busy = 2;

    /// <summary>A source identity rejected by native ownership.</summary>
    internal const uint Stale = 4;

    /// <summary>An unsupported native operation.</summary>
    internal const uint Unsupported = 6;

    /// <summary>The first-party native media library identity.</summary>
    private const string LibraryName = "rpf_media";

    /// <summary>Installs restricted resolution for the optional first-party media library.</summary>
    static NativeMethods() => RPF.Internal.NativeLibraryResolver.Initialize(typeof(NativeMethods).Assembly);

    /// <summary>Queries the installed native ABI and codec capabilities.</summary>
    /// <param name="capabilities">The capabilities ABI value.</param>
    /// <returns>The native status identity.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf_media_capabilities")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint Capabilities(ref NativeCapabilities capabilities);

    /// <summary>Creates bounded native session ownership on the calling actor thread.</summary>
    /// <param name="create">The create ABI value.</param>
    /// <param name="handle">The handle ABI value.</param>
    /// <returns>The native status identity.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf_media_create")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint Create(ref NativeCreate create, out ulong handle);

    /// <summary>Submits copied source configuration for asynchronous native opening.</summary>
    /// <param name="handle">The handle ABI value.</param>
    /// <param name="open">The open ABI value.</param>
    /// <returns>The native status identity.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf_media_open")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint Open(ulong handle, ref NativeOpen open);

    /// <summary>Submits one stamped control without waiting for decoder execution.</summary>
    /// <param name="handle">The handle ABI value.</param>
    /// <param name="command">The command ABI value.</param>
    /// <returns>The native status identity.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf_media_command")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint Command(ulong handle, ref NativeCommand command);

    /// <summary>Reads one consistent native state snapshot.</summary>
    /// <param name="handle">The handle ABI value.</param>
    /// <param name="state">The state ABI value.</param>
    /// <returns>The native status identity.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf_media_state")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint State(ulong handle, ref NativeState state);

    /// <summary>Removes one bounded native lifecycle record.</summary>
    /// <param name="handle">The handle ABI value.</param>
    /// <param name="record">The record ABI value.</param>
    /// <returns>The native status identity.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf_media_poll_event")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint PollEvent(ulong handle, ref NativeEvent record);

    /// <summary>Retains the current due native presentation allocation.</summary>
    /// <param name="handle">The handle ABI value.</param>
    /// <param name="frame">The frame ABI value.</param>
    /// <returns>The native status identity.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf_media_acquire_frame")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint AcquireFrame(ulong handle, ref NativeFrame frame);

    /// <summary>Releases an independent allocation even after its source or session closes.</summary>
    /// <param name="session">The session ABI value.</param>
    /// <param name="lease">The lease ABI value.</param>
    /// <returns>The native status identity.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf_media_release_frame")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint ReleaseFrame(ulong session, ulong lease);

    /// <summary>Interrupts native source work without waiting for resource retirement.</summary>
    /// <param name="handle">The handle ABI value.</param>
    /// <returns>The native status identity.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf_media_cancel")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint Cancel(ulong handle);

    /// <summary>Invalidates native session ownership without joining native workers.</summary>
    /// <param name="handle">The handle ABI value.</param>
    /// <returns>The native status identity.</returns>
    [LibraryImport(LibraryName, EntryPoint = "rpf_media_release")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint Release(ulong handle);

    /// <summary>Rejects native failure statuses without exposing source paths.</summary>
    /// <param name="status">The native result.</param>
    /// <param name="operation">The diagnostic operation name.</param>
    internal static void RequireSuccess(uint status, string operation)
    {
        if (status == Ok)
        {
            return;
        }

        throw new InvalidOperationException($"The native media provider rejected {operation} (status {status}).");
    }

    /// <summary>Rejects native packet layouts that do not match the fixed desktop ABI.</summary>
    internal static void ValidateLayouts()
    {
        const int PointerBytes = 8;
        var valid = BitConverter.IsLittleEndian && IntPtr.Size == PointerBytes &&
            Marshal.SizeOf<NativeCapabilities>() == NativeCapabilities.PacketBytes &&
            Marshal.SizeOf<NativeCreate>() == NativeCreate.PacketBytes &&
            Marshal.SizeOf<NativeOpen>() == NativeOpen.PacketBytes &&
            Marshal.SizeOf<NativeCommand>() == NativeCommand.PacketBytes &&
            Marshal.SizeOf<NativeState>() == NativeState.PacketBytes &&
            Marshal.SizeOf<NativeEvent>() == NativeEvent.PacketBytes &&
            Marshal.SizeOf<NativeFrame>() == NativeFrame.PacketBytes;
        if (valid)
        {
            return;
        }

        throw new PlatformNotSupportedException("The media ABI requires matching version-one little-endian 64-bit packet layouts.");
    }
}
