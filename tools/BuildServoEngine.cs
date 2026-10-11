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
#:include ServoWebGlPatch.cs
#:include ServoBuildInputs.cs

using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

return await RPF.Tools.BuildServoEngine.Execute(args);

namespace RPF.Tools
{
    /// <summary>Builds the pinned third-party Servo C API in an external cache.</summary>
    internal static class BuildServoEngine
    {
        /// <summary>The audited upstream source revision.</summary>
        private const string Revision = "d3c09dcb1e33f1106af961a2bb2e9db953b1edf8";

        /// <summary>The corresponding upstream release.</summary>
        private const string Release = "v0.9.0";

        /// <summary>The explicitly selected Rust toolchain.</summary>
        private const string Toolchain = "1.99.1";

        /// <summary>The upstream source location.</summary>
        private const string Repository = "https://github.com/servo/servo.git";

        /// <summary>The maximum captured Git response size.</summary>
        private const int CaptureLimit = 4096;

        /// <summary>The child command timeout in minutes.</summary>
        private const int CommandTimeoutMinutes = 60;

        /// <summary>The native Cargo build timeout in minutes.</summary>
        private const int BuildTimeoutMinutes = 240;

        /// <summary>The termination wait in seconds.</summary>
        private const int CleanupTimeoutSeconds = 30;

        /// <summary>The largest accepted Cargo job count.</summary>
        private const int MaximumBuildJobs = 64;

        /// <summary>Runs the source build and copies its library into repository artifacts.</summary>
        /// <param name="args">Optionally select the matching system toolchain.</param>
        /// <returns>Zero for success, otherwise one.</returns>
        internal static async Task<int> Execute(string[] args)
        {
            try
            {
                var (runtime, rustTarget, libraryName) = ValidateHost(args);
                var useSystemToolchain = args.Length == 1;
                var root = GetRepositoryRoot();

                var cache = GetCacheDirectory();
                _ = Directory.CreateDirectory(cache);
                await using var cacheLock = new FileStream(Path.Combine(cache, "build.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                var source = await GetVerifiedSource(cache);
                var target = Path.Combine(cache, "target", runtime);
                await Console.Out.WriteLineAsync($"Building third-party Servo {Release} ({Revision}) for {runtime}. Source/cache: {cache}");
                await Console.Out.WriteLineAsync($"Cargo build timeout is {BuildTimeoutMinutes} minutes. Install upstream system build dependencies first.");

                var cargoArguments = await GetCargoArguments(cache, rustTarget, useSystemToolchain);
                var inputs = await ServoBuildInputs.Capture(root, ServoEngineExtension.RepositoryModules);
                var extension = new ServoEngineExtension(root, source);
                string angleDirectory;
                try
                {
                    angleDirectory = await Run(
                        "cargo",
                        source,
                        cargoArguments,
                        targetDirectory: target,
                        readAngleOutput: OperatingSystem.IsWindows());
                }
                finally
                {
                    extension.Restore();
                }

                await VerifySource(source);
                var verifiedInputs = await ServoBuildInputs.Capture(root, ServoEngineExtension.RepositoryModules);
                if (!string.Equals(inputs, verifiedInputs, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("First-party Servo build inputs changed during the build; the artifact was not published.");
                }

                var output = Path.Combine(root, "artifacts", "servo-engine", runtime);
                CopyNotices(source, output);
                await CopyArtifact(root, Path.Combine(target, rustTarget, "release"), runtime, libraryName, cargoArguments, angleDirectory, inputs);
                return 0;
            }
            catch (Exception exception) when (exception is ArgumentException or IOException or InvalidDataException or InvalidOperationException
                or Win32Exception or NotSupportedException or OperationCanceledException or UnauthorizedAccessException or JsonException)
            {
                await Console.Error.WriteLineAsync($"Servo engine build failed: {exception.Message}");
                return 1;
            }
        }

        /// <summary>Validates the working directory used to locate repository build inputs.</summary>
        /// <returns>The repository root.</returns>
        private static string GetRepositoryRoot()
        {
            var root = Directory.GetCurrentDirectory();
            if (!File.Exists(Path.Combine(root, "tools", "BuildServoEngine.cs")))
            {
                throw new InvalidOperationException("Run this helper from the ReactivePresentationFoundation repository root.");
            }

            return root;
        }

        /// <summary>Copies the license documents shipped in the pinned Servo checkout.</summary>
        /// <param name="source">The verified Servo checkout.</param>
        /// <param name="output">The runtime artifact directory.</param>
        private static void CopyNotices(string source, string output)
        {
            var notices = Path.Combine(output, "licenses", "servo");
            _ = Directory.CreateDirectory(notices);
            foreach (var name in new[] { "LICENSE", "LICENSE_WHATWG_SPECS", "resources/resource_protocol/license.html" })
            {
                File.Copy(Path.Combine(source, name), Path.Combine(notices, Path.GetFileName(name)), overwrite: true);
            }
        }

        /// <summary>Initializes or reuses the verified pinned checkout.</summary>
        /// <param name="cache">The external cache directory.</param>
        /// <returns>The clean source directory.</returns>
        private static async Task<string> GetVerifiedSource(string cache)
        {
            var source = Path.Combine(cache, "source");
            if (!Directory.Exists(source))
            {
                await Run("git", cache, ["clone", "--config", "core.autocrlf=false", "--depth", "1", "--branch", Release, "--single-branch", Repository, source]);
            }

            await VerifySource(source);
            return source;
        }

        /// <summary>Gets an external cache in the user's profile.</summary>
        /// <returns>The pinned engine cache directory.</returns>
        private static string GetCacheDirectory()
        {
            var overridePath = Environment.GetEnvironmentVariable("RPF_SERVO_BUILD_CACHE");
            if (!string.IsNullOrWhiteSpace(overridePath))
            {
                if (!Path.IsPathFullyQualified(overridePath))
                {
                    throw new InvalidOperationException("RPF_SERVO_BUILD_CACHE must be an absolute directory path.");
                }

                return overridePath;
            }

            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!Path.IsPathFullyQualified(home) || (OperatingSystem.IsLinux() && home.StartsWith("/mnt/", StringComparison.Ordinal)))
            {
                throw new InvalidOperationException("A Linux home directory outside /mnt is required for the external Servo source/build cache.");
            }

            var cache = OperatingSystem.IsWindows()
                ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
                : Path.Combine(home, ".cache");
            return Path.Combine(cache, "rpf", "servo", Revision);
        }

        /// <summary>Validates the command arguments and host architecture.</summary>
        /// <param name="args">The supplied arguments.</param>
        /// <returns>The RPF runtime identifier, Cargo target triple and native library filename.</returns>
        private static (string Runtime, string RustTarget, string LibraryName) ValidateHost(string[] args)
        {
            if (args is not ([] or ["--system-rust"]))
            {
                throw new ArgumentException("Usage: dotnet run tools/BuildServoEngine.cs [-- --system-rust] (from the repository root).", nameof(args));
            }

            return (OperatingSystem.IsWindows(), OperatingSystem.IsLinux(), RuntimeInformation.OSArchitecture) switch
            {
                (true, false, Architecture.X64) => ("win-x64", "x86_64-pc-windows-msvc", "servo_capi.dll"),
                (false, true, Architecture.X64) => ("linux-x64", "x86_64-unknown-linux-gnu", "libservo_capi.so"),
                (false, true, Architecture.Arm64) => ("linux-arm64", "aarch64-unknown-linux-gnu", "libservo_capi.so"),
                _ => throw new PlatformNotSupportedException("Servo source builds support Windows x64 and Linux x64 or arm64."),
            };
        }

        /// <summary>Prepares the exact pinned toolchain and selects native build arguments.</summary>
        /// <param name="cache">The external cache directory.</param>
        /// <param name="rustTarget">The Cargo target triple.</param>
        /// <param name="useSystemToolchain">Whether to use an independently installed toolchain.</param>
        /// <returns>The full Cargo argument list.</returns>
        private static async Task<string[]> GetCargoArguments(string cache, string rustTarget, bool useSystemToolchain)
        {
            var arguments = new List<string>();
            if (useSystemToolchain)
            {
                await VerifyToolchain(cache, "rustc");
                await VerifyToolchain(cache, "cargo");
            }
            else
            {
                // The host must match the MSVC target on Windows; a GNU default host would compile build scripts with MinGW.
                var toolchain = OperatingSystem.IsWindows() ? $"{Toolchain}-{rustTarget}" : Toolchain;
                await Run("rustup", cache, ["toolchain", "install", toolchain, "--profile", "minimal"]);
                await Run("rustup", cache, ["target", "add", "--toolchain", toolchain, rustTarget]);
                arguments.Add($"+{toolchain}");
            }

            arguments.AddRange(
            [
                "build", "--locked", "--release", "--target", rustTarget,
                "-p", "servo-capi", "--features", "servo/webgl,servo/media-gstreamer", "--jobs", GetBuildJobs(),
            ]);
            if (OperatingSystem.IsWindows())
            {
                arguments.Add("--message-format=json-render-diagnostics");
            }

            return [.. arguments];
        }

        /// <summary>Gets the Cargo parallelism, defaulting to a memory-conservative two jobs.</summary>
        /// <returns>The job count text.</returns>
        private static string GetBuildJobs()
        {
            var text = Environment.GetEnvironmentVariable("RPF_SERVO_BUILD_JOBS");
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var jobs) && jobs is >= 1 and <= MaximumBuildJobs
                ? jobs.ToString(CultureInfo.InvariantCulture)
                : "2";
        }

        /// <summary>Verifies that a system tool matches the upstream release's toolchain.</summary>
        /// <param name="directory">The working directory.</param>
        /// <param name="executable">The Rust tool to verify.</param>
        /// <returns>A task representing the version check.</returns>
        private static async Task VerifyToolchain(string directory, string executable)
        {
            var output = await Run(executable, directory, ["--version"], capture: true);
            if (output.TrimEnd().StartsWith($"{executable} {Toolchain} ", StringComparison.Ordinal))
            {
                return;
            }

            throw new InvalidOperationException($"The system {executable} must be version {Toolchain}. Found {output.Trim()}.");
        }

        /// <summary>Copies the library and records its build provenance.</summary>
        /// <param name="root">The first-party repository root.</param>
        /// <param name="target">The external Cargo release directory.</param>
        /// <param name="runtime">The native runtime identifier.</param>
        /// <param name="libraryName">The native library filename.</param>
        /// <param name="cargoArguments">The exact Cargo arguments used for the build.</param>
        /// <param name="angleDirectory">The Windows ANGLE build script output directory, if applicable.</param>
        /// <param name="inputs">The verified first-party input hash manifest.</param>
        /// <returns>A task representing artifact creation.</returns>
        private static async Task CopyArtifact(string root, string target, string runtime, string libraryName, string[] cargoArguments, string angleDirectory, string inputs)
        {
            var library = Path.Combine(target, libraryName);
            if (!File.Exists(library))
            {
                throw new FileNotFoundException("Cargo succeeded but did not produce the expected Servo C API library.", library);
            }

            var output = Path.Combine(root, "artifacts", "servo-engine", runtime);
            _ = Directory.CreateDirectory(output);
            var destination = Path.Combine(output, libraryName);
            string[] dependencies = OperatingSystem.IsWindows() ? ["libEGL.dll", "libGLESv2.dll"] : [];
            foreach (var name in dependencies)
            {
                var dll = Path.Combine(angleDirectory, name);
                if (!File.Exists(dll))
                {
                    throw new FileNotFoundException("The Servo build did not produce a required ANGLE DLL.", dll);
                }
            }

            File.Copy(library, destination, overwrite: true);
            foreach (var dependency in dependencies)
            {
                File.Copy(Path.Combine(angleDirectory, dependency), Path.Combine(output, dependency), overwrite: true);
            }

            await using var stream = File.OpenRead(destination);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream));
            var inputHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(inputs)));
            await File.WriteAllTextAsync(Path.Combine(output, "inputs.sha256"), inputs, new UTF8Encoding(false));
            var provenance = string.Join(
                '\n',
                $"Repository: {Repository}",
                $"Release: {Release}",
                $"Revision: {Revision}",
                $"Rust toolchain: {Toolchain}",
                $"Host runtime: {runtime}",
                $"Command: cargo {string.Join(' ', cargoArguments)}",
                "Enabled build features: WebGL and GStreamer media; runtime capabilities require separate integration verification.",
                $"SHA256: {hash}",
                $"First-party input manifest SHA256: {inputHash} (inputs.sha256)",
                "Input hashes were checked before and after the build. Source hashes do not prove the executing helper was compiled from those bytes.",
                $"Built UTC: {TimeProvider.System.GetUtcNow().ToString("O", CultureInfo.InvariantCulture)}",
                $"Companion files: {string.Join(", ", dependencies)}",
                "System/shared-library dependencies are installed separately.",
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
        /// <param name="readAngleOutput">Whether to read the ANGLE directory from Cargo's structured output.</param>
        /// <returns>The captured output, or an empty string for inherited output.</returns>
        private static async Task<string> Run(string executable, string directory, string[] arguments, bool capture = false, string? targetDirectory = null, bool readAngleOutput = false)
        {
            var start = CreateProcessStart(executable, directory, arguments, capture || readAngleOutput, targetDirectory);
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(targetDirectory is null ? CommandTimeoutMinutes : BuildTimeoutMinutes));
            using var process = new Process { StartInfo = start };
            if (!process.Start())
            {
                throw new InvalidOperationException($"Could not start {executable}.");
            }

            try
            {
                var output = await ReadOutput(process, capture, readAngleOutput, timeout.Token);
                await process.WaitForExitAsync(timeout.Token);
                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException($"{executable} failed with exit code {process.ExitCode}. Inspect its preceding diagnostics; cached source/build output is retained.");
                }

                if (readAngleOutput && string.IsNullOrEmpty(output))
                {
                    throw new InvalidOperationException("Cargo did not report a mozangle build with both ANGLE runtime DLLs.");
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

        /// <summary>Configures a child process that does not use a shell.</summary>
        /// <param name="executable">The executable to start.</param>
        /// <param name="directory">The child working directory.</param>
        /// <param name="arguments">The individual command arguments.</param>
        /// <param name="capture">Whether to redirect standard output.</param>
        /// <param name="targetDirectory">The optional external Cargo output directory.</param>
        /// <returns>The child process configuration.</returns>
        private static ProcessStartInfo CreateProcessStart(string executable, string directory, string[] arguments, bool capture, string? targetDirectory)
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

            return start;
        }

        /// <summary>Reads the selected redirected output, if any.</summary>
        /// <param name="process">The active child.</param>
        /// <param name="capture">Whether to read a Git response.</param>
        /// <param name="readAngleOutput">Whether to read the ANGLE output path.</param>
        /// <param name="cancellationToken">The bounded command cancellation token.</param>
        /// <returns>The response or an empty string.</returns>
        private static async Task<string> ReadOutput(Process process, bool capture, bool readAngleOutput, CancellationToken cancellationToken)
        {
            if (readAngleOutput)
            {
                return await ReadAngleOutput(process.StandardOutput, cancellationToken);
            }

            return capture ? await ReadSmallOutput(process.StandardOutput, cancellationToken) : string.Empty;
        }

        /// <summary>Finds the ANGLE DLL pair produced by the current Cargo build.</summary>
        /// <param name="reader">The Cargo standard output reader.</param>
        /// <param name="cancellationToken">The bounded command cancellation token.</param>
        /// <returns>The matching build script's output directory.</returns>
        private static async Task<string> ReadAngleOutput(StreamReader reader, CancellationToken cancellationToken)
        {
            var angleDirectory = string.Empty;
            while (await reader.ReadLineAsync(cancellationToken) is { } line)
            {
                if (!line.StartsWith('{'))
                {
                    await Console.Out.WriteLineAsync(line);
                    continue;
                }

                using var document = JsonDocument.Parse(line);
                var message = document.RootElement;
                if (message.GetProperty("reason").GetString() == "compiler-message")
                {
                    await WriteCompilerDiagnostic(message);
                    continue;
                }

                if (message.GetProperty("reason").GetString() != "build-script-executed")
                {
                    continue;
                }

                angleDirectory = FindAngleDirectory(message) ?? angleDirectory;
            }

            return angleDirectory;
        }

        /// <summary>Writes Cargo's rendered compiler diagnostics without discarding failures.</summary>
        /// <param name="message">The structured Cargo compiler message.</param>
        /// <returns>A task representing the diagnostic write.</returns>
        private static async Task WriteCompilerDiagnostic(JsonElement message)
        {
            if (!message.GetProperty(nameof(message)).TryGetProperty("rendered", out var rendered) || rendered.ValueKind != JsonValueKind.String)
            {
                return;
            }

            await Console.Error.WriteAsync(rendered.GetString());
        }

        /// <summary>Finds the ANGLE output directory in a Cargo build-script message.</summary>
        /// <param name="message">The structured Cargo build-script message.</param>
        /// <returns>The directory when it contains both required DLLs.</returns>
        private static string? FindAngleDirectory(JsonElement message)
        {
            var package = message.GetProperty("package_id").GetString();
            var directory = message.GetProperty("out_dir").GetString();
            return package?.Contains("#mozangle@", StringComparison.Ordinal) == true &&
                Path.IsPathFullyQualified(directory ?? string.Empty) &&
                File.Exists(Path.Combine(directory!, "libEGL.dll")) &&
                File.Exists(Path.Combine(directory!, "libGLESv2.dll")) ? directory : null;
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
