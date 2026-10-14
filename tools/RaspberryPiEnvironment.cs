// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;

return await RPF.Tools.RaspberryPiEnvironment.ExecuteAsync(args);

namespace RPF.Tools
{
    /// <summary>Checks, prepares, and runs browser acceptance commands on Raspberry Pi OS.</summary>
    internal static class RaspberryPiEnvironment
    {
        /// <summary>The exit code for invalid command-line arguments.</summary>
        private const int UsageErrorExitCode = 2;

        /// <summary>The check deadline in minutes.</summary>
        private const int CheckTimeoutMinutes = 5;

        /// <summary>The preparation and run deadline in minutes.</summary>
        private const int PrepareTimeoutMinutes = 180;

        /// <summary>The environment inspection mode.</summary>
        private const string CheckMode = "check";

        /// <summary>The environment preparation mode.</summary>
        private const string PrepareMode = "prepare";

        /// <summary>The application execution mode.</summary>
        private const string RunMode = "run";

        /// <summary>The script inspection mode.</summary>
        private const string PlanMode = "plan";

        /// <summary>Configures readable JSON evidence.</summary>
        private static readonly System.Text.Json.JsonSerializerOptions ReportOptions = new() { WriteIndented = true };

        /// <summary>Executes the selected environment action or prints its plan.</summary>
        /// <param name="args">Command-line arguments.</param>
        /// <returns>The command or usage exit code.</returns>
        internal static async Task<int> ExecuteAsync(string[] args)
        {
            if (args.Length == 0 || args[0] is "-h" or "--help")
            {
                await PrintUsage();
                return 0;
            }

            if (!IsSupportedMode(args[0]))
            {
                await PrintUsage();
                return UsageErrorExitCode;
            }

            var options = ParseOptions(args);

            if (options is null)
            {
                await Console.Error.WriteLineAsync("Unknown or incomplete option.");
                return UsageErrorExitCode;
            }

            var error = ValidateOptions(options);
            if (error is not null)
            {
                await Console.Error.WriteLineAsync(error);
                return UsageErrorExitCode;
            }

            var script = CreateScript(options);
            if (options.Mode == PlanMode)
            {
                await Console.Out.WriteAsync(script);
                return 0;
            }

            return await RunAndReportAsync(options, script);
        }

        /// <summary>Parses the action settings without starting a process.</summary>
        /// <param name="args">Command-line arguments.</param>
        /// <returns>The resulting action settings or output.</returns>
        private static Options? ParseOptions(string[] args)
        {
            var mode = args[0];
            var options = new Options(
                mode,
                mode == PlanMode ? PrepareMode : mode,
                null,
                Environment.CurrentDirectory,
                mode == PlanMode ? string.Empty : Path.GetFullPath(
                    $"raspberry-pi-{mode}-{TimeProvider.System.GetUtcNow():yyyyMMddTHHmmss}.json"),
                false,
                []);

            for (var index = 1; index < args.Length; index++)
            {
                var argument = args[index];
                if (argument == "--install-dependencies")
                {
                    options = options with { InstallDependencies = true };
                }
                else if (argument == "--" && (mode != PlanMode || options.ActionMode == RunMode))
                {
                    return options with { Command = args[(index + 1)..] };
                }
                else if (index + 1 < args.Length)
                {
                    index++;
                    options = ReadOption(options, argument, args[index]);
                    if (options is null)
                    {
                        return null;
                    }
                }
                else
                {
                    return null;
                }
            }

            return options;
        }

        /// <summary>Applies an option with its required value.</summary>
        /// <param name="options">The selected action settings.</param>
        /// <param name="argument">The option name.</param>
        /// <param name="value">The option or shell argument value.</param>
        /// <returns>The resulting action settings or output.</returns>
        private static Options? ReadOption(Options options, string argument, string value)
        {
            return argument switch
            {
                "--host" => options with { Host = value },
                "--repo" => options with { Repository = value },
                "--evidence" => options with { Evidence = Path.GetFullPath(value) },
                "--for" when options.Mode == PlanMode => options with { ActionMode = value },
                _ => null,
            };
        }

        /// <summary>Returns a usage error for invalid action settings.</summary>
        /// <param name="options">The selected action settings.</param>
        /// <returns>The resulting action settings or output.</returns>
        private static string? ValidateOptions(Options options)
        {
            var destinationError = ValidateDestination(options);
            if (destinationError is not null)
            {
                return destinationError;
            }

            if (options.InstallDependencies && options.ActionMode != PrepareMode)
            {
                return "Dependency installation is available only in prepare mode.";
            }

            if (options.ActionMode == RunMode && options.Command.Length == 0)
            {
                return "Run mode needs a command after --.";
            }

            return options.Host is not null && !options.Repository.StartsWith('/')
                ? "SSH requires an absolute remote --repo path."
                : null;
        }

        /// <summary>Checks whether a mode is supported.</summary>
        /// <param name="mode">The selected CLI mode.</param>
        /// <returns>The resulting action settings or output.</returns>
        private static bool IsSupportedMode(string mode)
        {
            return mode is CheckMode or PrepareMode or RunMode or PlanMode;
        }

        /// <summary>Validates the plan action and SSH destination.</summary>
        /// <param name="options">The selected action settings.</param>
        /// <returns>The resulting action settings or output.</returns>
        private static string? ValidateDestination(Options options)
        {
            if (options.Mode == PlanMode)
            {
                if (!IsSupportedMode(options.ActionMode) || options.ActionMode == PlanMode)
                {
                    return "Plan mode needs --for check, prepare, or run.";
                }

                return options.Host is null ? null : "Plan mode prints a local shell script and does not use --host.";
            }

            return options.Host is not null && (options.Host.StartsWith('-') || ContainsWhitespace(options.Host))
                ? "SSH host must not start with '-' or contain whitespace."
                : null;
        }

        /// <summary>Prints the supported actions and options.</summary>
        /// <returns>A task that completes after the operation.</returns>
        private static async Task PrintUsage()
        {
            await Console.Out.WriteLineAsync(
                $"Usage: dotnet run tools/RaspberryPiEnvironment.cs -- {CheckMode}|{PrepareMode}|{RunMode}|{PlanMode} [options]");
            await Console.Out.WriteLineAsync("Use --help to show this text.");
            await Console.Out.WriteLineAsync("Options: --host user@pi, --repo path, --evidence path.json");
            await Console.Out.WriteLineAsync($"         --install-dependencies ({PrepareMode} only)");
            await Console.Out.WriteLineAsync($"         --for {CheckMode}|{PrepareMode}|{RunMode} ({PlanMode} only)");
            await Console.Out.WriteLineAsync($"         -- command arguments ({RunMode} only)");
        }

        /// <summary>Checks whether an SSH destination contains whitespace.</summary>
        /// <param name="value">The option or shell argument value.</param>
        /// <returns>The resulting action settings or output.</returns>
        private static bool ContainsWhitespace(string value)
        {
            foreach (var character in value)
            {
                if (char.IsWhiteSpace(character))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Quotes a single argument for a Bash command.</summary>
        /// <param name="value">The option or shell argument value.</param>
        /// <returns>The resulting action settings or output.</returns>
        private static string QuoteForShell(string value)
        {
            return $"'{value.Replace("'", "'\"'\"'", StringComparison.Ordinal)}'";
        }

        /// <summary>Builds the selected Pi environment script.</summary>
        /// <param name="options">The selected action settings.</param>
        /// <returns>The resulting action settings or output.</returns>
        private static string CreateScript(Options options)
        {
            var script = CreateEnvironmentScript(options.Repository);

            if (options.ActionMode == PrepareMode)
            {
                AppendPreparation(script, options);
            }
            else if (options.ActionMode == RunMode)
            {
                AppendRun(script, options.Command);
            }

            return script.ToString().ReplaceLineEndings("\n");
        }

        /// <summary>Creates the hardware guards and environment observations.</summary>
        /// <param name="repository">The target checkout path.</param>
        /// <returns>The resulting action settings or output.</returns>
        private static StringBuilder CreateEnvironmentScript(string repository)
        {
            var script = new StringBuilder("""
                #!/usr/bin/env bash
                set -eu
                echo '=== identity ==='
                cat /etc/os-release
                uname -a
                test "$(uname -m)" = aarch64 || { echo 'BLOCKED: 64-bit ARM kernel required'; exit 3; }
                test "$(getconf LONG_BIT)" = 64 || { echo 'BLOCKED: 64-bit userspace required'; exit 3; }
                test -r /proc/device-tree/model || { echo 'BLOCKED: physical Pi model unavailable'; exit 3; }
                model=$(tr -d '\000' < /proc/device-tree/model)
                printf 'model=%s\n' "$model"
                case "$model" in *'Raspberry Pi'*) ;; *) echo 'BLOCKED: Raspberry Pi hardware required'; exit 3;; esac
                grep -Rqs 'archive.raspberrypi.com' /etc/apt/sources.list /etc/apt/sources.list.d 2>/dev/null || { echo 'BLOCKED: Raspberry Pi OS archive origin absent'; exit 3; }
                . /etc/os-release
                case "${ID:-} ${ID_LIKE:-}" in *debian*|*raspbian*) ;; *) echo 'BLOCKED: Debian-based Raspberry Pi OS required'; exit 3;; esac
                echo '=== session and devices ==='
                printf 'DISPLAY=%s\nWAYLAND_DISPLAY=%s\nXDG_RUNTIME_DIR=%s\nXDG_SESSION_TYPE=%s\n' "${DISPLAY:-}" "${WAYLAND_DISPLAY:-}" "${XDG_RUNTIME_DIR:-}" "${XDG_SESSION_TYPE:-}"
                id
                ls -l /dev/dri /dev/snd 2>/dev/null || true
                echo '=== toolchains ==='
                for tool in dotnet cargo rustup clang pkg-config gst-inspect-1.0; do command -v "$tool" || true; done
                dotnet --info || true
                cargo --version || true
                rustup show active-toolchain || true
                echo '=== GPU and audio diagnostics (observations only) ==='
                for tool in eglinfo glxinfo; do if command -v "$tool" >/dev/null; then timeout 20 "$tool" -B 2>&1 || true; fi; done
                if command -v wpctl >/dev/null; then timeout 10 wpctl status 2>&1 || true; fi
                if command -v gst-inspect-1.0 >/dev/null; then
                  for plugin in playbin glimagesink autoaudiosink avdec_h264 opusdec; do timeout 10 gst-inspect-1.0 "$plugin" 2>&1 || true; done
                fi
                """);

            _ = script.Append(System.Globalization.CultureInfo.InvariantCulture, $"""

                cd {QuoteForShell(repository)}
                test -f RPF.slnx
                git rev-parse HEAD
                git status --short
                """);

            return script;
        }

        /// <summary>Appends optional package installation and native build commands.</summary>
        /// <param name="script">The generated shell script.</param>
        /// <param name="options">The selected action settings.</param>
        private static void AppendPreparation(StringBuilder script, Options options)
        {
            if (options.InstallDependencies)
            {
                _ = script.Append("""
        sudo apt-get update
        sudo apt-get install -y \
          build-essential ca-certificates clang cmake curl git gperf pkg-config \
          libdbus-1-dev libegl1-mesa-dev libfreetype6-dev libges-1.0-dev \
          libgl1-mesa-dri libgles2-mesa-dev libglib2.0-dev \
          libgstreamer-plugins-bad1.0-dev libgstreamer-plugins-base1.0-dev \
          libgstrtspserver-1.0-dev libharfbuzz-dev liblzma-dev libudev-dev \
          libunwind-dev libvulkan1 libx11-dev libxcb-render0-dev \
          libxcb-shape0-dev libxcb-xfixes0-dev libxkbcommon-x11-0 \
          libxkbcommon-dev libxmu-dev llvm-dev m4 xorg-dev \
          gstreamer1.0-libav gstreamer1.0-plugins-bad \
          gstreamer1.0-plugins-base gstreamer1.0-plugins-good \
          gstreamer1.0-plugins-ugly gstreamer1.0-tools mesa-utils \
          mesa-utils-extra
        """);
            }

            _ = script.Append("""
        dotnet --version
        cargo build --locked --release --manifest-path native/rpf-native/Cargo.toml
        cargo build --locked --release --manifest-path native/rpf-window/Cargo.toml
        mkdir -p artifacts/native/linux-arm64
        cp native/rpf-native/target/release/librpf_native.so artifacts/native/linux-arm64/
        cp native/rpf-window/target/release/librpf_window.so artifacts/native/linux-arm64/
        dotnet run tools/BuildServoEngine.cs
        dotnet run tools/BuildServoAdapter.cs
        echo '=== artifact hashes and dynamic dependencies ==='
        find artifacts/native/linux-arm64 artifacts/servo-engine/linux-arm64 artifacts/servo-native/linux-arm64 -type f -name '*.so' -exec sha256sum {} \; -exec ldd {} \;
        dpkg-query -W -f='${Package}=${Version}\n'
        """);
        }

        /// <summary>Appends the desktop requirement and quoted application command.</summary>
        /// <param name="script">The generated shell script.</param>
        /// <param name="command">The application and its arguments.</param>
        private static void AppendRun(StringBuilder script, string[] command)
        {
            _ = script.Append("""
        test -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" || { echo 'BLOCKED: desktop session required'; exit 3; }
        """);

            foreach (var item in command)
            {
                _ = script.Append(System.Globalization.CultureInfo.InvariantCulture, $" {QuoteForShell(item)}");
            }

            _ = script.AppendLine();
        }

        /// <summary>Configures the local Bash or existing SSH client.</summary>
        /// <param name="host">The optional SSH destination.</param>
        /// <returns>The resulting action settings or output.</returns>
        private static ProcessStartInfo CreateStartInfo(string? host)
        {
            var start = new ProcessStartInfo(host is null ? "bash" : "ssh")
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            if (host is not null)
            {
                start.ArgumentList.Add("-o");
                start.ArgumentList.Add("BatchMode=yes");
                start.ArgumentList.Add("-o");
                start.ArgumentList.Add("ConnectTimeout=15");
                start.ArgumentList.Add(host);
                start.ArgumentList.Add("bash -s");
            }
            else
            {
                start.ArgumentList.Add("-s");
            }

            return start;
        }

        /// <summary>Runs the environment action and retains its outcome.</summary>
        /// <param name="options">The selected action settings.</param>
        /// <param name="script">The generated shell script.</param>
        /// <returns>The resulting action settings or output.</returns>
        private static async Task<int> RunAndReportAsync(Options options, string script)
        {
            var started = TimeProvider.System.GetUtcNow();

            var transcript = $"{options.Evidence}.log";

            _ = Directory.CreateDirectory(Path.GetDirectoryName(options.Evidence)!);

            var exitCode = 1;

            string? failure = null;

            try
            {
                exitCode = await RunProcessAsync(options, script, transcript);
            }
            catch (Exception exception) when (
                exception is System.ComponentModel.Win32Exception
                    or IOException
                    or InvalidOperationException
                    or TimeoutException)
            {
                failure = exception.Message;
                await Console.Error.WriteLineAsync(failure);
            }

            await WriteReportAsync(options, started, transcript, exitCode, failure);
            return exitCode;
        }

        /// <summary>Runs and drains the owned process within its deadline.</summary>
        /// <param name="options">The selected action settings.</param>
        /// <param name="script">The generated shell script.</param>
        /// <param name="transcript">The local transcript path.</param>
        /// <returns>The resulting action settings or output.</returns>
        private static async Task<int> RunProcessAsync(Options options, string script, string transcript)
        {
            await using var log = new StreamWriter(transcript);
            using var logLock = new SemaphoreSlim(1, 1);
            using var timeout = new CancellationTokenSource(
                TimeSpan.FromMinutes(options.ActionMode == CheckMode ? CheckTimeoutMinutes : PrepareTimeoutMinutes));
            using var process = Process.Start(CreateStartInfo(options.Host))
                ?? throw new InvalidOperationException("Environment command failed to start.");

            return await ExecuteProcessAsync(process, script, log, logLock, timeout);
        }

        /// <summary>Executes the script and observes both output tasks before returning.</summary>
        /// <param name="process">The owned environment process.</param>
        /// <param name="script">The generated shell script.</param>
        /// <param name="log">The shared transcript writer.</param>
        /// <param name="logLock">Serializes transcript writes.</param>
        /// <param name="timeout">The operation deadline.</param>
        /// <returns>The resulting action settings or output.</returns>
        private static async Task<int> ExecuteProcessAsync(
            Process process,
            string script,
            StreamWriter log,
            SemaphoreSlim logLock,
            CancellationTokenSource timeout)
        {
            var outputTask = CopyOutputAsync(process.StandardOutput, log, logLock, timeout.Token);

            var errorTask = CopyOutputAsync(process.StandardError, log, logLock, timeout.Token);

            try
            {
                await process.StandardInput.WriteAsync(script.AsMemory(), timeout.Token);
                process.StandardInput.Close();
                await process.WaitForExitAsync(timeout.Token);
                return process.ExitCode;
            }
            catch (OperationCanceledException exception)
            {
                throw new TimeoutException(
                    "Environment command exceeded its deadline. Remote SSH children may require cleanup on the Pi.",
                    exception);
            }
            finally
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                        await process.WaitForExitAsync();
                    }
                }
                finally
                {
                    try
                    {
                        await Task.WhenAll(outputTask, errorTask);
                    }
                    catch (OperationCanceledException) when (timeout.IsCancellationRequested)
                    {
                        // The deadline canceled both readers; both tasks have been observed.
                    }
                }
            }
        }

        /// <summary>Serializes process output to the transcript and console.</summary>
        /// <param name="reader">A redirected output reader.</param>
        /// <param name="log">The shared transcript writer.</param>
        /// <param name="logLock">Serializes transcript writes.</param>
        /// <param name="cancellationToken">The operation deadline token.</param>
        /// <returns>A task that completes after the operation.</returns>
        private static async Task CopyOutputAsync(
            StreamReader reader,
            StreamWriter log,
            SemaphoreSlim logLock,
            CancellationToken cancellationToken)
        {
            while (await reader.ReadLineAsync(cancellationToken) is { } line)
            {
                await logLock.WaitAsync(cancellationToken);
                try
                {
                    await log.WriteLineAsync(line);
                    await Console.Out.WriteLineAsync(line);
                }
                finally
                {
                    _ = logLock.Release();
                }
            }
        }

        /// <summary>Writes command evidence without asserting hardware acceptance.</summary>
        /// <param name="options">The selected action settings.</param>
        /// <param name="started">The command start time.</param>
        /// <param name="transcript">The local transcript path.</param>
        /// <param name="exitCode">The command exit code.</param>
        /// <param name="failure">The captured failure message.</param>
        /// <returns>A task that completes after the operation.</returns>
        private static async Task WriteReportAsync(
            Options options,
            DateTimeOffset started,
            string transcript,
            int exitCode,
            string? failure)
        {
            var report = new JsonObject
            {
                ["mode"] = options.ActionMode,

                ["host"] = options.Host ?? "local",

                ["repository"] = options.Repository,

                ["startedUtc"] = started.ToString("O", System.Globalization.CultureInfo.InvariantCulture),

                ["finishedUtc"] = TimeProvider.System.GetUtcNow().ToString("O", System.Globalization.CultureInfo.InvariantCulture),

                [nameof(exitCode)] = exitCode,

                ["status"] = exitCode == 0 ? "command-completed" : "failed-or-blocked",

                [nameof(failure)] = failure,

                [nameof(transcript)] = transcript,

                ["physicalGpuMediaVerified"] = false,

                ["verificationNote"] = "Command success does not prove browser rendering, hardware acceleration, sound, video playback or smooth scrolling. " +
                    "Attach observed Pi acceptance evidence separately.",
            };
            await File.WriteAllTextAsync(
                options.Evidence,
                report.ToJsonString(ReportOptions));
            await Console.Out.WriteLineAsync($"Evidence: {options.Evidence}");
        }

        /// <summary>Holds the selected action and its command-line settings.</summary>
        /// <param name="Mode">The requested CLI mode.</param>
        /// <param name="ActionMode">The action to execute or plan.</param>
        /// <param name="Host">The optional existing SSH destination.</param>
        /// <param name="Repository">The target checkout path.</param>
        /// <param name="Evidence">The local JSON evidence path.</param>
        /// <param name="InstallDependencies">Whether preparation includes APT installation.</param>
        /// <param name="Command">The application arguments for run mode.</param>
        private sealed record Options(
            string Mode,
            string ActionMode,
            string? Host,
            string Repository,
            string Evidence,
            bool InstallDependencies,
            string[] Command);
    }
}
