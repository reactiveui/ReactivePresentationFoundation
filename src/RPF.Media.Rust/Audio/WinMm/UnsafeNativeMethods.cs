// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Audio.WinMm;

/// <summary>Declares the Windows multimedia waveform output calls.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>The system library.</summary>
    private const string Library = "winmm.dll";

    /// <summary>Opens a waveform output device (waveOutOpen).</summary>
    /// <param name="device">Receives the device handle.</param>
    /// <param name="deviceId">The device identifier; 0xFFFFFFFF selects the default (WAVE_MAPPER).</param>
    /// <param name="format">The wave format.</param>
    /// <param name="callback">The callback; zero for none.</param>
    /// <param name="instance">The callback instance; zero.</param>
    /// <param name="flags">The open flags; zero for no callback.</param>
    /// <returns>Zero or an MMSYSERR code.</returns>
    [LibraryImport(Library, EntryPoint = "waveOutOpen")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint Open(nint* device, uint deviceId, WaveFormat* format, nint callback, nint instance, uint flags);

    /// <summary>Prepares a buffer header (waveOutPrepareHeader).</summary>
    /// <param name="device">The device.</param>
    /// <param name="header">The header.</param>
    /// <param name="size">The header size.</param>
    /// <returns>Zero or an error.</returns>
    [LibraryImport(Library, EntryPoint = "waveOutPrepareHeader")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint Prepare(nint device, nint header, uint size);

    /// <summary>Unprepares a buffer header (waveOutUnprepareHeader).</summary>
    /// <param name="device">The device.</param>
    /// <param name="header">The header.</param>
    /// <param name="size">The header size.</param>
    /// <returns>Zero or an error.</returns>
    [LibraryImport(Library, EntryPoint = "waveOutUnprepareHeader")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint Unprepare(nint device, nint header, uint size);

    /// <summary>Queues a buffer for playback (waveOutWrite).</summary>
    /// <param name="device">The device.</param>
    /// <param name="header">The header.</param>
    /// <param name="size">The header size.</param>
    /// <returns>Zero or an error.</returns>
    [LibraryImport(Library, EntryPoint = "waveOutWrite")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint Write(nint device, nint header, uint size);

    /// <summary>Stops playback and returns all queued buffers (waveOutReset).</summary>
    /// <param name="device">The device.</param>
    /// <returns>Zero or an error.</returns>
    [LibraryImport(Library, EntryPoint = "waveOutReset")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint Reset(nint device);

    /// <summary>Closes the device (waveOutClose).</summary>
    /// <param name="device">The device.</param>
    /// <returns>Zero or an error.</returns>
    [LibraryImport(Library, EntryPoint = "waveOutClose")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint Close(nint device);
}
