// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust.Tests;

/// <summary>Calls algorithm adapters in the separate native test library.</summary>
internal static partial class SafeNativeMethods
{
    /// <summary>Normalizes an input delta using the production backend function.</summary>
    /// <param name="backend">The supported backend code.</param>
    /// <param name="horizontal">The horizontal input units.</param>
    /// <param name="vertical">The vertical input units.</param>
    /// <param name="output">The normalized wheel units.</param>
    /// <returns>One on success or a negative validation error.</returns>
    [LibraryImport("rpf_window_tests", EntryPoint = "rpf_test_normalize_wheel")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Normalize(uint backend, float horizontal, float vertical, out NativeWheelDelta output);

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
}
