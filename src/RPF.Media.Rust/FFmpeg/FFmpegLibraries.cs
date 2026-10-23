// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.FFmpeg;

/// <summary>Finds an installed FFmpeg whose libraries all belong to one supported release and loads them.</summary>
internal static class FFmpegLibraries
{
    /// <summary>The logical name of libavformat.</summary>
    internal const string Format = "rpf-avformat";

    /// <summary>The logical name of libavcodec.</summary>
    internal const string Codec = "rpf-avcodec";

    /// <summary>The logical name of libavutil.</summary>
    internal const string Util = "rpf-avutil";

    /// <summary>The logical name of libswscale.</summary>
    internal const string Scale = "rpf-swscale";

    /// <summary>The logical name of libswresample.</summary>
    internal const string Resample = "rpf-swresample";

    /// <summary>The libavutil major that goes with the oldest generation.</summary>
    private const int OldestUtilMajor = 58;

    /// <summary>The libswscale major that goes with the oldest generation.</summary>
    private const int OldestScaleMajor = 7;

    /// <summary>The libswresample major that goes with the oldest generation.</summary>
    private const int OldestResampleMajor = 4;

    /// <summary>Serializes the one-time search.</summary>
    private static readonly MediaAdapterLock Gate = new();

    /// <summary>The loaded libraries by logical name.</summary>
    private static Dictionary<string, nint>? _handles;

    /// <summary>Gets the selected generation, or zero when no supported FFmpeg is installed.</summary>
    internal static int Generation { get; private set; }

    /// <summary>Gets the field offsets for the selected generation.</summary>
    internal static AvLayout? Layout { get; private set; }

    /// <summary>Loads the newest supported FFmpeg that can be found.</summary>
    /// <returns>Whether a supported FFmpeg is available.</returns>
    internal static bool TryInitialize()
    {
        lock (Gate)
        {
            if (_handles is not null)
            {
                return Generation != 0;
            }

            _handles = [];
            for (var generation = AvLayout.NewestGeneration; generation >= AvLayout.OldestGeneration; generation--)
            {
                if (TryLoadGeneration(generation, _handles))
                {
                    Generation = generation;
                    Layout = AvLayout.For(generation);
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Resolves a logical library name for the import resolver.</summary>
    /// <param name="logicalName">The logical name.</param>
    /// <returns>The loaded library, or zero.</returns>
    internal static nint Resolve(string logicalName)
    {
        _ = TryInitialize();
        return _handles is not null && _handles.TryGetValue(logicalName, out var handle) ? handle : 0;
    }

    /// <summary>Tries to load all five libraries of one generation.</summary>
    /// <param name="generation">The libavcodec major.</param>
    /// <param name="handles">Receives the loaded libraries.</param>
    /// <returns>Whether every library loaded.</returns>
    private static bool TryLoadGeneration(int generation, Dictionary<string, nint> handles)
    {
        var offset = generation - AvLayout.OldestGeneration;
        var loaded = new Dictionary<string, nint>(StringComparer.Ordinal);
        var ok = TryLoad(loaded, Format, "avformat", generation)
            && TryLoad(loaded, Codec, "avcodec", generation)
            && TryLoad(loaded, Util, "avutil", OldestUtilMajor + offset)
            && TryLoad(loaded, Scale, "swscale", OldestScaleMajor + offset)
            && TryLoad(loaded, Resample, "swresample", OldestResampleMajor + offset);
        if (!ok)
        {
            foreach (var handle in loaded.Values)
            {
                NativeLibrary.Free(handle);
            }

            return false;
        }

        foreach (var (name, handle) in loaded)
        {
            handles[name] = handle;
        }

        return true;
    }

    /// <summary>Loads one library.</summary>
    /// <param name="loaded">Receives the handle.</param>
    /// <param name="logicalName">The logical name.</param>
    /// <param name="library">The library base name, such as <c>avcodec</c>.</param>
    /// <param name="major">The library major version.</param>
    /// <returns>Whether the library loaded.</returns>
    private static bool TryLoad(Dictionary<string, nint> loaded, string logicalName, string library, int major)
    {
        var fileName = FileName(library, major);
        if (!NativeLibrary.TryLoad(fileName, out var handle) && !TryLoadFromHomebrew(fileName, out handle))
        {
            return false;
        }

        loaded[logicalName] = handle;
        return true;
    }

    /// <summary>Loads a library from the Homebrew prefixes, which the macOS loader does not search by default.</summary>
    /// <param name="fileName">The library file name.</param>
    /// <param name="handle">Receives the handle.</param>
    /// <returns>Whether the library loaded.</returns>
    private static bool TryLoadFromHomebrew(string fileName, out nint handle)
    {
        handle = 0;
        if (!OperatingSystem.IsMacOS())
        {
            return false;
        }

        return NativeLibrary.TryLoad(Path.Combine("/opt/homebrew/lib", fileName), out handle)
            || NativeLibrary.TryLoad(Path.Combine("/usr/local/lib", fileName), out handle);
    }

    /// <summary>Builds the file name the current operating system uses for a versioned FFmpeg library.</summary>
    /// <param name="library">The library base name.</param>
    /// <param name="major">The major version.</param>
    /// <returns>The file name.</returns>
    private static string FileName(string library, int major)
    {
        if (OperatingSystem.IsWindows())
        {
            return $"{library}-{major}.dll";
        }

        return OperatingSystem.IsMacOS() ? $"lib{library}.{major}.dylib" : $"lib{library}.so.{major}";
    }
}
