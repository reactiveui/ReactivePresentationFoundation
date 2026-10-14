#!/usr/bin/env dotnet run
// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#:include ServoEngineExtension.cs
#:include ServoTextInputExtension.cs
#:include ServoPointerCancellationExtension.cs
#:include ServoPointerModifiersExtension.cs
#:include ServoFrameNavigationExtension.cs
#:include ServoFrameNameExtension.cs
#:include ServoAudioExtension.cs
#:include ServoDelayExtension.cs
#:include ServoDelayGraphExtension.cs
#:include ServoWaveShaperExtension.cs
#:include ServoWaveShaperDspExtension.cs

using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

return await RPF.Tools.BuildServoEngine.Execute(args);

namespace RPF.Tools
{
    /// <summary>Builds the pinned third-party Servo C API in an external Linux cache.</summary>
    internal static class BuildServoEngine
    {
        /// <summary>The audited upstream source revision.</summary>
        private const string Revision = "aac43a3f31a259f04a574f5ec4e959c943ad7cc7";

        /// <summary>The corresponding upstream release.</summary>
        private const string Release = "v0.7.0";

        /// <summary>The explicitly selected Rust toolchain.</summary>
        private const string Toolchain = "1.97.1";

        /// <summary>The upstream source location.</summary>
        private const string Repository = "https://github.com/servo/servo.git";

        /// <summary>The maximum captured Git response size.</summary>
        private const int CaptureLimit = 4096;

        /// <summary>The child command timeout in minutes.</summary>
        private const int CommandTimeoutMinutes = 60;

        /// <summary>The termination wait in seconds.</summary>
        private const int CleanupTimeoutSeconds = 30;

        /// <summary>Runs the source build and copies its library into repository artifacts.</summary>
        /// <param name="args">No arguments are accepted.</param>
        /// <returns>Zero for success, otherwise one.</returns>
        internal static async Task<int> Execute(string[] args)
        {
            try
            {
                var runtime = ValidateHost(args);
                var root = Directory.GetCurrentDirectory();
                if (!File.Exists(Path.Combine(root, "tools", "BuildServoEngine.cs")))
                {
                    throw new InvalidOperationException("Run this helper from the ReactivePresentationFoundation repository root.");
                }

                var cache = GetCacheDirectory();
                _ = Directory.CreateDirectory(cache);
                await using var cacheLock = new FileStream(Path.Combine(cache, "build.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                var source = Path.Combine(cache, "source");
                var target = Path.Combine(cache, "target", runtime);
                await Console.Out.WriteLineAsync($"Building third-party Servo {Release} ({Revision}) for {runtime}. Source/cache: {cache}");
                await Console.Out.WriteLineAsync("Install upstream system build dependencies first. Each child command has a 60-minute timeout.");
                await Console.Out.WriteLineAsync("External runtime dependencies and distribution licensing require separate review.");

                if (!Directory.Exists(source))
                {
                    await Run("git", cache, ["clone", "--depth", "1", "--branch", Release, "--single-branch", Repository, source]);
                }

                await VerifySource(source);
                await Run("rustup", cache, ["toolchain", "install", Toolchain, "--profile", "minimal"]);
                var extension = new ServoEngineExtension(root, source);
                try
                {
                    await Run(
                        "cargo",
                        source,
                        [$"+{Toolchain}", "build", "--locked", "--release", "-p", "servo-capi", "--features", "servo/webgl,servo/media-gstreamer", "--jobs", "2"],
                        targetDirectory: target);
                }
                finally
                {
                    extension.Restore();
                }

                await VerifySource(source);

                await CopyArtifact(root, target, runtime);
                return 0;
            }
            catch (Exception exception) when (exception is ArgumentException or IOException or InvalidDataException or InvalidOperationException
                or Win32Exception or NotSupportedException or OperationCanceledException or UnauthorizedAccessException)
            {
                await Console.Error.WriteLineAsync($"Servo engine build failed: {exception.Message}");
                return 1;
            }
        }

        /// <summary>Gets an external cache under the Linux home directory.</summary>
        /// <returns>The pinned engine cache directory.</returns>
        private static string GetCacheDirectory()
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!Path.IsPathFullyQualified(home) || home.StartsWith("/mnt/", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("A Linux home directory outside /mnt is required for the external Servo source/build cache.");
            }

            return Path.Combine(home, ".cache", "rpf", "servo", Revision);
        }

        /// <summary>Validates the command arguments and Linux host architecture.</summary>
        /// <param name="args">The supplied arguments.</param>
        /// <returns>The native Linux runtime identifier.</returns>
        private static string ValidateHost(string[] args)
        {
            if (args.Length != 0)
            {
                throw new ArgumentException("Usage: dotnet run tools/BuildServoEngine.cs (from the repository root).", nameof(args));
            }

            if (!OperatingSystem.IsLinux())
            {
                throw new PlatformNotSupportedException("Servo source builds require Linux/WSL with Linux .NET, Git, rustup and upstream system build dependencies installed.");
            }

            return RuntimeInformation.ProcessArchitecture switch
            {
                Architecture.X64 => "linux-x64",
                Architecture.Arm64 => "linux-arm64",
                _ => throw new PlatformNotSupportedException("Only Linux x64 and arm64 source builds are supported."),
            };
        }

        /// <summary>Copies the library and records its build provenance.</summary>
        /// <param name="root">The first-party repository root.</param>
        /// <param name="target">The external Cargo target directory.</param>
        /// <param name="runtime">The Linux runtime identifier.</param>
        /// <returns>A task representing artifact creation.</returns>
        private static async Task CopyArtifact(string root, string target, string runtime)
        {
            var library = Path.Combine(target, "release", "libservo_capi.so");
            if (!File.Exists(library))
            {
                throw new FileNotFoundException("Cargo succeeded but did not produce the expected Servo C API library.", library);
            }

            var output = Path.Combine(root, "artifacts", "servo-engine", runtime);
            _ = Directory.CreateDirectory(output);
            var destination = Path.Combine(output, "libservo_capi.so");
            File.Copy(library, destination, overwrite: true);
            await using var stream = File.OpenRead(destination);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream));
            await using var extensionStream = File.OpenRead(Path.Combine(root, "native", "rpf-servo", "engine-extension.rs"));
            var extensionHash = Convert.ToHexString(await SHA256.HashDataAsync(extensionStream));
            var provenance = string.Join(
                '\n',
                $"Repository: {Repository}",
                $"Release: {Release}",
                $"Revision: {Revision}",
                $"Rust toolchain: {Toolchain}",
                $"Host runtime: {runtime}",
                "Command: cargo +1.97.1 build --locked --release -p servo-capi --features servo/webgl,servo/media-gstreamer --jobs 2",
                "Enabled build features: WebGL and GStreamer media; runtime capabilities require separate integration verification.",
                $"SHA256: {hash}",
                $"Independent RPF engine extension SHA256: {extensionHash}",
                $"Built UTC: {TimeProvider.System.GetUtcNow().ToString("O", CultureInfo.InvariantCulture)}",
                "Third-party engine; system/shared-library dependencies are not bundled.",
                "This artifact is for local integration. Distribution requires a separate engine/dependency license and notice review.",
                string.Empty);
            await File.WriteAllTextAsync(Path.Combine(output, "provenance.txt"), provenance);
            await Console.Out.WriteLineAsync($"Servo C API built: {destination}");
        }

        /// <summary>Rejects source revisions or local changes other than the pinned clean checkout.</summary>
        /// <param name="source">The cached source checkout.</param>
        /// <returns>A task representing checkout verification.</returns>
        private static async Task VerifySource(string source)
        {
            var revision = await Run("git", source, ["rev-parse", "HEAD"], capture: true);
            if (!string.Equals(revision.Trim(), Revision, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Cached Servo HEAD does not match {Revision}. The existing checkout is preserved; choose a separate cache or repair it manually.");
            }

            var status = await Run("git", source, ["status", "--porcelain", "--untracked-files=all"], capture: true);
            if (string.IsNullOrWhiteSpace(status))
            {
                return;
            }

            throw new InvalidOperationException("Cached Servo source has local changes or untracked files. The checkout is preserved; no reset or deletion is performed.");
        }

        /// <summary>Runs a child without a shell, with inherited logs and bounded execution.</summary>
        /// <param name="executable">The executable to start.</param>
        /// <param name="directory">The child working directory.</param>
        /// <param name="arguments">The individual command arguments.</param>
        /// <param name="capture">Whether to capture small Git responses.</param>
        /// <param name="targetDirectory">The optional external Cargo output directory.</param>
        /// <returns>The captured output, or an empty string for inherited output.</returns>
        private static async Task<string> Run(string executable, string directory, string[] arguments, bool capture = false, string? targetDirectory = null)
        {
            var start = new ProcessStartInfo(executable)
            {
                WorkingDirectory = directory,
                UseShellExecute = false,
                RedirectStandardOutput = capture,
            };
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            if (targetDirectory is not null)
            {
                start.Environment["CARGO_TARGET_DIR"] = targetDirectory;
            }

            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(CommandTimeoutMinutes));
            using var process = new Process { StartInfo = start };
            if (!process.Start())
            {
                throw new InvalidOperationException($"Could not start {executable}.");
            }

            try
            {
                var output = capture ? await ReadSmallOutput(process.StandardOutput, timeout.Token) : string.Empty;
                await process.WaitForExitAsync(timeout.Token);
                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException($"{executable} failed with exit code {process.ExitCode}. Inspect its preceding diagnostics; cached source/build output is retained.");
                }

                return output;
            }
            catch (Exception exception) when (exception is OperationCanceledException or IOException or InvalidOperationException)
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    using var cleanupTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(CleanupTimeoutSeconds));
                    await process.WaitForExitAsync(cleanupTimeout.Token);
                }

                throw;
            }
        }

        /// <summary>Reads only small Git metadata responses and rejects oversized output.</summary>
        /// <param name="reader">The child's standard output reader.</param>
        /// <param name="cancellationToken">The bounded command cancellation token.</param>
        /// <returns>The complete small metadata response.</returns>
        private static async Task<string> ReadSmallOutput(StreamReader reader, CancellationToken cancellationToken)
        {
            var output = new StringBuilder();
            var buffer = new char[256];
            int count;
            while ((count = await reader.ReadAsync(buffer.AsMemory(), cancellationToken)) != 0)
            {
                if (output.Length + count > CaptureLimit)
                {
                    throw new InvalidOperationException("Git metadata output exceeded its limit; cached source is preserved.");
                }

                _ = output.Append(buffer, 0, count);
            }

            return output.ToString();
        }
    }
}
