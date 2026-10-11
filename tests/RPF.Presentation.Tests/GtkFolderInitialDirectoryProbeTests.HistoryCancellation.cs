// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <content>Checks cancellation of persistent GTK startup history reads.</content>
public sealed partial class GtkFolderInitialDirectoryProbeTests
{
    /// <summary>Abandoned GTK history reads cannot change failed-write recovery state.</summary>
    /// <param name="establishBaseline">Whether a baseline existed before the blocked read.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CancelledRememberedReadDoesNotReconcileHistory(bool establishBaseline)
    {
        using var history = new CancellableHistory();
        var client = Guid.NewGuid();
        history.Store.Write(client, history.Fallback);
        if (establishBaseline)
        {
            await Assert.That(history.Store.Read(client)).IsEqualTo(history.Fallback);
            history.Disk = history.Second;
        }

        history.Block = true;
        using var probe = GtkFolderInitialDirectoryProbe.CreateWithCancellation(
            string.Empty,
            string.Empty,
            client,
            Path.GetTempPath(),
            null,
            history.ReadRemembered,
            null);
        try
        {
            await Assert.That(history.Entered.Wait(Timeout)).IsTrue();
            probe.Dispose();
            history.Release();
            await Assert.That(history.Completed.Wait(Timeout)).IsTrue();
            await Assert.That(probe.TryTake(out _)).IsFalse();
            history.Block = false;
            history.Disk = establishBaseline ? history.First : history.Second;
            await Assert.That(history.Store.Read(client)).IsEqualTo(history.Fallback);
            history.Disk = history.Latest;
            await Assert.That(history.Store.Read(client)).IsEqualTo(history.Latest);
        }
        finally
        {
            probe.Dispose();
            history.Release();
            _ = history.Completed.Wait(Timeout);
        }
    }

    /// <summary>Gates a detached history sample and exposes its completed store operation.</summary>
    private sealed class CancellableHistory : IDisposable
    {
        /// <summary>Releases the blocked storage read.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>Initializes a new instance of the <see cref="CancellableHistory"/> class.</summary>
        internal CancellableHistory() => Store = new(null, null, Read, static (_, _) => false);

        /// <summary>Gets the in-memory recovery store.</summary>
        internal DialogClientStateStore Store { get; }

        /// <summary>Gets the failed-write fallback.</summary>
        internal string Fallback { get; } = Path.GetFullPath("gtk-fallback");

        /// <summary>Gets the first disk value.</summary>
        internal string First { get; } = Path.GetFullPath("gtk-first");

        /// <summary>Gets the second disk value.</summary>
        internal string Second { get; } = Path.GetFullPath("gtk-second");

        /// <summary>Gets a later external disk value.</summary>
        internal string Latest { get; } = Path.GetFullPath("gtk-latest");

        /// <summary>Gets or sets the simulated disk value.</summary>
        internal string Disk { get; set; } = Path.GetFullPath("gtk-first");

        /// <summary>Gets or sets whether the disk read is blocked.</summary>
        internal bool Block { get; set; }

        /// <summary>Gets the disk-read entry signal.</summary>
        internal ManualResetEventSlim Entered { get; } = new();

        /// <summary>Gets the completed store-read signal.</summary>
        internal ManualResetEventSlim Completed { get; } = new();

        /// <inheritdoc/>
        public void Dispose()
        {
            _release.Dispose();
            Entered.Dispose();
            Completed.Dispose();
        }

        /// <summary>Releases a blocked storage operation.</summary>
        internal void Release() => _release.Set();

        /// <summary>Reads using the probe's cancellation signal.</summary>
        /// <param name="client">The client identity.</param>
        /// <param name="isCancelled">The lock-free cancellation check.</param>
        /// <returns>The remembered directory, if any.</returns>
        internal string? ReadRemembered(Guid client, Func<bool> isCancelled)
        {
            try
            {
                return Store.Read(client, isCancelled);
            }
            finally
            {
                Completed.Set();
            }
        }

        /// <summary>Captures a disk sample and optionally holds its delivery.</summary>
        /// <param name="client">The client identity.</param>
        /// <returns>The captured sample.</returns>
        private string Read(Guid client)
        {
            _ = client;
            var captured = Disk;
            if (Block)
            {
                Entered.Set();
                _ = _release.Wait(Timeout);
            }

            return captured;
        }
    }
}
