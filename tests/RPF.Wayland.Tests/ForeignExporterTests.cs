// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks xdg-foreign v2 exporter requests and exported-reference lifetime.</summary>
public sealed class ForeignExporterTests
{
    /// <summary>The byte size of a protocol word.</summary>
    private const int WordBytes = sizeof(uint);

    /// <summary>The byte size of a protocol header.</summary>
    private const int HeaderBytes = 2 * WordBytes;

    /// <summary>The byte size of an export request.</summary>
    private const int ExportBytes = HeaderBytes + (2 * WordBytes);

    /// <summary>The shift of the message size in the header.</summary>
    private const int SizeShift = 16;

    /// <summary>The exporter sends the new reference ID before the surface ID.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExportRequestContainsNewIdAndSurfaceId()
    {
        using var connection = NewConnection();
        var exporter = new XdgExporter(connection);
        var surface = new WlSurface(connection);
        var exported = exporter.ExportToplevel(surface);
        var request = connection.Writer.Written.ToArray();
        await Assert.That(request.Length).IsEqualTo(ExportBytes);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request)).IsEqualTo(exporter.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(WordBytes))).IsEqualTo(((uint)ExportBytes << SizeShift) | 1U);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes))).IsEqualTo(exported.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes + WordBytes))).IsEqualTo(surface.Id);
    }

    /// <summary>The compositor's UTF-8 handle reaches the caller without synchronously waiting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HandleEventDeliversToken()
    {
        using var connection = NewConnection();
        var exported = new XdgExported(connection);
        string? result = null;
        exported.HandleReceived = value => result = value;
        Handle(exported, "foreign-\u03bb");
        await Assert.That(result).IsEqualTo("foreign-\u03bb");
        await Assert.That(connection.Writer.Length).IsEqualTo(0);
    }

    /// <summary>A queued event after disposal must not deliver a revoked handle or duplicate the destructor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposeRevokesOnceAndIgnoresQueuedHandle()
    {
        using var connection = NewConnection();
        var exported = new XdgExported(connection);
        var callbacks = 0;
        var retirements = 0;
        exported.HandleReceived = _ => callbacks++;
        exported.Retired = _ => retirements++;
        exported.Dispose();
        exported.Dispose();
        Handle(exported, "revoked");
        var request = connection.Writer.Written.ToArray();
        await Assert.That(callbacks).IsEqualTo(0);
        await Assert.That(retirements).IsEqualTo(1);
        await Assert.That(request.Length).IsEqualTo(HeaderBytes);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request)).IsEqualTo(exported.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(WordBytes))).IsEqualTo((uint)HeaderBytes << SizeShift);
    }

    /// <summary>Creates a connection without requiring a compositor.</summary>
    /// <returns>The unconnected test connection.</returns>
    private static WaylandConnection NewConnection() => new(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));

    /// <summary>Delivers an encoded handle event.</summary>
    /// <param name="exported">The exported reference.</param>
    /// <param name="handle">The handle.</param>
    private static void Handle(XdgExported exported, string handle)
    {
        var writer = new WireWriter();
        writer.Begin(exported.Id, 0);
        writer.WriteString(handle);
        writer.End();
        var reader = new WireReader(writer.Written[HeaderBytes..]);
        exported.Dispatch(0, ref reader);
    }
}
