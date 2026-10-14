// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Text.Json;
using RPF.Media.Rust;

namespace MediaClockRasterProbe;

/// <summary>Records exact actual runtime inputs without changing the production native resolver.</summary>
internal static class ProbeFiles
{
    private static readonly JsonSerializerOptions ReportOptions = new() { WriteIndented = true };

    /// <summary>Requires the requested library to match the actual adjacent production resolver asset.</summary>
    internal static void VerifyNative(string library)
    {
        var name = OperatingSystem.IsWindows() ? "rpf_media.dll" : OperatingSystem.IsMacOS() ? "librpf_media.dylib" : "librpf_media.so";
        var directory = Path.GetDirectoryName(typeof(RustMediaProvider).Assembly.Location) ?? throw new InvalidOperationException("Provider assembly has no physical directory.");
        var resolved = Path.Combine(directory, name);
        Require(File.Exists(library) && File.Exists(resolved), $"The requested native input and adjacent production resolver asset must exist: {library}; {resolved}");
        Require(Hash(library) == Hash(resolved), "Requested native input does not match the actual adjacent rpf_media library.");
    }

    /// <summary>Computes the identity of one physical input or output.</summary>
    internal static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    /// <summary>Records copied source snapshots, loaded managed assemblies and deployed native assets.</summary>
    internal static object Inputs(string native, string fixture)
    {
        var assemblies = new List<object>();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!assembly.IsDynamic && assembly.Location.Length != 0)
            {
                assemblies.Add(new { path = assembly.Location, sha256 = Hash(assembly.Location) });
            }
        }

        var deployed = new List<object>();
        foreach (var path in Directory.GetFiles(AppContext.BaseDirectory, "*", SearchOption.AllDirectories))
        {
            var extension = Path.GetExtension(path);
            if (extension is ".dll" or ".so" or ".dylib" or ".cs" or ".csproj")
            {
                deployed.Add(new { path, sha256 = Hash(path) });
            }
        }

        return new { native = new { path = native, sha256 = Hash(native) }, fixture = new { path = fixture, sha256 = Hash(fixture) }, assemblies, deployed };
    }

    /// <summary>Writes genuine observations only after all required assertions complete.</summary>
    internal static void Report(string directory, object report) => File.WriteAllText(Path.Combine(directory, "report.json"), JsonSerializer.Serialize(report, ReportOptions));

    /// <summary>Fails on an unmet measured requirement.</summary>
    internal static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
