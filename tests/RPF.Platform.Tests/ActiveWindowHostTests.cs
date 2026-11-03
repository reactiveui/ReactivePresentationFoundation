// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Verifies activation queries against the native host lifecycle.</summary>
public sealed class ActiveWindowHostTests
{
    /// <summary>Only a shown, live window can report active, without creating or pumping a window during a query.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActivationTracksPreparedShownAndClosedLifecycle()
    {
        var backend = new ActiveBackend { ActiveResult = 1 };
        var host = new PlatformWpfWindow(new Window(), backend);
        var capability = (IActiveWindowHost)host;
        var beforePreparation = capability.IsActive;
        var createsBeforePreparation = backend.Creates;
        host.PrepareHidden();
        var prepared = capability.IsActive;
        var queriesWhilePrepared = backend.ActivationQueries;
        host.Show();
        var pollsAfterShow = backend.Polls;
        var active = capability.IsActive;
        var queriedHandle = backend.LastActivationHandle;
        var pollsAfterQuery = backend.Polls;
        backend.Open = false;
        host.Pump();
        var queriesBeforeClosedRead = backend.ActivationQueries;
        var closed = capability.IsActive;
        var queriesAfterClosedRead = backend.ActivationQueries;
        host.Dispose();

        await Assert.That(beforePreparation).IsFalse();
        await Assert.That(createsBeforePreparation).IsEqualTo(0);
        await Assert.That(prepared).IsFalse();
        await Assert.That(queriesWhilePrepared).IsEqualTo(0);
        await Assert.That(active).IsTrue();
        await Assert.That(queriedHandle).IsEqualTo(ActiveBackend.Identity);
        await Assert.That(pollsAfterQuery).IsEqualTo(pollsAfterShow);
        await Assert.That(closed).IsFalse();
        await Assert.That(queriesAfterClosedRead).IsEqualTo(queriesBeforeClosedRead);
    }

    /// <summary>Inactive and native error statuses do not report activation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InactiveAndErrorResultsAreFalse()
    {
        const int unexpectedStatus = 2;
        var backend = new ActiveBackend();
        var host = new PlatformWpfWindow(new Window(), backend);
        host.PrepareHidden();
        host.Show();
        var capability = (IActiveWindowHost)host;
        backend.ActiveResult = 0;
        var inactive = capability.IsActive;
        backend.ActiveResult = -1;
        var error = capability.IsActive;
        backend.ActiveResult = unexpectedStatus;
        var unexpected = capability.IsActive;
        host.Dispose();
        var queriesBeforeDisposedRead = backend.ActivationQueries;
        var disposed = capability.IsActive;
        var queriesAfterDisposedRead = backend.ActivationQueries;

        await Assert.That(inactive).IsFalse();
        await Assert.That(error).IsFalse();
        await Assert.That(unexpected).IsFalse();
        await Assert.That(disposed).IsFalse();
        await Assert.That(queriesAfterDisposedRead).IsEqualTo(queriesBeforeDisposedRead);
    }

    /// <summary>Even a closed host rejects activation queries from another thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActivationQueryRequiresOwnerThread()
    {
        var host = new PlatformWpfWindow(new Window(), new ActiveBackend());
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = ((IActiveWindowHost)host).IsActive;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        host.Dispose();

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Records lifecycle and activation operations without a desktop.</summary>
    private sealed class ActiveBackend : InertWindowBackend, INativeWindowBackend, IHiddenNativeWindowBackend
    {
        /// <summary>The backend-local identity.</summary>
        internal const ulong Identity = 42;

        /// <summary>Gets or sets the activation result.</summary>
        internal int ActiveResult { get; set; }

        /// <summary>Gets or sets whether polling reports an open window.</summary>
        internal bool Open { get; set; } = true;

        /// <summary>Gets the number of creations.</summary>
        internal int Creates { get; private set; }

        /// <summary>Gets the number of polls.</summary>
        internal int Polls { get; private set; }

        /// <summary>Gets the number of activation queries.</summary>
        internal int ActivationQueries { get; private set; }

        /// <summary>Gets the last identity passed to activation.</summary>
        internal ulong LastActivationHandle { get; private set; }

        /// <inheritdoc />
        public ulong CreateHidden(ReadOnlySpan<byte> title, uint width, uint height)
        {
            Creates++;
            return Identity;
        }

        /// <inheritdoc />
        public int ShowPrepared(ulong handle) => 0;

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public new int SetIconPath(ulong handle, ReadOnlySpan<byte> path) => 0;

        /// <inheritdoc />
        public new int Close(ulong handle) => 0;

        /// <inheritdoc />
        public new int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

        /// <inheritdoc />
        public new int Poll(ulong handle, out NativeWindowState state)
        {
            Polls++;
            state = new() { Open = Open ? 1U : 0U };
            return 0;
        }

        /// <inheritdoc />
        public new int IsActive(ulong handle)
        {
            ActivationQueries++;
            LastActivationHandle = handle;
            return ActiveResult;
        }
    }
}
