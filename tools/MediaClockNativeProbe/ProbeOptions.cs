// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using RPF.Media.Rust;

namespace MediaClockNativeProbe;

/// <summary>Explicit real module, fixture and result inputs; no native payload is bundled by default.</summary>
internal sealed record ProbeOptions(string NativeLibrary, string Fixture, string Output)
{
    internal const int TimeoutSeconds = 15;
    internal const int PollMilliseconds = 10;
    internal const int ForeignOwnerSeconds = 5;
    internal const int MarkerBytes = 64;
    internal const int StableMilliseconds = 120;
    internal const int ProgressMilliseconds = 100;
    internal const int RepeatMilliseconds = 500;
    internal const int RepeatCount = 2;
    internal const double RequestedRate = 2;

    internal static ProbeOptions Parse(string[] args)
    {
        if (args.Length != 3)
        {
            throw new ArgumentException("Usage: MediaClockNativeProbe NATIVE_LIBRARY FINITE_VIDEO_ONLY_FIXTURE OUTPUT_RECEIPT.json");
        }

        var native = RequireFile(args[0]);
        var fixture = RequireFile(args[1]);
        var output = Path.GetFullPath(args[2]);
        if (output == native || output == fixture)
        {
            throw new ArgumentException("The output receipt must not overwrite a real input.");
        }

        var filename = OperatingSystem.IsWindows() ? "rpf_media.dll" : OperatingSystem.IsMacOS() ? "librpf_media.dylib" : "librpf_media.so";
        var directory = Path.GetDirectoryName(typeof(RustMediaProvider).Assembly.Location)
            ?? throw new InvalidOperationException("The actual provider assembly has no file directory.");
        var deployed = Path.Combine(directory, filename);
        if (!File.Exists(deployed) || !string.Equals(Hash(native), Hash(deployed), StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Build with -p:MediaClockProbeNativeLibrary=the-explicit-real-library or copy those exact bytes beside RPF.Media.Rust.dll. The deployed module must match the CLI input hash.");
        }

        return new(native, fixture, output);
    }

    internal static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static string RequireFile(string path)
    {
        var full = Path.GetFullPath(path);
        if (!File.Exists(full) || new FileInfo(full).Length == 0)
        {
            throw new FileNotFoundException("The explicit real probe input is absent or empty.", full);
        }

        return full;
    }
}

