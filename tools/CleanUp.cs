#!/usr/bin/env dotnet
#:property GenerateDependencyFile=false
#:property PublishAot=false
#:property RPFEnableRuntimeRegistrationGenerator=false
#:property MinVerSkip=true
#:include CleanUp.Git.cs
// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using static RPF.Tools.CleanUp;

using var output = new StreamWriter(Console.OpenStandardOutput());

using var error = new StreamWriter(Console.OpenStandardError());

const double bytesPerMebibyte = 1_048_576;

const int progressEntryMask = 255;

const int progressIntervalSeconds = 5;

try
{
    var root = Directory.GetCurrentDirectory();
    var apply = false;
    var verbose = false;
    for (var i = 0; i < args.Length; i++)
    {
        if (args[i] == "--apply")
        {
            apply = true;
        }
        else if (args[i] == "--verbose")
        {
            verbose = true;
        }
        else if (args[i] == "--root" && i + 1 < args.Length)
        {
            i++;
            root = args[i];
        }
        else if (args[i] == "--help")
        {
            output.WriteLine("dotnet run tools/CleanUp.cs -- [--root <repository>] [--apply] [--verbose]");
            output.WriteLine("Default: dry-run. Close builds and applications before applying cleanup.");
            output.WriteLine("Git must be installed in Program Files/Git/cmd on Windows or /usr/bin, /usr/local/bin or /opt/homebrew/bin on Unix.");
            return 0;
        }
        else
        {
            throw new ArgumentException($"Unknown or incomplete option: {args[i]}");
        }
    }

    root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
    EnsureOrdinaryPath(root);
    output.WriteLine(apply
        ? "Scanning repository for generated files."
        : "Scanning repository for generated files (dry run; no files will be removed).");
    output.Flush();
    var gitRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath((await Git(root, "rev-parse", "--show-toplevel")).Trim()));
    if (!string.Equals(root, gitRoot, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
    {
        throw new InvalidOperationException("--root must name the Git repository root itself.");
    }

    var tracked = await ProtectedFiles(root);
    var candidates = new List<(string Path, long Bytes)>();
    var pending = new Stack<string>();
    pending.Push(root);
    var preserved = 0;
    var links = 0;
    long entries = 0;
    long directories = 0;
    var lastProgress = Stopwatch.GetTimestamp();
    while (pending.TryPop(out var directory))
    {
        EnsureOrdinaryPath(directory);
        directories++;
        foreach (var path in Directory.EnumerateFileSystemEntries(directory))
        {
            entries++;
            if ((entries & progressEntryMask) == 0 && Stopwatch.GetElapsedTime(lastProgress) >= TimeSpan.FromSeconds(progressIntervalSeconds))
            {
                output.WriteLine($"Scanning: {directories:N0} directories, {entries:N0} entries, {candidates.Count:N0} candidates so far.");
                output.Flush();
                lastProgress = Stopwatch.GetTimestamp();
            }

            var relative = Relative(root, path);
            if (Path.GetFileName(path).Equals(".git", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.ReparsePoint) != 0)
            {
                links++;
                continue;
            }

            if ((attributes & FileAttributes.Directory) != 0)
            {
                // These are active development environments and downloaded reference/toolchain inputs.
                if (relative is "artifacts/local-linux" or "artifacts/toolchains" or "artifacts/reference-wpf")
                {
                    continue;
                }

                // A restored NuGet package is a development input, even in a repository-local cache.
                if (File.Exists(Path.Combine(path, ".nupkg.metadata")))
                {
                    continue;
                }

                // Nested repositories and submodules own their outputs independently.
                if (!File.Exists(Path.Combine(path, ".git")) && !Directory.Exists(Path.Combine(path, ".git")))
                {
                    pending.Push(path);
                }
            }
            else if (IsGenerated(relative) || IsCargoBuildOutput(path, relative) || IsAppHost(path, relative) || IsDocumentation(path, relative))
            {
                if (tracked.Contains(relative))
                {
                    preserved++;
                }
                else
                {
                    candidates.Add((path, new FileInfo(path).Length));
                }
            }
        }
    }

    // Refresh the index before mutation so staging during the scan remains protected.
    if (apply)
    {
        tracked.UnionWith(await ProtectedFiles(root));
    }

    long bytes = 0;
    var count = 0;
    var failed = 0;
    candidates.Sort(static (left, right) => StringComparer.Ordinal.Compare(left.Path, right.Path));
    output.WriteLine($"Scan complete; checking {candidates.Count:N0} candidates.");
    output.Flush();
    lastProgress = Stopwatch.GetTimestamp();
    long checkedCandidates = 0;
    foreach (var candidate in candidates)
    {
        checkedCandidates++;
        if ((checkedCandidates & progressEntryMask) == 0 && Stopwatch.GetElapsedTime(lastProgress) >= TimeSpan.FromSeconds(progressIntervalSeconds))
        {
            output.WriteLine($"Checking candidate {checkedCandidates:N0} of {candidates.Count:N0}.");
            output.Flush();
            lastProgress = Stopwatch.GetTimestamp();
        }

        var relative = Relative(root, candidate.Path);
        if (tracked.Contains(relative))
        {
            preserved++;
            continue;
        }

        EnsureOrdinaryPath(candidate.Path);
        if (apply && !TryDelete(candidate.Path, error))
        {
            failed++;
            continue;
        }

        if (verbose)
        {
            output.WriteLine($"{(apply ? "Deleted" : "Would delete")} {candidate.Bytes:N0} bytes  {relative}");
        }

        bytes += candidate.Bytes;
        count++;
    }

    output.WriteLine($"{(apply ? "Deleted" : "Dry-run:")} {count:N0} files, {bytes:N0} bytes ({bytes / bytesPerMebibyte:N2} MiB).");
    output.WriteLine($"Protected tracked candidates: {preserved:N0}; skipped links: {links:N0}.");
    if (apply)
    {
        output.WriteLine($"Unremoved files: {failed:N0}.");
    }
    else
    {
        output.WriteLine("No files were removed. Run with --apply to remove the recognized candidates.");
    }

    return failed == 0 ? 0 : 1;
}
catch (Exception exception)
{
    error.WriteLine($"Cleanup stopped: {exception.Message}");
    return 1;
}

namespace RPF.Tools
{
    /// <summary>Validates repository boundaries and recognizes generated cleanup candidates.</summary>
    internal static partial class CleanUp
    {
        /// <summary>The conventional Cargo output directory name.</summary>
        private const string CargoTargetDirectory = "target";

        /// <summary>Removes one validated output while retaining an explicit failure result.</summary>
        /// <param name="path">The validated output path.</param>
        /// <param name="error">The diagnostic destination.</param>
        /// <returns>Whether the output was removed.</returns>
        internal static bool TryDelete(string path, TextWriter error)
        {
            try
            {
                File.Delete(path);
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                error.WriteLine($"Unremoved output: {path}: {exception.Message}");
                return false;
            }
        }

        /// <summary>Validates or recognizes a cleanup candidate.</summary>
        /// <param name="root">The verified repository root.</param>
        /// <param name="path">The absolute candidate path.</param>
        /// <returns>The validated or recognized result.</returns>
        internal static string Relative(string root, string path)
        {
            var relative = Path.GetRelativePath(root, Path.GetFullPath(path)).Replace('\\', '/');
            if (Path.IsPathRooted(relative) || relative == ".." || relative.StartsWith("../", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Cleanup path escapes the repository root.");
            }

            return relative;
        }

        /// <summary>Validates or recognizes a cleanup candidate.</summary>
        /// <param name="path">The absolute candidate path.</param>
        internal static void EnsureOrdinaryPath(string path)
        {
            // Check every ancestor too: a normal file below a directory junction is unsafe.
            for (var current = Path.GetFullPath(path); current is not null; current = Path.GetDirectoryName(current))
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                {
                    throw new InvalidOperationException($"Refusing a symbolic link or reparse path: {current}");
                }
            }
        }

        /// <summary>Validates or recognizes a cleanup candidate.</summary>
        /// <param name="root">The verified repository root.</param>
        /// <returns>The validated or recognized result.</returns>
        internal static async Task<HashSet<string>> ProtectedFiles(string root)
        {
            // Case-insensitive protection is intentional even on Linux: preserve case collisions.
            var files = new HashSet<string>((await Git(root, "ls-files", "--cached", "-z")).Split('\0', StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);
            var head = await Git(root, "rev-parse", "--verify", "--quiet", "HEAD");
            files.UnionWith((await Git(root, "ls-tree", "-r", "--name-only", "-z", ValidateObjectId(head))).Split('\0', StringSplitOptions.RemoveEmptyEntries));
            return files;
        }

        /// <summary>Validates a full Git object name.</summary>
        /// <param name="value">The Git output.</param>
        /// <returns>The object name.</returns>
        internal static string ValidateObjectId(string value)
        {
            const int sha1Length = 40;
            const int sha256Length = 64;
            var id = value.Trim();
            if (id.Length is not (sha1Length or sha256Length))
            {
                throw new InvalidOperationException("Invalid Git object name.");
            }

            for (var i = 0; i < id.Length; i++)
            {
                if (!char.IsAsciiHexDigit(id[i]))
                {
                    throw new InvalidOperationException("Invalid Git object name.");
                }
            }

            return id;
        }

        /// <summary>Validates or recognizes a cleanup candidate.</summary>
        /// <param name="root">The verified repository root.</param>
        /// <param name="arguments">The Git argument list.</param>
        /// <returns>The validated or recognized result.</returns>
        internal static async Task<string> Git(string root, params string[] arguments)
        {
            root = Path.GetFullPath(root);
            EnsureOrdinaryPath(root);
            var start = new ProcessStartInfo(GitExecutable()) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            start.ArgumentList.Add("-C");
            start.ArgumentList.Add(root);
            start.ArgumentList.Add("--no-optional-locks");
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start Git.");
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync();
            if (status.ExitCode != 0 || status.Signal is not null)
            {
                throw new InvalidOperationException($"Git failed (exit {status.ExitCode}, signal {status.Signal?.ToString() ?? "none"}): {await error}");
            }
#else
            await process.WaitForExitAsync();
            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"Git failed ({process.ExitCode}): {await error}");
            }
#endif

            return await output;
        }

        /// <summary>Validates or recognizes a cleanup candidate.</summary>
        /// <param name="relative">The normalized repository-relative candidate path.</param>
        /// <returns>The validated or recognized result.</returns>
        internal static bool IsGenerated(string relative)
        {
            var parts = relative.Split('/');
            var generatedDirectory = false;
            var intermediate = false;
            foreach (var part in parts.AsSpan(0, parts.Length - 1))
            {
                string[] directories = ["bin", "obj", "TestResults", "BenchmarkDotNet.Artifacts", "artifacts", ".artifacts", CargoTargetDirectory];
                generatedDirectory |= Array.IndexOf(directories, part) >= 0;
                intermediate |= part == "obj";
            }

            return generatedDirectory && (IsBinary(parts[^1]) || IsRuntimeManifest(parts[^1])
                || parts[^1].EndsWith(".speedscope.json", StringComparison.Ordinal)
                || parts[^1].EndsWith(".cobertura.xml", StringComparison.Ordinal)
                || (intermediate && IsIntermediate(parts[^1])));
        }

        /// <summary>Validates or recognizes a cleanup candidate.</summary>
        /// <param name="name">The candidate file name.</param>
        /// <returns>The validated or recognized result.</returns>
        internal static bool IsBinary(string name)
        {
            string[] extensions =
            [
                ".dll", ".pdb", ".exe", ".so", ".dylib", ".a", ".o", ".obj", ".rlib", ".rmeta",
                ".binlog", ".trx", ".coverage", ".dmp", ".etlx", ".nettrace", ".mibc", ".lib", ".exp",
            ];
            return Array.IndexOf(extensions, Path.GetExtension(name).ToLowerInvariant()) >= 0;
        }

        /// <summary>Recognizes binary outputs in a positively identified Cargo build cache.</summary>
        /// <param name="path">The absolute candidate path.</param>
        /// <param name="relative">The repository-relative candidate path.</param>
        /// <returns>Whether the candidate is a Cargo binary output.</returns>
        internal static bool IsCargoBuildOutput(string path, string relative)
        {
            var parts = relative.Split('/');
            if (Array.IndexOf(parts, CargoTargetDirectory) < 0)
            {
                return false;
            }

            var directory = Path.GetDirectoryName(path)!;
            var parents = parts.AsSpan(..^1);
            for (var index = parents.Length - 1; index >= 0; index--)
            {
                if (parents[index] == CargoTargetDirectory && HasCargoCacheMarker(directory))
                {
                    return IsCargoBinary(path);
                }

                directory = Path.GetDirectoryName(directory)!;
            }

            return false;
        }

        /// <summary>Checks ordinary Cargo cache marker files and the public cache tag prefix.</summary>
        /// <param name="directory">The candidate Cargo output directory.</param>
        /// <returns>Whether the directory carries both expected markers.</returns>
        internal static bool HasCargoCacheMarker(string directory)
        {
            var tag = Path.Combine(directory, "CACHEDIR.TAG");
            var compilerInfo = Path.Combine(directory, ".rustc_info.json");
            if (!File.Exists(tag) || !File.Exists(compilerInfo)
                || (File.GetAttributes(tag) & FileAttributes.ReparsePoint) != 0
                || (File.GetAttributes(compilerInfo) & FileAttributes.ReparsePoint) != 0)
            {
                return false;
            }

            ReadOnlySpan<byte> expectedPrefix = "Signature: 8a477f597d28d172789f06886806bc55"u8;
            const int prefixLength = 43;
            Span<byte> tagPrefix = stackalloc byte[prefixLength];
            using var stream = File.OpenRead(tag);
            return stream.Read(tagPrefix) == tagPrefix.Length
                && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(tagPrefix, expectedPrefix);
        }

        /// <summary>Recognizes Cargo dependency graphs, dependency files and ELF executables.</summary>
        /// <param name="path">A file inside a verified Cargo output directory.</param>
        /// <returns>Whether the file is a binary build output.</returns>
        internal static bool IsCargoBinary(string path)
        {
            if (path.EndsWith(".bin", StringComparison.Ordinal) || path.EndsWith(".d", StringComparison.Ordinal))
            {
                return true;
            }

            using var stream = File.OpenRead(path);
            Span<byte> header = stackalloc byte[4];
            return stream.Read(header) == header.Length && header.SequenceEqual("\u007fELF"u8);
        }

        /// <summary>Validates or recognizes a cleanup candidate.</summary>
        /// <param name="name">The candidate file name.</param>
        /// <returns>The validated or recognized result.</returns>
        internal static bool IsRuntimeManifest(string name) => name.EndsWith(".deps.json", StringComparison.Ordinal) || name.EndsWith(".runtimeconfig.json", StringComparison.Ordinal);

        /// <summary>Recognizes generated XML documentation beside its compiled assembly.</summary>
        /// <param name="path">The absolute candidate path.</param>
        /// <param name="relative">The normalized repository-relative candidate path.</param>
        /// <returns>Whether the XML belongs to an output assembly.</returns>
        internal static bool IsDocumentation(string path, string relative)
        {
            var assembly = Path.ChangeExtension(path, ".dll");
            return path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)
                && IsGenerated(Path.ChangeExtension(relative, ".dll"))
                && File.Exists(assembly)
                && (File.GetAttributes(assembly) & FileAttributes.ReparsePoint) == 0;
        }

        /// <summary>Validates or recognizes a cleanup candidate.</summary>
        /// <param name="name">The candidate file name.</param>
        /// <returns>The validated or recognized result.</returns>
        internal static bool IsIntermediate(string name)
        {
            string[] names = ["project.assets.json", "project.nuget.cache"];
            string[] suffixes = [".cache", ".resources", ".baml", ".g.cs", ".g.i.cs", ".AssemblyInfo.cs", ".nuget.g.props", ".nuget.g.targets", ".csproj.FileListAbsolute.txt"];
            if (Array.IndexOf(names, name) >= 0)
            {
                return true;
            }

            foreach (var suffix in suffixes)
            {
                if (name.EndsWith(suffix, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Validates or recognizes a cleanup candidate.</summary>
        /// <param name="path">The absolute candidate path.</param>
        /// <param name="relative">The normalized repository-relative candidate path.</param>
        /// <returns>The validated or recognized result.</returns>
        internal static bool IsAppHost(string path, string relative)
        {
            if (Path.HasExtension(path) || !IsGenerated($"{relative}.dll"))
            {
                return false;
            }

            // Native .NET apphosts sit beside a matching runtime manifest, unlike source files.
            var manifest = $"{path}.runtimeconfig.json";
            if (!File.Exists(manifest) || (File.GetAttributes(manifest) & FileAttributes.ReparsePoint) != 0)
            {
                return false;
            }

            using var stream = File.OpenRead(path);
            Span<byte> header = stackalloc byte[4];
            if (stream.Read(header) != header.Length)
            {
                return false;
            }

            return header.SequenceEqual("\u007fELF"u8);
        }
    }
}
