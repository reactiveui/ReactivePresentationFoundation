// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace RPF.Platform.Linux.Tests;

/// <summary>Runs a private session bus daemon for one test, so that no desktop bus is touched.</summary>
/// <remarks>
/// The daemon gets no descriptor of the test process besides its standard streams, so it cannot keep a lock that the process inherited (such as a
/// build lock held by <c>flock</c>), and every daemon that is still running when the process exits is stopped.
/// </remarks>
internal sealed partial class PrivateBusDaemon : IDisposable
{
    /// <summary>The <c>fcntl</c> command that sets the descriptor flags.</summary>
    private const int SetDescriptorFlags = 2;

    /// <summary>The descriptor flag that closes a descriptor in a started program.</summary>
    private const int CloseOnExecute = 1;

    /// <summary>The first descriptor after the standard streams.</summary>
    private const int FirstOwnDescriptor = 3;

    /// <summary>Bounds the start and the stop of the daemon.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>The daemons that run, which are stopped when the process exits.</summary>
    private static readonly List<PrivateBusDaemon> Running = [];

    /// <summary>The daemon process.</summary>
    private readonly Process _process;

    /// <summary>The path of the socket.</summary>
    private readonly string _socketPath;

    /// <summary>Initializes static members of the <see cref="PrivateBusDaemon"/> class.</summary>
    static PrivateBusDaemon()
    {
        AppDomain.CurrentDomain.ProcessExit += static (_, _) => StopAll();
        AppDomain.CurrentDomain.UnhandledException += static (_, _) => StopAll();
    }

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
    public void Dispose()
    {
        lock (Running)
        {
            _ = Running.Remove(this);
        }

        Retire(_process, _socketPath);
    }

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
            KeepDescriptorsFromChildren();
            _ = process.Start();
            var address = await process.StandardOutput.ReadLineAsync().WaitAsync(Deadline);
            if (string.IsNullOrWhiteSpace(address))
            {
                throw new InvalidOperationException("The private daemon did not publish an address.");
            }

            var daemon = new PrivateBusDaemon(process, address, socketPath);
            lock (Running)
            {
                Running.Add(daemon);
            }

            return daemon;
        }
        catch
        {
            Retire(process, socketPath);
            throw;
        }
    }

    /// <summary>
    /// Marks every descriptor of the process after the standard streams to be closed in programs that the process starts, so that a started daemon
    /// does not keep a descriptor that the process inherited, such as the descriptor of a lock.
    /// </summary>
    internal static void KeepDescriptorsFromChildren()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        foreach (var entry in Directory.EnumerateFileSystemEntries("/proc/self/fd"))
        {
            if (int.TryParse(Path.GetFileName(entry.AsSpan()), NumberStyles.None, CultureInfo.InvariantCulture, out var descriptor) && descriptor >= FirstOwnDescriptor)
            {
                _ = NativeMethods.SetFlags(descriptor, SetDescriptorFlags, CloseOnExecute);
            }
        }
    }

    /// <summary>Stops the daemons that still run.</summary>
    private static void StopAll()
    {
        PrivateBusDaemon[] running;
        lock (Running)
        {
            running = [.. Running];
            Running.Clear();
        }

        for (var index = 0; index < running.Length; index++)
        {
            Retire(running[index]._process, running[index]._socketPath);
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
        catch (InvalidOperationException)
        {
            // A process that never started has nothing to stop.
        }
        finally
        {
            process.Dispose();
        }
    }

    /// <summary>Declares the C library operation that the daemon start uses.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Sets the flags of a descriptor with <c>fcntl</c>.</summary>
        /// <param name="descriptor">The descriptor.</param>
        /// <param name="command">The command, <see cref="SetDescriptorFlags"/>.</param>
        /// <param name="flags">The flags.</param>
        /// <returns>Zero, or -1 when the descriptor is closed.</returns>
        [LibraryImport("libc", EntryPoint = "fcntl")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int SetFlags(int descriptor, int command, int flags);
    }
}
