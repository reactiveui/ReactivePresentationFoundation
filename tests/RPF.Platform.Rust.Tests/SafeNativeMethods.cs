// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust.Tests;

/// <summary>Calls algorithm adapters in the separate native test library.</summary>
internal static partial class SafeNativeMethods
{
    /// <summary>Registers the resolver for the separate test library.</summary>
    static SafeNativeMethods() => NativeLibrary.SetDllImportResolver(typeof(SafeNativeMethods).Assembly, Resolve);

    /// <summary>Normalizes input while preserving signed fractional units across calls.</summary>
    /// <param name="unit">One for lines or two for pixels.</param>
    /// <param name="horizontal">The horizontal input units.</param>
    /// <param name="vertical">The vertical input units.</param>
    /// <param name="horizontalRemainder">The retained horizontal fraction.</param>
    /// <param name="verticalRemainder">The retained vertical fraction.</param>
    /// <param name="output">The saturated whole wheel units; unchanged on rejection.</param>
    /// <returns>One on success or a negative validation error.</returns>
    [LibraryImport("rpf_window_tests", EntryPoint = "rpf_test_normalize_wheel")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Normalize(uint unit, double horizontal, double vertical, ref double horizontalRemainder, ref double verticalRemainder, ref NativeWheelDelta output);

    /// <summary>Replays packets through the production bounded queue.</summary>
    /// <param name="input">The input packets.</param>
    /// <param name="count">The input length.</param>
    /// <param name="output">The destination packets.</param>
    /// <param name="capacity">The destination length.</param>
    /// <returns>The queued length or a negative validation error.</returns>
    [LibraryImport("rpf_window_tests", EntryPoint = "rpf_test_replay_wheel")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Replay(
        [In][MarshalUsing(CountElementName = nameof(count))] NativeWheelEvent[] input,
        uint count,
        [Out][MarshalUsing(CountElementName = nameof(capacity))] NativeWheelEvent[] output,
        uint capacity);

    /// <summary>Replays packets through the production ordered native input queue.</summary>
    /// <param name="input">The input packets.</param>
    /// <param name="count">The input length.</param>
    /// <param name="pollCategories">The category selected by each queue poll.</param>
    /// <param name="pollCount">The number of poll categories.</param>
    /// <param name="output">The destination packets.</param>
    /// <param name="capacity">The destination length.</param>
    /// <returns>The number of packets written or a negative validation, capacity, or overflow error.</returns>
    [LibraryImport("rpf_window_tests", EntryPoint = "rpf_test_replay_events")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int ReplayEvents(
        [In][MarshalUsing(CountElementName = nameof(count))] NativeWindowEvent[] input,
        uint count,
        [In][MarshalUsing(CountElementName = nameof(pollCount))] uint[] pollCategories,
        uint pollCount,
        [Out][MarshalUsing(CountElementName = nameof(capacity))] NativeWindowEvent[] output,
        uint capacity);

    /// <summary>Posts real X11 input to an owned native window and drains one production pump.</summary>
    /// <param name="pointerBeforeText">Whether the pointer gesture precedes keyboard input.</param>
    /// <param name="output">The captured ordered packets.</param>
    /// <param name="capacity">The destination length.</param>
    /// <returns>The captured length or a negative native failure.</returns>
    [LibraryImport("rpf_window_tests", EntryPoint = "rpf_test_capture_x11_input")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int CaptureX11Input(
        uint pointerBeforeText,
        [Out][MarshalUsing(CountElementName = nameof(capacity))] NativeWindowEvent[] output,
        uint capacity);

    /// <summary>Loads the known test library from its owning assembly directory.</summary>
    /// <param name="libraryName">The requested native library.</param>
    /// <param name="assembly">The owning test assembly.</param>
    /// <param name="searchPath">The requested search policy.</param>
    /// <returns>The loaded handle, or zero for normal runtime resolution.</returns>
    private static nint Resolve(string libraryName, System.Reflection.Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (libraryName != "rpf_window_tests" || Path.GetDirectoryName(assembly.Location) is not { } directory)
        {
            return 0;
        }

        var unixFilename = OperatingSystem.IsMacOS() ? "librpf_window_tests.dylib" : "librpf_window_tests.so";
        var filename = OperatingSystem.IsWindows() ? "rpf_window_tests.dll" : unixFilename;
        var path = Path.Combine(directory, filename);
        return File.Exists(path) && NativeLibrary.TryLoad(path, out var handle) ? handle : 0;
    }
}
