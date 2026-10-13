// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Calls the experimental native adapter.</summary>
internal static partial class NativeMethods
{
    /// <summary>Initializes static members of the <see cref="NativeMethods"/> class.</summary>
    static NativeMethods() => NativeLibrary.SetDllImportResolver(typeof(NativeMethods).Assembly, Resolve);

    /// <summary>Calls rpf_servo_abi_version.</summary>
    /// <returns>The native result.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_abi_version")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial uint AbiVersion();

    /// <summary>Calls rpf_servo_event_size.</summary>
    /// <returns>The native result.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_event_size")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial uint EventSize();

    /// <summary>Calls rpf_servo_open.</summary>
    /// <param name="path">The path value.</param>
    /// <param name="length">The length value.</param>
    /// <param name="width">The width value.</param>
    /// <param name="height">The height value.</param>
    /// <param name="handle">The handle value.</param>
    /// <returns>The native result.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_open")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int Open(byte* path, nuint length, uint width, uint height, out ulong handle);

    /// <summary>Calls rpf_servo_close.</summary>
    /// <param name="handle">The handle value.</param>
    /// <returns>The native result.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_close")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Close(ulong handle);

    /// <summary>Calls rpf_servo_load.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="url">The url value.</param>
    /// <param name="length">The length value.</param>
    /// <returns>The native result.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_load")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int Load(ulong handle, byte* url, nuint length);

    /// <summary>Calls rpf_servo_pump.</summary>
    /// <param name="handle">The handle value.</param>
    /// <returns>The native result.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_pump")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Pump(ulong handle);

    /// <summary>Calls rpf_servo_next_event.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="version">The version value.</param>
    /// <param name="size">The size value.</param>
    /// <param name="packet">The packet value.</param>
    /// <returns>The native result.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_next_event")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int NextEvent(ulong handle, uint version, uint size, out NativeEvent packet);

    /// <summary>Calls rpf_servo_copy_frame.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="destination">The destination value.</param>
    /// <param name="capacity">The capacity value.</param>
    /// <param name="written">The written value.</param>
    /// <returns>The native result.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_copy_frame")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int CopyFrame(ulong handle, byte* destination, nuint capacity, out nuint written);

    /// <summary>Calls rpf_servo_last_error.</summary>
    /// <param name="destination">The destination value.</param>
    /// <param name="capacity">The capacity value.</param>
    /// <returns>The native result.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_last_error")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial nuint LastError(byte* destination, nuint capacity);

    /// <summary>Resolves the adapter beside its managed assembly.</summary>
    /// <param name="libraryName">The requested library.</param>
    /// <param name="assembly">The owning assembly.</param>
    /// <param name="searchPath">The fallback search flags.</param>
    /// <returns>A loaded library, or zero for normal runtime resolution.</returns>
    private static nint Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (libraryName != "rpf_servo")
        {
            return 0;
        }

        var directory = Path.GetDirectoryName(assembly.Location);
        if (string.IsNullOrEmpty(directory))
        {
            return 0;
        }

        var unixFilename = OperatingSystem.IsMacOS() ? "librpf_servo.dylib" : "librpf_servo.so";
        var filename = OperatingSystem.IsWindows() ? "rpf_servo.dll" : unixFilename;
        var path = Path.Combine(directory, filename);
        return File.Exists(path) && NativeLibrary.TryLoad(path, out var handle) ? handle : 0;
    }
}
