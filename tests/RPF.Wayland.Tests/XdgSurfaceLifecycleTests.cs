// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks configure events already queued when an xdg surface is destroyed.</summary>
public sealed class XdgSurfaceLifecycleTests
{
    /// <summary>The serial queued in the compositor's configure event.</summary>
    private const uint ConfigureSerial = 39;

    /// <summary>The object id and size/opcode words in a request header.</summary>
    private const int HeaderBytes = 8;

    /// <summary>The header plus the configure serial word.</summary>
    private const int AcknowledgeBytes = HeaderBytes + sizeof(uint);

    /// <summary>A live surface still acknowledges its configure serial.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task LiveConfigureAcknowledgesItsSerial()
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
        var surface = new XdgSurface(connection);
        surface.Configured = surface.AckConfigure;
        Configure(surface, ConfigureSerial);
        var request = connection.Writer.Written.ToArray();
        await Assert.That(request.Length).IsEqualTo(AcknowledgeBytes);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request)).IsEqualTo(surface.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes))).IsEqualTo(ConfigureSerial);
    }

    /// <summary>A queued configure must not emit requests after the surface's destructor.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ConfigureQueuedBeforeDestructionCannotAcknowledgeADestroyedSurface()
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
        var surface = new XdgSurface(connection);
        var callbacks = 0;
        surface.Configured = serial =>
        {
            callbacks++;
            surface.AckConfigure(serial);
        };
        surface.Destroy();
        Configure(surface, ConfigureSerial);
        await Assert.That(callbacks).IsEqualTo(0);
        await Assert.That(connection.Writer.Length).IsEqualTo(HeaderBytes);
    }

    /// <summary>Repeated cleanup must send the protocol destructor only once.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DestructionIsIdempotent()
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
        var surface = new XdgSurface(connection);
        surface.Destroy();
        surface.Destroy();
        await Assert.That(connection.Writer.Length).IsEqualTo(HeaderBytes);
    }

    /// <summary>Delivers a configure serial without requiring a platform compositor.</summary>
    /// <param name="surface">The receiving protocol object.</param>
    /// <param name="serial">The compositor's configure serial.</param>
    private static void Configure(XdgSurface surface, uint serial)
    {
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, serial);
        var reader = new WireReader(bytes);
        surface.Dispatch(0, ref reader);
    }
}
