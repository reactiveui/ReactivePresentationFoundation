#!/usr/bin/env dotnet
// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Runs a command under a private headless Weston compositor so Wayland clients have a display on CI runners.
// Usage: dotnet run tools/RunUnderWeston.cs -- <command> [arguments...]
#:include WestonCapabilities.cs
using System.Diagnostics;

return await RPF.Tools.RunUnderWeston.Execute(args);

namespace RPF.Tools
{
    /// <summary>Starts a headless Weston compositor, runs one command against it, then stops the compositor.</summary>
    internal static class RunUnderWeston
    {
        /// <summary>The Wayland socket name the compositor creates.</summary>
        private const string SocketName = "rpf-ci-wayland";

        /// <summary>The runtime directory variable both processes use to find the socket.</summary>
        private const string RuntimeDirectoryVariable = "XDG_RUNTIME_DIR";

        /// <summary>The seconds to wait for the compositor socket.</summary>
        private const int StartupSeconds = 30;

        /// <summary>The milliseconds between socket checks.</summary>
        private const int PollMilliseconds = 100;

        /// <summary>The exit code for invalid usage.</summary>
        private const int UsageExitCode = 2;

        /// <summary>Runs the command under the compositor.</summary>
        /// <param name="args">The command followed by its arguments.</param>
        /// <returns>The command exit code.</returns>
        internal static async Task<int> Execute(string[] args)
        {
            if (args.Length == 0)
            {
                await Console.Error.WriteLineAsync("Usage: dotnet run tools/RunUnderWeston.cs -- <command> [arguments...]");
                return UsageExitCode;
            }

            var runtimeDirectory = Path.Combine(Path.GetTempPath(), $"rpf-weston-{Guid.NewGuid():N}");
            _ = Directory.CreateDirectory(runtimeDirectory);
            var fakeSeat = await HasFakeSeat();
            using var compositor = StartCompositor(runtimeDirectory, fakeSeat);
            try
            {
                await WaitForSocket(compositor, Path.Combine(runtimeDirectory, SocketName));
                return await RunCommand(args, runtimeDirectory);
            }
            finally
            {
                if (!compositor.HasExited)
                {
                    compositor.Kill(true);
                    await compositor.WaitForExitAsync();
                }

                Directory.Delete(runtimeDirectory, true);
            }
        }

        /// <summary>Starts Weston with the headless backend.</summary>
        /// <param name="runtimeDirectory">The private runtime directory.</param>
        /// <param name="fakeSeat">Whether Weston supports a fake input seat.</param>
        /// <returns>The compositor process.</returns>
        private static Process StartCompositor(string runtimeDirectory, bool fakeSeat)
        {
            var start = new ProcessStartInfo("weston") { UseShellExecute = false };
            start.ArgumentList.Add("--backend=headless");
            if (fakeSeat)
            {
                start.ArgumentList.Add("--fake-seat");
            }

            start.ArgumentList.Add($"--socket={SocketName}");
            start.ArgumentList.Add("--idle-time=0");
            start.Environment[RuntimeDirectoryVariable] = runtimeDirectory;
            return Process.Start(start) ?? throw new InvalidOperationException("Could not start weston.");
        }

        /// <summary>Checks whether the installed Weston exposes its fake-seat option.</summary>
        /// <returns>Whether Weston can create a seat for clipboard and input-dependent tests.</returns>
        private static async Task<bool> HasFakeSeat()
        {
            var start = new ProcessStartInfo("weston") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            start.ArgumentList.Add("--help");
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start weston.");
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            var outputText = await output;
            var errorText = await error;
            return process.ExitCode == 0 && (WestonCapabilities.SupportsFakeSeat(outputText) || WestonCapabilities.SupportsFakeSeat(errorText));
        }

        /// <summary>Waits until the compositor has created its socket.</summary>
        /// <param name="compositor">The compositor process.</param>
        /// <param name="socket">The expected socket path.</param>
        /// <returns>A task that completes when the socket exists.</returns>
        private static async Task WaitForSocket(Process compositor, string socket)
        {
            using var startup = new CancellationTokenSource(TimeSpan.FromSeconds(StartupSeconds));
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(PollMilliseconds));
            while (!File.Exists(socket))
            {
                if (compositor.HasExited)
                {
                    throw new InvalidOperationException($"weston exited with code {compositor.ExitCode} before it created {socket}.");
                }

                if (!await timer.WaitForNextTickAsync(startup.Token))
                {
                    break;
                }
            }
        }

        /// <summary>Runs the requested command with the compositor environment.</summary>
        /// <param name="args">The command followed by its arguments.</param>
        /// <param name="runtimeDirectory">The private runtime directory.</param>
        /// <returns>The command exit code.</returns>
        private static async Task<int> RunCommand(string[] args, string runtimeDirectory)
        {
            var start = new ProcessStartInfo(args[0]) { UseShellExecute = false };
            for (var index = 1; index < args.Length; index++)
            {
                start.ArgumentList.Add(args[index]);
            }

            start.Environment[RuntimeDirectoryVariable] = runtimeDirectory;
            start.Environment["WAYLAND_DISPLAY"] = SocketName;
            using var process = Process.Start(start) ?? throw new InvalidOperationException($"Could not start {args[0]}.");
            await process.WaitForExitAsync();
            return process.ExitCode;
        }
    }
}
