// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using TUnit.Core.Enums;

namespace RPF.Linux.DBus.Tests;

/// <summary>Exercises owned transports against isolated daemons without opening a desktop bus.</summary>
public class ConnectionTests
{
    /// <summary>Checks typed daemon replies and borrowed protocol ownership.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task PrivateDaemonSupportsTypedCalls()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        using var bus = await DBusConnection.ConnectAsync(daemon.Address);
        var identifier = await bus.GetIdAsync();
        await Assert.That(identifier.Length).IsGreaterThan(0);
        await Assert.That(await bus.NameHasOwnerAsync("org.freedesktop.DBus")).IsTrue();
        await Assert.That(await bus.NameHasOwnerAsync("org.rpf.tests.Unowned")).IsFalse();
        await Assert.That(await bus.ListNamesAsync()).Contains("org.freedesktop.DBus");
        await Assert.That(bus.ProtocolConnection.UniqueName).IsEqualTo(bus.UniqueName);
    }

    /// <summary>Checks cancellation does not close an already owned connection.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task CanceledWaitLeavesConnectionUsable()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        using var bus = await DBusConnection.ConnectAsync(daemon.Address);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        await Assert.That(async () => await bus.GetIdAsync(cancellation.Token)).Throws<OperationCanceledException>();
        await Assert.That((await bus.GetIdAsync()).Length).IsGreaterThan(0);
    }

    /// <summary>Checks ownership is retired once and further typed/raw calls are rejected.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task DisposeRetiresTypedAndRawAccess()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        using var bus = await DBusConnection.ConnectAsync(daemon.Address);
        bus.Dispose();
        bus.Dispose();
        await Assert.That(async () => await bus.GetIdAsync()).Throws<ObjectDisposedException>();
        await Assert.That(() => bus.ProtocolConnection).Throws<ObjectDisposedException>();
    }

    /// <summary>Checks cancellation before establishment never hands off an owner.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task CanceledEstablishmentDoesNotReturnOwner()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        await Assert.That(async () => await DBusConnection.ConnectAsync("unix:path=/rpf-not-opened", cancellation.Token)).Throws<OperationCanceledException>();
    }

    /// <summary>Owns only a subprocess started for this test and never mutates a user bus.</summary>
    private sealed class PrivateDaemon : IDisposable
    {
        /// <summary>Bounds process startup and retirement.</summary>
        private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

        /// <summary>The exclusively owned daemon subprocess.</summary>
        private readonly Process _process;

        /// <summary>The exclusively owned socket pathname.</summary>
        private readonly string _socketPath;

        /// <summary>Initializes a new instance of the <see cref="PrivateDaemon"/> class.</summary>
        /// <param name="process">The owned subprocess.</param>
        /// <param name="address">Its fresh private address.</param>
        /// <param name="socketPath">The exclusively owned socket pathname.</param>
        private PrivateDaemon(Process process, string address, string socketPath)
        {
            _process = process;
            _socketPath = socketPath;
            Address = address;
        }

        /// <summary>Gets the isolated daemon address.</summary>
        public string Address { get; }

        /// <summary>Stops only this test's daemon and releases its process handle.</summary>
        public void Dispose() => Retire(_process, _socketPath, true);

        /// <summary>Starts a finite, explicitly owned private daemon.</summary>
        /// <returns>The subprocess owner.</returns>
        internal static async Task<PrivateDaemon> StartAsync()
        {
            var socketPath = Path.Join(Path.GetTempPath(), $"rpf-dbus-{Guid.NewGuid():N}.sock");
            var started = false;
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
                started = process.Start();
                var address = await process.StandardOutput.ReadLineAsync().WaitAsync(Deadline);
                if (string.IsNullOrWhiteSpace(address))
                {
                    throw new InvalidOperationException("The private daemon did not publish an address.");
                }

                return new(process, address, socketPath);
            }
            catch
            {
                Retire(process, socketPath, started);
                throw;
            }
        }

        /// <summary>Bounds subprocess cleanup after either startup or test completion.</summary>
        /// <param name="process">The owned daemon.</param>
        /// <param name="socketPath">The exclusively owned socket pathname.</param>
        /// <param name="started">Whether the process was started successfully.</param>
        private static void Retire(Process process, string socketPath, bool started)
        {
            try
            {
                if (started && !process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    if (!process.WaitForExit((int)Deadline.TotalMilliseconds))
                    {
                        throw new TimeoutException("The owned private daemon did not retire before its deadline.");
                    }
                }

                File.Delete(socketPath);
            }
            finally
            {
                process.Dispose();
            }
        }
    }
}
