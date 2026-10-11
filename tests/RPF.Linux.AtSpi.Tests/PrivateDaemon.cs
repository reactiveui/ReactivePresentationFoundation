// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>Owns a D-Bus daemon started for one test, so no test touches the user's bus.</summary>
internal sealed class PrivateDaemon : IDisposable
{
    /// <summary>Bounds process startup and retirement.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>The daemon subprocess.</summary>
    private readonly Process _process;

    /// <summary>The daemon's socket file.</summary>
    private readonly string _socketPath;

    /// <summary>Initializes a new instance of the <see cref="PrivateDaemon"/> class.</summary>
    /// <param name="process">The daemon subprocess.</param>
    /// <param name="address">Its address.</param>
    /// <param name="socketPath">Its socket file.</param>
    private PrivateDaemon(Process process, string address, string socketPath)
    {
        _process = process;
        _socketPath = socketPath;
        Address = address;
    }

    /// <summary>Gets the daemon's address.</summary>
    internal string Address { get; }

    /// <inheritdoc/>
    public void Dispose() => Retire(_process, _socketPath);

    /// <summary>Starts a daemon.</summary>
    /// <returns>The running daemon.</returns>
    internal static async Task<PrivateDaemon> StartAsync()
    {
        var socketPath = Path.Join(Path.GetTempPath(), $"rpf-atspi-{Guid.NewGuid():N}.sock");
        var process = new Process
        {
            StartInfo = new("dbus-daemon")
            {
                ArgumentList = { "--session", "--nofork", "--print-address=1", $"--address=unix:path={socketPath}" },
                RedirectStandardOutput = true,
                UseShellExecute = false,
            },
        };
        _ = process.Start();
        try
        {
            var address = await process.StandardOutput.ReadLineAsync().WaitAsync(Deadline);
            return string.IsNullOrWhiteSpace(address)
                ? throw new InvalidOperationException("The private daemon did not publish an address.")
                : new(process, address, socketPath);
        }
        catch
        {
            Retire(process, socketPath);
            throw;
        }
    }

    /// <summary>Stops a daemon and removes its socket.</summary>
    /// <param name="process">The daemon.</param>
    /// <param name="socketPath">Its socket file.</param>
    private static void Retire(Process process, string socketPath)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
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
