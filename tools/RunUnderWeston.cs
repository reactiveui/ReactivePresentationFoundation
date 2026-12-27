#!/usr/bin/env dotnet
// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Provides a private Weston display until the supervising client closes standard input.
// Usage: dotnet run tools/RunUnderWeston.cs -- --serve
#:include WestonCapabilities.cs
using System.Diagnostics;
using System.Security.Cryptography;

return await RPF.Tools.RunUnderWeston.Execute(args);

namespace RPF.Tools
{
    /// <summary>Starts a private Weston compositor, publishes its connection details and owns its lifetime.</summary>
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

        /// <summary>The lower bound for a private X server display number.</summary>
        private const int MinimumPrivateDisplay = 10_000;

        /// <summary>The exclusive upper bound for a private X server display number.</summary>
        private const int MaximumPrivateDisplay = 60_000;

        /// <summary>The bytes of cryptographic Xauthority entropy.</summary>
        private const int CookieLength = 16;

        /// <summary>Serves a private display to the calling process.</summary>
        /// <param name="args">The required --serve switch.</param>
        /// <returns>The server exit code.</returns>
        internal static async Task<int> Execute(string[] args)
        {
            if (args is not ["--serve"])
            {
                await Console.Error.WriteLineAsync("Usage: dotnet run tools/RunUnderWeston.cs -- --serve");
                return UsageExitCode;
            }

            var runtimeDirectory = Directory.CreateTempSubdirectory("rpf-weston-").FullName;
            var nestedX11 = Environment.GetEnvironmentVariable("RPF_WESTON_NESTED_X11") == "1";
            Process? xvfb = null;
            try
            {
                if (OperatingSystem.IsLinux())
                {
                    File.SetUnixFileMode(runtimeDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                }

                var fakeSeat = !nestedX11 && await HasFakeSeat();
                string? display = null;
                string? authority = null;
                if (nestedX11)
                {
                    display = $":{RandomNumberGenerator.GetInt32(MinimumPrivateDisplay, MaximumPrivateDisplay)}";
                    authority = Path.Combine(runtimeDirectory, "Xauthority");
                    await CreateAuthority(authority, display);
                    xvfb = StartXvfb(display, authority);
                    if (await ReadXDisplay(xvfb) != display)
                    {
                        throw new InvalidOperationException("Xvfb reported an unexpected display number.");
                    }
                }

                using var compositor = StartCompositor(runtimeDirectory, fakeSeat, display, authority);
                try
                {
                    await WaitForSocket(compositor, Path.Combine(runtimeDirectory, SocketName));

                    // Fixed-order NUL-delimited values are data, never shell assignments.
                    await Console.Out.WriteAsync($"{runtimeDirectory}\0{SocketName}\0{display}\0{authority}\0{compositor.Id}\0{xvfb?.Id}\0");
                    await Console.Out.FlushAsync();
                    _ = await Console.In.ReadLineAsync();
                    return compositor.HasExited ? compositor.ExitCode : 0;
                }
                finally
                {
                    await Stop(compositor);
                }
            }
            finally
            {
                try
                {
                    if (xvfb is not null)
                    {
                        await Stop(xvfb);
                    }
                }
                finally
                {
                    xvfb?.Dispose();
                    Directory.Delete(runtimeDirectory, true);
                }
            }
        }

        /// <summary>Starts Weston with the headless backend.</summary>
        /// <param name="runtimeDirectory">The private runtime directory.</param>
        /// <param name="fakeSeat">Whether Weston supports a fake input seat.</param>
        /// <param name="display">The private Xvfb display for nested Weston, or null for headless Weston.</param>
        /// <param name="authority">The private Xauthority file, or null for headless Weston.</param>
        /// <returns>The compositor process.</returns>
        private static Process StartCompositor(string runtimeDirectory, bool fakeSeat, string? display, string? authority)
        {
            var start = new ProcessStartInfo("weston") { UseShellExecute = false };
            start.ArgumentList.Add(display is not null ? "--backend=x11" : "--backend=headless");
            if (display is not null)
            {
                start.ArgumentList.Add("--renderer=pixman");
                start.ArgumentList.Add("--width=1000");
                start.ArgumentList.Add("--height=700");
                start.ArgumentList.Add("--no-config");
                start.Environment["DISPLAY"] = display;
                start.Environment["XAUTHORITY"] = authority;
            }

            if (fakeSeat)
            {
                start.ArgumentList.Add("--fake-seat");
            }

            start.ArgumentList.Add($"--socket={SocketName}");
            start.ArgumentList.Add("--idle-time=0");
            start.Environment[RuntimeDirectoryVariable] = runtimeDirectory;
            return Process.Start(start) ?? throw new InvalidOperationException("Could not start weston.");
        }

        /// <summary>Creates a private random Xauthority cookie for one isolated display.</summary>
        /// <param name="authority">The private authority path.</param>
        /// <param name="display">The isolated display name.</param>
        /// <returns>The asynchronous completion.</returns>
        private static async Task CreateAuthority(string authority, string display)
        {
            await File.WriteAllBytesAsync(authority, []);
            var start = new ProcessStartInfo("xauth") { UseShellExecute = false };
            foreach (var argument in new[] { "-f", authority, "add", display, "MIT-MAGIC-COOKIE-1", Convert.ToHexString(RandomNumberGenerator.GetBytes(CookieLength)) })
            {
                start.ArgumentList.Add(argument);
            }

            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start xauth.");
            await process.WaitForExitAsync();
            if (process.ExitCode == 0)
            {
                return;
            }

            throw new InvalidOperationException("Could not create the private Xauthority cookie.");
        }

        /// <summary>Starts an isolated X server which reports its selected display number on standard output.</summary>
        /// <param name="display">The private display name.</param>
        /// <param name="authority">The private authority file.</param>
        /// <returns>The owned Xvfb process.</returns>
        private static Process StartXvfb(string display, string authority)
        {
            var start = new ProcessStartInfo("Xvfb") { UseShellExecute = false, RedirectStandardOutput = true };
            foreach (var argument in new[] { display, "-auth", authority, "-displayfd", "1", "-screen", "0", "1280x800x24", "-nolisten", "unix", "-nolisten", "tcp", "-noreset" })
            {
                start.ArgumentList.Add(argument);
            }

            return Process.Start(start) ?? throw new InvalidOperationException("Could not start Xvfb.");
        }

        /// <summary>Reads the display selected by the owned Xvfb process.</summary>
        /// <param name="xvfb">The owned server.</param>
        /// <returns>The isolated display name.</returns>
        private static async Task<string> ReadXDisplay(Process xvfb)
        {
            var number = await xvfb.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(StartupSeconds));
            if (!uint.TryParse(number, out _))
            {
                throw new InvalidOperationException("Xvfb did not report a valid display number.");
            }

            return $":{number}";
        }

        /// <summary>Stops an owned child process and its descendants.</summary>
        /// <param name="process">The owned process.</param>
        /// <returns>The asynchronous cleanup task.</returns>
        private static async Task Stop(Process process)
        {
            if (process.HasExited)
            {
                return;
            }

            try
            {
                process.Kill(true);
            }
            catch (InvalidOperationException) when (process.HasExited)
            {
                return;
            }

            await process.WaitForExitAsync();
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
    }
}
