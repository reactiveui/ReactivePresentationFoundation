// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Audio.Pulse;

/// <summary>Declares the PulseAudio simple API calls. PipeWire serves the same API on current desktops.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>The PulseAudio simple library.</summary>
    private const string Library = "libpulse-simple.so.0";

    /// <summary>Opens a playback stream (pa_simple_new).</summary>
    /// <param name="server">The server name; null for the default.</param>
    /// <param name="name">The application name.</param>
    /// <param name="direction">The stream direction: one for playback.</param>
    /// <param name="device">The device name; null for the default.</param>
    /// <param name="streamName">The stream description.</param>
    /// <param name="spec">The sample format.</param>
    /// <param name="map">The channel map; null for the default.</param>
    /// <param name="attributes">The buffering attributes.</param>
    /// <param name="error">Receives the error code.</param>
    /// <returns>The stream, or zero.</returns>
    [LibraryImport(Library, EntryPoint = "pa_simple_new", StringMarshalling = StringMarshalling.Utf8)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint Create(string? server, string name, int direction, string? device, string streamName, SampleSpec* spec, nint map, BufferAttributes* attributes, int* error);

    /// <summary>Writes samples, blocking until they are accepted (pa_simple_write).</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="data">The samples.</param>
    /// <param name="bytes">The byte count.</param>
    /// <param name="error">Receives the error code.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(Library, EntryPoint = "pa_simple_write")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int Write(nint stream, void* data, nuint bytes, int* error);

    /// <summary>Reads the playback latency in microseconds (pa_simple_get_latency).</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="error">Receives the error code.</param>
    /// <returns>The latency, or the maximum value on error.</returns>
    [LibraryImport(Library, EntryPoint = "pa_simple_get_latency")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial ulong GetLatency(nint stream, int* error);

    /// <summary>Discards queued audio (pa_simple_flush).</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="error">Receives the error code.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(Library, EntryPoint = "pa_simple_flush")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int Flush(nint stream, int* error);

    /// <summary>Closes a stream (pa_simple_free).</summary>
    /// <param name="stream">The stream.</param>
    [LibraryImport(Library, EntryPoint = "pa_simple_free")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void Free(nint stream);
}
