// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks forwarding of the optional dialog-owner focus signal.</summary>
public sealed class DialogOwnerFocusHostTests
{
    /// <summary>The number of focus queries made while the host is shown.</summary>
    private const int ShownQueries = 2;

    /// <summary>Only a shown host forwards focus queries, without pumping its backend.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FocusQueryTracksHostLifecycle()
    {
        var backend = new FocusBackend();
        var host = new PlatformWpfWindow(new Window(), backend);
        var focus = (IDialogOwnerFocusHost)host;
        var beforeShow = focus.HasDialogOwnerFocus;
        host.Show();
        var polls = backend.Polls;
        var focused = focus.HasDialogOwnerFocus;
        var identity = backend.LastIdentity;
        var queries = backend.Queries;
        var pollsAfterQuery = backend.Polls;
        backend.Result = null;
        var unknown = focus.HasDialogOwnerFocus;
        host.Dispose();
        var afterClose = focus.HasDialogOwnerFocus;

        await Assert.That(beforeShow).IsNull();
        await Assert.That(focused).IsTrue();
        await Assert.That(identity).IsEqualTo(FocusBackend.Identity);
        await Assert.That(queries).IsEqualTo(1);
        await Assert.That(pollsAfterQuery).IsEqualTo(polls);
        await Assert.That(unknown).IsNull();
        await Assert.That(afterClose).IsNull();
        await Assert.That(backend.Queries).IsEqualTo(ShownQueries);
    }

    /// <summary>Backends without the optional signal report unknown.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsupportedBackendReportsUnknown()
    {
        var host = new PlatformWpfWindow(new Window(), new ShownBackend());
        host.Show();
        var result = ((IDialogOwnerFocusHost)host).HasDialogOwnerFocus;
        host.Dispose();
        await Assert.That(result).IsNull();
    }

    /// <summary>Focus queries are confined to the host thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FocusQueryRequiresOwnerThread()
    {
        var host = new PlatformWpfWindow(new Window(), new FocusBackend());
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = ((IDialogOwnerFocusHost)host).HasDialogOwnerFocus;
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

    /// <summary>A shown backend without a focus capability.</summary>
    private sealed class ShownBackend : InertWindowBackend, INativeWindowBackend
    {
        /// <inheritdoc />
        public new ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => FocusBackend.Identity;

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

        /// <inheritdoc />
        public new int Poll(ulong handle, out NativeWindowState state)
        {
            state = new() { Open = 1 };
            return 0;
        }
    }

    /// <summary>Records focus queries made by a host.</summary>
    private sealed class FocusBackend : InertWindowBackend, INativeWindowBackend, IDialogOwnerFocusBackend
    {
        /// <summary>The window identity supplied to the host.</summary>
        internal const ulong Identity = 42;

        /// <summary>Gets or sets the focus result.</summary>
        internal bool? Result { get; set; } = true;

        /// <summary>Gets the number of focus queries.</summary>
        internal int Queries { get; private set; }

        /// <summary>Gets the number of window polls.</summary>
        internal int Polls { get; private set; }

        /// <summary>Gets the last queried identity.</summary>
        internal ulong LastIdentity { get; private set; }

        /// <inheritdoc />
        public new ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => Identity;

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

        /// <inheritdoc />
        public new int Poll(ulong handle, out NativeWindowState state)
        {
            Polls++;
            state = new() { Open = 1 };
            return 0;
        }

        /// <inheritdoc />
        public bool? HasDialogOwnerFocus(ulong identity)
        {
            Queries++;
            LastIdentity = identity;
            return Result;
        }
    }
}
