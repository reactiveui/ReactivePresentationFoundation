// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace ReactivePresentationFoundation.Tools;

/// <summary>Prepares an MSVC environment using repository-local Windows SDK packages.</summary>
internal static class ConfigureMsvc
{
    /// <summary>The pinned official SDK package version.</summary>
    private const string SdkVersion = "10.0.28000.2705";

    /// <summary>The x64 compiler host directory.</summary>
    private const string X64Host = "Hostx64";

    /// <summary>The MSVC linker filename.</summary>
    private const string LinkerName = "link.exe";

    /// <summary>The maximum downloaded package size.</summary>
    private const long MaximumPackageBytes = 1_000_000_000;

    /// <summary>The maximum unpacked package size.</summary>
    private const long MaximumExtractedBytes = 3_000_000_000;

    /// <summary>The network request timeout.</summary>
    private const int DownloadTimeoutSeconds = 600;

    /// <summary>Produces the environment JSON consumed by the native build.</summary>
    /// <param name="args">The args value.</param>
    /// <returns>Completion of environment output.</returns>
    private static async Task Main(string[] args)
    {
        var rid = ParseRid(args);
        var architecture = rid switch { "win-x64" => "x64", "win-arm64" => "arm64", _ => throw new ArgumentException("Supported RIDs: win-x64 and win-arm64.") };
        var root = Path.GetFullPath(Environment.CurrentDirectory);
        if (!File.Exists(Path.Combine(root, "RPF.slnx")))
        {
            throw new InvalidOperationException("Run from the RPF repository root.");
        }

        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("MSVC setup requires Windows.");
        }

        var msvc = FindMsvc(architecture);
        var bin = Path.Combine(msvc.Version, "bin", msvc.HostFolder, architecture);
        var crt = Path.Combine(msvc.Version, "lib", architecture);
        if (!File.Exists(Path.Combine(crt, "libcmt.lib")))
        {
            crt = Path.Combine(msvc.Version, "lib", "onecore", architecture);
        }

        RequireFile(Path.Combine(crt, "libcmt.lib"));
        var cache = Path.Combine(root, "artifacts", "toolchains");
        EnsureDirectory(root, cache);
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(DownloadTimeoutSeconds) };
        var common = await DownloadPackageAsync(client, cache, "microsoft.windows.sdk.cpp").ConfigureAwait(false);
        var target = await DownloadPackageAsync(client, cache, $"microsoft.windows.sdk.cpp.{architecture}").ConfigureAwait(false);
        var um = FindParent(target, "kernel32.lib", architecture);
        var ucrt = FindParent(target, "ucrt.lib", architecture);
        var shared = FindParent(common, "sdkddkver.h", "shared");
        var headers = Path.GetDirectoryName(shared) ?? throw new InvalidOperationException("SDK include root missing.");
        var includes = new List<string> { Path.Combine(headers, "ucrt"), shared, Path.Combine(headers, "um"), Path.Combine(headers, "winrt") };
        var msvcHeaders = Path.Combine(msvc.Version, "include");
        if (Directory.Exists(msvcHeaders))
        {
            includes.Insert(0, msvcHeaders);
        }

        foreach (var include in includes)
        {
            if (!Directory.Exists(include))
            {
                throw new DirectoryNotFoundException(include);
            }
        }

        RequireFile(Path.Combine(bin, LinkerName));
        var output = new JsonObject
        {
            ["PATH"] = Join([bin], Environment.GetEnvironmentVariable("PATH")),
            ["LIB"] = Join([crt, um, ucrt], Environment.GetEnvironmentVariable("LIB")),
            ["INCLUDE"] = Join([.. includes], Environment.GetEnvironmentVariable("INCLUDE")),
            ["LIBPATH"] = Join([crt, um, ucrt], Environment.GetEnvironmentVariable("LIBPATH")),
        };
        await Console.Out.WriteLineAsync(output.ToJsonString()).ConfigureAwait(false);
    }

    /// <summary>Reads the optional runtime identifier argument.</summary>
    /// <param name="args">The args value.</param>
    /// <returns>The runtime identifier.</returns>
    private static string ParseRid(string[] args)
    {
        if (args.Length == 0)
        {
            return RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "win-arm64" : "win-x64";
        }

        if (args.Length == 2 && args[0] == "--rid")
        {
            return args[1];
        }

        throw new ArgumentException("Usage: ConfigureMsvc.cs --rid win-x64|win-arm64");
    }

    /// <summary>Finds an installed linker for the requested architecture.</summary>
    /// <param name="architecture">The architecture value.</param>
    /// <returns>The selected MSVC installation.</returns>
    private static (string Version, string HostFolder) FindMsvc(string architecture)
    {
        foreach (var programFiles in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) })
        {
            var visualStudio = Path.Combine(programFiles, "Microsoft Visual Studio");
            if (!Directory.Exists(visualStudio))
            {
                continue;
            }

            foreach (var generation in Directory.EnumerateDirectories(visualStudio).OrderDescending(StringComparer.OrdinalIgnoreCase))
            {
                foreach (var edition in Directory.EnumerateDirectories(generation))
                {
                    var candidate = FindVersion(Path.Combine(edition, "VC", "Tools", "MSVC"), architecture);
                    if (candidate is not null)
                    {
                        return candidate.Value;
                    }
                }
            }
        }

        throw new FileNotFoundException($"Install Visual C++ tools containing a {GetPreferredHostFolder()}/{architecture} linker.");
    }

    /// <summary>Finds the newest installed version containing the requested linker.</summary>
    /// <param name="versions">The MSVC versions directory.</param>
    /// <param name="architecture">The requested target architecture.</param>
    /// <returns>The installation directory, or null.</returns>
    private static (string Version, string HostFolder)? FindVersion(string versions, string architecture)
    {
        if (!Directory.Exists(versions))
        {
            return null;
        }

        foreach (var version in Directory.EnumerateDirectories(versions).OrderDescending(StringComparer.OrdinalIgnoreCase))
        {
            var hostFolder = FindHostFolder(version, architecture);
            if (hostFolder is not null)
            {
                return (version, hostFolder);
            }
        }

        return null;
    }

    /// <summary>Selects the preferred compiler host architecture, falling back to x64 when available.</summary>
    /// <param name="version">The MSVC version directory.</param>
    /// <param name="architecture">The requested target architecture.</param>
    /// <returns>The selected host folder, or null when no compatible linker exists.</returns>
    private static string? FindHostFolder(string version, string architecture)
    {
        var preferredHost = GetPreferredHostFolder();
        if (File.Exists(Path.Combine(version, "bin", preferredHost, architecture, LinkerName)))
        {
            return preferredHost;
        }

        return preferredHost == "Hostarm64" && File.Exists(Path.Combine(version, "bin", X64Host, architecture, LinkerName))
            ? X64Host
            : null;
    }

    /// <summary>Gets the native MSVC host folder for the current process architecture.</summary>
    /// <returns>The preferred host folder.</returns>
    private static string GetPreferredHostFolder() => RuntimeInformation.ProcessArchitecture switch
    {
        Architecture.Arm64 => "Hostarm64",
        Architecture.X64 => X64Host,
        _ => X64Host,
    };

    /// <summary>Downloads and extracts a pinned SDK package once.</summary>
    /// <param name="client">The client value.</param>
    /// <param name="cache">The cache value.</param>
    /// <param name="package">The package value.</param>
    /// <returns>The extracted package directory.</returns>
    private static async Task<string> DownloadPackageAsync(HttpClient client, string cache, string package)
    {
        var destination = Path.Combine(cache, $"{package}.{SdkVersion}");
        EnsureDirectory(cache, destination);
        var marker = Path.Combine(destination, ".complete");
        if (File.Exists(marker))
        {
            return destination;
        }

        var archivePath = Path.Combine(cache, $"{package}.{SdkVersion}.nupkg");
        if (!File.Exists(archivePath))
        {
            var uri = new Uri($"https://api.nuget.org/v3-flatcontainer/{package}/{SdkVersion}/{package}.{SdkVersion}.nupkg");
            await DownloadAsync(client, uri, archivePath).ConfigureAwait(false);
        }

        await ExtractAsync(archivePath, destination).ConfigureAwait(false);
        await File.WriteAllTextAsync(marker, SdkVersion).ConfigureAwait(false);
        return destination;
    }

    /// <summary>Downloads a package with a fixed byte limit.</summary>
    /// <param name="client">The client value.</param>
    /// <param name="uri">The uri value.</param>
    /// <param name="archivePath">The archivePath value.</param>
    /// <returns>Completion of the bounded download.</returns>
    private static async Task DownloadAsync(HttpClient client, Uri uri, string archivePath)
    {
        using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
        _ = response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > MaximumPackageBytes)
        {
            throw new InvalidDataException("SDK package exceeds size limit.");
        }

        var temporary = $"{archivePath}.download";
        await using (var source = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
        await using (var output = File.Create(temporary))
        {
            var buffer = new byte[81_920];
            long total = 0;
            int read;
            while ((read = await source.ReadAsync(buffer).ConfigureAwait(false)) != 0)
            {
                total += read;
                if (total > MaximumPackageBytes)
                {
                    throw new InvalidDataException("SDK package exceeds size limit.");
                }

                await output.WriteAsync(buffer.AsMemory(0, read)).ConfigureAwait(false);
            }
        }

        File.Move(temporary, archivePath, overwrite: true);
    }

    /// <summary>Extracts a bounded archive into a validated directory.</summary>
    /// <param name="archivePath">The archivePath value.</param>
    /// <param name="destination">The destination value.</param>
    /// <returns>Completion of archive extraction.</returns>
    private static async Task ExtractAsync(string archivePath, string destination)
    {
        await using var archive = await ZipFile.OpenReadAsync(archivePath).ConfigureAwait(false);
        long extracted = 0;
        foreach (var entry in archive.Entries)
        {
            extracted += entry.Length;
            if (extracted > MaximumExtractedBytes || archive.Entries.Count > 100_000)
            {
                throw new InvalidDataException("SDK extraction exceeds limits.");
            }

            var path = Path.GetFullPath(Path.Combine(destination, entry.FullName.Replace('/', Path.DirectorySeparatorChar)));
            EnsureContained(destination, path);
            if (entry.FullName.EndsWith('/'))
            {
                EnsureDirectory(destination, path);
            }
            else
            {
                EnsureDirectory(destination, Path.GetDirectoryName(path) ?? throw new InvalidDataException("Invalid ZIP path."));
                if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                {
                    throw new InvalidDataException("ZIP destination is a link.");
                }

                await using var input = await entry.OpenAsync().ConfigureAwait(false);
                await using var output = File.Create(path);
                await input.CopyToAsync(output).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Rejects paths outside a specified toolchain directory.</summary>
    /// <param name="root">The root value.</param>
    /// <param name="path">The path value.</param>
    private static void EnsureContained(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path);
        if (!Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
        {
            return;
        }

        throw new InvalidDataException("SDK path escaped its toolchain directory.");
    }

    /// <summary>Creates a contained directory after rejecting links in its ancestors.</summary>
    /// <param name="root">The root value.</param>
    /// <param name="path">The path value.</param>
    private static void EnsureDirectory(string root, string path)
    {
        EnsureContained(root, path);
        var current = Path.GetFullPath(path);
        while (true)
        {
            if (Directory.Exists(current) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException("SDK directory is a link or junction.");
            }

            if (string.Equals(current, Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            current = Path.GetDirectoryName(current) ?? throw new InvalidDataException("Invalid toolchain directory.");
        }

        _ = Directory.CreateDirectory(path);
    }

    /// <summary>Finds the SDK directory containing a required file.</summary>
    /// <param name="root">The root value.</param>
    /// <param name="name">The name value.</param>
    /// <param name="directoryName">The directoryName value.</param>
    /// <returns>The containing SDK directory.</returns>
    private static string FindParent(string root, string name, string directoryName)
    {
        foreach (var file in Directory.EnumerateFiles(root, name, SearchOption.AllDirectories))
        {
            var directory = Path.GetDirectoryName(file);
            if (directory is not null && string.Equals(Path.GetFileName(directory), directoryName, StringComparison.OrdinalIgnoreCase))
            {
                return directory;
            }
        }

        throw new FileNotFoundException($"SDK package does not contain {directoryName}/{name}.");
    }

    /// <summary>Ensures a required linker or library exists.</summary>
    /// <param name="path">The path value.</param>
    private static void RequireFile(string path)
    {
        if (File.Exists(path))
        {
            return;
        }

        throw new FileNotFoundException("Required MSVC file missing.", path);
    }

    /// <summary>Prepends the build paths while preserving the caller's search paths.</summary>
    /// <param name="paths">The paths value.</param>
    /// <param name="existing">The existing value.</param>
    /// <returns>The combined search paths.</returns>
    private static string Join(string[] paths, string? existing) => $"{string.Join(';', paths)}{(string.IsNullOrEmpty(existing) ? string.Empty : $";{existing}")}";
}
