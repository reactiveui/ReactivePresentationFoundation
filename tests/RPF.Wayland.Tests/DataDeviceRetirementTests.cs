// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Net.Sockets;
using System.Reflection;
using RPF.Wayland.Interop;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks retirement of clipboard devices, offers and sources.</summary>
public sealed class DataDeviceRetirementTests
{
    /// <summary>The size of a request header.</summary>
    private const int HeaderBytes = 8;

    /// <summary>The shift of the size within a header.</summary>
    private const int SizeShift = 16;

    /// <summary>The selected server offer id.</summary>
    private const uint SelectedOfferId = 0xFF000001;

    /// <summary>The pending server offer id.</summary>
    private const uint PendingOfferId = 0xFF000002;

    /// <summary>The server offer id delivered after release.</summary>
    private const uint StaleOfferId = 0xFF000003;

    /// <summary>The first version supporting release.</summary>
    private const uint ReleaseVersion = 2;

    /// <summary>A later manager version.</summary>
    private const uint LaterVersion = 3;

    /// <summary>The selection event opcode.</summary>
    private const int SelectionEvent = 5;

    /// <summary>The offer destruction and device release opcodes.</summary>
    private const uint ReleaseOpcode = 2;

    /// <summary>The number of emitted requests for the offer cleanup scenario.</summary>
    private const int CleanupRequests = 4;

    /// <summary>The device release request depends on the bound version and is sent at most once.</summary>
    /// <param name="version">The data-device manager version.</param>
    /// <param name="expectedLength">The expected request length.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(1U, 0)]
    [Arguments(2U, 8)]
    [Arguments(3U, 8)]
    public async Task ReleaseIsVersionedAndIdempotent(uint version, int expectedLength)
    {
        using var connection = NewConnection();
        var device = connection.Add(new WlDataDevice(connection));
        device.Release(version);
        device.Release(LaterVersion);
        var requests = connection.Writer.Written.ToArray();
        await Assert.That(requests.Length).IsEqualTo(expectedLength);
        if (expectedLength == 0)
        {
            return;
        }

        await AssertRequest(requests, 0, device.Id, ReleaseOpcode);
    }

    /// <summary>Retirement destroys current and pending offers and rejects queued selection events.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ReleaseCleansOffersAndIgnoresStaleSelection()
    {
        using var connection = NewConnection();
        var device = connection.Add(new WlDataDevice(connection));
        DispatchId(device, 0, SelectedOfferId);
        DispatchId(device, SelectionEvent, SelectedOfferId);
        await Assert.That(device.Selection?.Id).IsEqualTo(SelectedOfferId);
        DispatchId(device, 0, PendingOfferId);
        device.Release(ReleaseVersion);
        await Assert.That(device.Selection).IsNull();
        DispatchId(device, SelectionEvent, SelectedOfferId);
        DispatchId(device, 0, StaleOfferId);
        DispatchId(device, SelectionEvent, StaleOfferId);
        device.Release(ReleaseVersion);
        await Assert.That(device.Selection).IsNull();

        var requests = connection.Writer.Written.ToArray();
        await Assert.That(requests.Length).IsEqualTo(CleanupRequests * HeaderBytes);
        await AssertRequest(requests, 0, SelectedOfferId, ReleaseOpcode);
        await AssertRequest(requests, HeaderBytes, PendingOfferId, ReleaseOpcode);
        await AssertRequest(requests, HeaderBytes + HeaderBytes, device.Id, ReleaseOpcode);
        await AssertRequest(requests, HeaderBytes + HeaderBytes + HeaderBytes, StaleOfferId, ReleaseOpcode);
    }

    /// <summary>A retired source consumes and closes a queued send descriptor without invoking its handler.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task RetiredSourceClosesQueuedSendDescriptor()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var connection = NewConnection();
        var source = new WlDataSource(connection);
        var calls = 0;
        source.SendRequested = (mimeType, descriptor) =>
        {
            calls++;
            _ = LibC.Close(descriptor);
        };
        source.Destroy();
        source.Destroy();
        var result = DispatchSendWithPipe(connection, source);
        await Assert.That(result.QueueCount).IsEqualTo(0);
        await Assert.That(result.Hangup).IsTrue();
        await Assert.That(calls).IsEqualTo(0);
        var requests = connection.Writer.Written.ToArray();
        await Assert.That(requests.Length).IsEqualTo(HeaderBytes);
        await AssertRequest(requests, 0, source.Id, 1);
    }

    /// <summary>Creates a connection without a compositor.</summary>
    /// <returns>The connection.</returns>
    private static WaylandConnection NewConnection() => new(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));

    /// <summary>Delivers an event containing an object id.</summary>
    /// <param name="device">The receiving device.</param>
    /// <param name="opcode">The event opcode.</param>
    /// <param name="id">The event object id.</param>
    private static void DispatchId(WlDataDevice device, int opcode, uint id)
    {
        Span<byte> body = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(body, id);
        var reader = new WireReader(body);
        device.Dispatch(opcode, ref reader);
    }

    /// <summary>Checks the id and opcode of a header-only request.</summary>
    /// <param name="requests">The request bytes.</param>
    /// <param name="offset">The request offset.</param>
    /// <param name="id">The expected object id.</param>
    /// <param name="opcode">The expected opcode.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task AssertRequest(byte[] requests, int offset, uint id, uint opcode)
    {
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(requests.AsSpan(offset))).IsEqualTo(id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(requests.AsSpan(offset + sizeof(uint)))).IsEqualTo(((uint)HeaderBytes << SizeShift) | opcode);
    }

    /// <summary>Queues a descriptor, dispatches send and observes the pipe peer.</summary>
    /// <param name="connection">The owning connection.</param>
    /// <param name="source">The receiving source.</param>
    /// <returns>The remaining descriptor count and peer hangup status.</returns>
    private static unsafe (int QueueCount, bool Hangup) DispatchSendWithPipe(WaylandConnection connection, WlDataSource source)
    {
        var ends = stackalloc int[2];
        if (LibC.CreatePipe(ends, LibC.CloseOnExec) != 0)
        {
            throw new InvalidOperationException("Could not create a pipe for the queued send.");
        }

        var descriptors = (Queue<int>)typeof(WaylandConnection)
            .GetField("_descriptors", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(connection)!;
        descriptors.Enqueue(ends[1]);
        try
        {
            // A one-byte, NUL-terminated MIME string followed by padding.
            var reader = new WireReader([1, 0, 0, 0, 0, 0, 0, 0]);
            source.Dispatch(1, ref reader);
            var poll = new PollDescriptor { Descriptor = ends[0], Events = LibC.PollIn };
            _ = LibC.Poll(&poll, 1, 0);
            return (descriptors.Count, (poll.ReturnedEvents & 0x10) != 0);
        }
        finally
        {
            _ = LibC.Close(ends[0]);
        }
    }
}
