// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net.Sockets;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks retirement when selection replacement races with a queued cancellation.</summary>
public sealed class DataSourceLifecycleTests
{
    /// <summary>The object id and size/opcode words of the destructor request.</summary>
    private const int DestructorBytes = 8;

    /// <summary>The core wl_data_source cancelled event opcode.</summary>
    private const int CancelledEvent = 2;

    /// <summary>A live source can still retire when the compositor cancels its selection.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task CancellationRetiresALiveSource()
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
        var source = new WlDataSource(connection);
        source.Cancelled = source.Destroy;
        Cancel(source);
        await Assert.That(connection.Writer.Length).IsEqualTo(DestructorBytes);
    }

    /// <summary>A queued cancellation cannot destroy a source already retired during replacement.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task CancellationAfterReplacementDoesNotDestroyTheSourceTwice()
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
        var source = new WlDataSource(connection);
        source.Cancelled = source.Destroy;
        source.Destroy();
        Cancel(source);
        await Assert.That(connection.Writer.Length).IsEqualTo(DestructorBytes);
    }

    /// <summary>Repeated cleanup emits only one protocol destructor.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DestructionIsIdempotent()
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
        var source = new WlDataSource(connection);
        source.Destroy();
        source.Destroy();
        await Assert.That(connection.Writer.Length).IsEqualTo(DestructorBytes);
    }

    /// <summary>Delivers the compositor's cancellation without requiring a native display.</summary>
    /// <param name="source">The retiring data source.</param>
    private static void Cancel(WlDataSource source)
    {
        var reader = new WireReader([]);
        source.Dispatch(CancelledEvent, ref reader);
    }
}
