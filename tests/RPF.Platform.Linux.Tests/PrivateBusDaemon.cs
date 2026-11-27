// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Platform.Linux.Tests;

/// <summary>Runs a private session bus daemon for one test, so that no desktop bus is touched.</summary>
internal sealed class PrivateBusDaemon : IDisposable
{
    /// <summary>Bounds the start and the stop of the daemon.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>The daemon process.</summary>
    private readonly Process _process;

    /// <summary>The path of the socket.</summary>
    private readonly string _socketPath;

    /// <summary>Initializes a new instance of the <see cref="PrivateBusDaemon"/> class.</summary>
    /// <param name="process">The daemon process.</param>
    /// <param name="address">The address of the bus.</param>
    /// <param name="socketPath">The path of the socket.</param>
    private PrivateBusDaemon(Process process, string address, string socketPath)
    {
        _process = process;
        _socketPath = socketPath;
        Address = address;
    }

    /// <summary>Gets the address of the bus.</summary>
    public string Address { get; }

    /// <summary>Stops the daemon.</summary>
    public void Dispose() => Retire(_process, _socketPath);

    /// <summary>Starts a daemon.</summary>
    /// <returns>The daemon.</returns>
    internal static async Task<PrivateBusDaemon> StartAsync()
    {
        var socketPath = Path.Join(Path.GetTempPath(), $"rpf-shell-{Guid.NewGuid():N}.sock");
        var process = new Process
        {
            StartInfo = new("dbus-daemon")
            {
                ArgumentList = { "--session", "--nofork", "--print-address=1", $"--address=unix:path={socketPath}" },
                RedirectStandardOutput = true,
                UseShellExecute = false,
            },
        };
        try
        {
            _ = process.Start();
            var address = await process.StandardOutput.ReadLineAsync().WaitAsync(Deadline);
            return string.IsNullOrWhiteSpace(address) ? throw new InvalidOperationException("The private daemon did not publish an address.") : new(process, address, socketPath);
        }
        catch
        {
            Retire(process, socketPath);
            throw;
        }
    }

    /// <summary>Stops a daemon process and removes its socket.</summary>
    /// <param name="process">The process.</param>
    /// <param name="socketPath">The path of the socket.</param>
    private static void Retire(Process process, string socketPath)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(true);
                _ = process.WaitForExit((int)Deadline.TotalMilliseconds);
            }

            File.Delete(socketPath);
        }
        finally
        {
            process.Dispose();
        }
    }
}
