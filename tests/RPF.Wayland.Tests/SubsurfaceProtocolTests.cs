// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Wayland.Protocol;

namespace RPF.Wayland.Tests;

/// <summary>Checks the requests that place a hosted child as a subsurface over a window, and the geometry that feeds them.</summary>
public sealed class SubsurfaceProtocolTests
{
    /// <summary>The byte size of a protocol word.</summary>
    private const int WordBytes = sizeof(uint);

    /// <summary>The byte size of a protocol header.</summary>
    private const int HeaderBytes = 2 * WordBytes;

    /// <summary>The shift of the message size in the header.</summary>
    private const int SizeShift = 16;

    /// <summary>The mask of the opcode in the second header word.</summary>
    private const uint OpcodeMask = 0xFFFF;

    /// <summary>The scale of a wl_fixed value: eight fractional bits.</summary>
    private const int FixedScale = 256;

    /// <summary>The opcode of wl_subcompositor.get_subsurface.</summary>
    private const uint GetSubsurface = 1;

    /// <summary>The opcode of wl_subsurface.set_position.</summary>
    private const uint SetPosition = 1;

    /// <summary>The opcode of wl_subsurface.place_above.</summary>
    private const uint PlaceAbove = 2;

    /// <summary>The opcode of wl_subsurface.set_desync.</summary>
    private const uint SetDesync = 5;

    /// <summary>The opcode of wp_viewport.set_source.</summary>
    private const uint SetSource = 1;

    /// <summary>The opcode of wp_viewport.set_destination.</summary>
    private const uint SetDestination = 2;

    /// <summary>The opcode of wl_surface.set_input_region.</summary>
    private const uint SetInputRegion = 5;

    /// <summary>The opcode of wl_compositor.create_region.</summary>
    private const uint CreateRegion = 1;

    /// <summary>The opcode of wp_viewporter.get_viewport.</summary>
    private const uint GetViewport = 1;

    /// <summary>The opcode of wl_region.add.</summary>
    private const uint RegionAdd = 1;

    /// <summary>The number of requests of the tests that send three.</summary>
    private const int RequestCount = 3;

    /// <summary>The index of the third request or argument.</summary>
    private const int ThirdIndex = 2;

    /// <summary>The index of the fourth request or argument.</summary>
    private const int FourthIndex = 3;

    /// <summary>The horizontal offset of the position test, negative to cover the sign.</summary>
    private const int OffsetX = -3;

    /// <summary>The vertical offset of the position test.</summary>
    private const int OffsetY = 7;

    /// <summary>The left edge of the viewport source of the test.</summary>
    private const double SourceLeft = 1.5;

    /// <summary>The top edge of the viewport source of the test.</summary>
    private const double SourceTop = 2;

    /// <summary>The width of the viewport source of the test, with a fraction.</summary>
    private const double SourceWidth = 30.25;

    /// <summary>The height of the viewport source of the test.</summary>
    private const double SourceHeight = 4;

    /// <summary>The width of the viewport destination of the test.</summary>
    private const int DestinationWidth = 10;

    /// <summary>The height of the viewport destination of the test.</summary>
    private const int DestinationHeight = 20;

    /// <summary>The left edge of the region of the test.</summary>
    private const int RegionLeft = 1;

    /// <summary>The top edge of the region of the test.</summary>
    private const int RegionTop = 2;

    /// <summary>The width of the region of the test.</summary>
    private const int RegionWidth = 3;

    /// <summary>The height of the region of the test.</summary>
    private const int RegionHeight = 4;

    /// <summary>The width of the bounds and the buffer of the identity test.</summary>
    private const int IdentityWidth = 100;

    /// <summary>The height of the bounds and the buffer of the identity test.</summary>
    private const int IdentityHeight = 50;

    /// <summary>The width of the bounds of the clip test.</summary>
    private const int BoundsWidth = 200;

    /// <summary>The height of the bounds of the clip test.</summary>
    private const int BoundsHeight = 100;

    /// <summary>The scale of the surface of the geometry tests.</summary>
    private const int Scale = 2;

    /// <summary>The width of the buffer of the clip test, as large as the bounds times the scale.</summary>
    private const int BufferWidth = BoundsWidth * Scale;

    /// <summary>The height of the buffer of the clip test.</summary>
    private const int BufferHeight = BoundsHeight * Scale;

    /// <summary>The left edge of the clip of the test in device pixels.</summary>
    private const int ClipLeft = 40;

    /// <summary>The top edge of the clip of the test in device pixels.</summary>
    private const int ClipTop = 20;

    /// <summary>The width of the clip of the test in device pixels.</summary>
    private const int ClipWidth = 100;

    /// <summary>The height of the clip of the test in device pixels.</summary>
    private const int ClipHeight = 60;

    /// <summary>A length that rounds up at scale two.</summary>
    private const int OddLength = 3;

    /// <summary>The length in surface units that <see cref="OddLength"/> rounds to.</summary>
    private const int RoundedLength = 2;

    /// <summary>Making a surface a subsurface sends the new id, the surface and the parent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GetSubsurfaceSendsTheNewIdTheSurfaceAndTheParent()
    {
        using var connection = NewConnection();
        var subcompositor = new WlSubcompositor(connection);
        var surface = new WlSurface(connection);
        var parent = new WlSurface(connection);
        var subsurface = subcompositor.GetSubsurface(surface, parent);
        var messages = Parse(connection);

        await Assert.That(messages.Count).IsEqualTo(1);
        await Assert.That(messages[0].Object).IsEqualTo(subcompositor.Id);
        await Assert.That(messages[0].Opcode).IsEqualTo(GetSubsurface);
        await Assert.That(messages[0].Words[0]).IsEqualTo(subsurface.Id);
        await Assert.That(messages[0].Words[1]).IsEqualTo(surface.Id);
        await Assert.That(messages[0].Words[ThirdIndex]).IsEqualTo(parent.Id);
    }

    /// <summary>Position, stacking and desync requests carry their arguments in order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SubsurfaceRequestsCarryTheirArguments()
    {
        using var connection = NewConnection();
        var sibling = new WlSurface(connection);
        var subsurface = new WlSubsurface(connection);
        subsurface.SetDesync();
        subsurface.PlaceAbove(sibling);
        subsurface.SetPosition(OffsetX, OffsetY);
        var messages = Parse(connection);

        await Assert.That(messages.Count).IsEqualTo(RequestCount);
        await Assert.That(messages[0].Opcode).IsEqualTo(SetDesync);
        await Assert.That(messages[0].Words.Length).IsEqualTo(0);
        await Assert.That(messages[1].Opcode).IsEqualTo(PlaceAbove);
        await Assert.That(messages[1].Words[0]).IsEqualTo(sibling.Id);
        await Assert.That(messages[ThirdIndex].Opcode).IsEqualTo(SetPosition);
        await Assert.That((int)messages[ThirdIndex].Words[0]).IsEqualTo(OffsetX);
        await Assert.That((int)messages[ThirdIndex].Words[1]).IsEqualTo(OffsetY);
    }

    /// <summary>The viewport source is sent as wl_fixed and the value minus one unsets it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ViewportSourceIsFixedPointAndMinusOneUnsets()
    {
        using var connection = NewConnection();
        var viewport = new WpViewport(connection);
        viewport.SetSource(SourceLeft, SourceTop, SourceWidth, SourceHeight);
        viewport.SetSource(-1, -1, -1, -1);
        viewport.SetDestination(DestinationWidth, DestinationHeight);
        var messages = Parse(connection);

        await Assert.That(messages.Count).IsEqualTo(RequestCount);
        await Assert.That(messages[0].Opcode).IsEqualTo(SetSource);
        await Assert.That((int)messages[0].Words[0]).IsEqualTo((int)(SourceLeft * FixedScale));
        await Assert.That((int)messages[0].Words[1]).IsEqualTo((int)(SourceTop * FixedScale));
        await Assert.That((int)messages[0].Words[ThirdIndex]).IsEqualTo((int)(SourceWidth * FixedScale));
        await Assert.That((int)messages[1].Words[FourthIndex]).IsEqualTo(-FixedScale);
        await Assert.That(messages[ThirdIndex].Opcode).IsEqualTo(SetDestination);
        await Assert.That((int)messages[ThirdIndex].Words[0]).IsEqualTo(DestinationWidth);
        await Assert.That((int)messages[ThirdIndex].Words[1]).IsEqualTo(DestinationHeight);
    }

    /// <summary>The viewporter creates a viewport for a surface.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GetViewportSendsTheNewIdAndTheSurface()
    {
        using var connection = NewConnection();
        var viewporter = new WpViewporter(connection);
        var surface = new WlSurface(connection);
        var viewport = viewporter.GetViewport(surface);
        var messages = Parse(connection);

        await Assert.That(messages[0].Object).IsEqualTo(viewporter.Id);
        await Assert.That(messages[0].Opcode).IsEqualTo(GetViewport);
        await Assert.That(messages[0].Words[0]).IsEqualTo(viewport.Id);
        await Assert.That(messages[0].Words[1]).IsEqualTo(surface.Id);
    }

    /// <summary>An empty input region is a created region that is set on the surface and never filled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AnEmptyInputRegionIsCreatedAndSetOnTheSurface()
    {
        using var connection = NewConnection();
        var compositor = new WlCompositor(connection);
        var surface = new WlSurface(connection);
        var region = compositor.CreateRegion();
        surface.SetInputRegion(region);
        surface.SetInputRegion(null);
        region.Add(RegionLeft, RegionTop, RegionWidth, RegionHeight);
        var messages = Parse(connection);

        await Assert.That(messages[0].Opcode).IsEqualTo(CreateRegion);
        await Assert.That(messages[0].Words[0]).IsEqualTo(region.Id);
        await Assert.That(messages[1].Object).IsEqualTo(surface.Id);
        await Assert.That(messages[1].Opcode).IsEqualTo(SetInputRegion);
        await Assert.That(messages[1].Words[0]).IsEqualTo(region.Id);
        await Assert.That(messages[ThirdIndex].Words[0]).IsEqualTo(0U);
        await Assert.That(messages[FourthIndex].Opcode).IsEqualTo(RegionAdd);
    }

    /// <summary>Without a clip and with a buffer of the size of the bounds the plan needs no viewport.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WithoutAClipTheBufferAtItsOwnSizeIsTheIdentity()
    {
        var plan = WaylandSubsurfaceGeometry.Plan(IdentityWidth, IdentityHeight, IdentityWidth, IdentityHeight, 1, null);

        await Assert.That(plan.IsIdentity).IsTrue();
        await Assert.That(plan.DestinationWidth).IsEqualTo(IdentityWidth);
        await Assert.That(plan.DestinationHeight).IsEqualTo(IdentityHeight);
    }

    /// <summary>A clip crops the buffer in proportion and moves the subsurface to the visible part.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AClipCropsTheBufferAndMovesTheSubsurface()
    {
        var plan = WaylandSubsurfaceGeometry.Plan(BoundsWidth, BoundsHeight, BufferWidth, BufferHeight, Scale, (ClipLeft, ClipTop, ClipWidth, ClipHeight));

        await Assert.That(plan.IsIdentity).IsFalse();
        await Assert.That(plan.SourceX).IsEqualTo((double)ClipLeft);
        await Assert.That(plan.SourceY).IsEqualTo((double)ClipTop);
        await Assert.That(plan.SourceWidth).IsEqualTo((double)ClipWidth);
        await Assert.That(plan.SourceHeight).IsEqualTo((double)ClipHeight);
        await Assert.That(plan.DestinationWidth).IsEqualTo(ClipWidth / Scale);
        await Assert.That(plan.DestinationHeight).IsEqualTo(ClipHeight / Scale);
        await Assert.That(plan.OffsetX).IsEqualTo(ClipLeft / Scale);
        await Assert.That(plan.OffsetY).IsEqualTo(ClipTop / Scale);
    }

    /// <summary>Lengths convert to surface units rounding half away from zero, and a scale below one counts as one.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LengthsRoundToSurfaceUnits()
    {
        await Assert.That(WaylandSubsurfaceGeometry.ToSurface(OddLength, Scale)).IsEqualTo(RoundedLength);
        await Assert.That(WaylandSubsurfaceGeometry.ToSurface(-OddLength, Scale)).IsEqualTo(-RoundedLength);
        await Assert.That(WaylandSubsurfaceGeometry.ToSurface(OddLength, 0)).IsEqualTo(OddLength);
    }

    /// <summary>Creates a connection without requiring a compositor.</summary>
    /// <returns>The unconnected test connection.</returns>
    private static WaylandConnection NewConnection() => new(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));

    /// <summary>Splits the bytes written to a connection into messages.</summary>
    /// <param name="connection">The connection.</param>
    /// <returns>The messages in order.</returns>
    private static List<Message> Parse(WaylandConnection connection)
    {
        var bytes = connection.Writer.Written.ToArray();
        var messages = new List<Message>();
        for (int offset = 0, size = 0; offset < bytes.Length; offset += size)
        {
            var id = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset));
            var header = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset + WordBytes));
            size = (int)(header >> SizeShift);
            var words = new uint[(size - HeaderBytes) / WordBytes];
            for (var i = 0; i < words.Length; i++)
            {
                words[i] = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset + HeaderBytes + (i * WordBytes)));
            }

            messages.Add(new(id, header & OpcodeMask, words));
        }

        return messages;
    }

    /// <summary>One request read back from the wire.</summary>
    /// <param name="Object">The object the request is for.</param>
    /// <param name="Opcode">The opcode.</param>
    /// <param name="Words">The arguments as words.</param>
    private readonly record struct Message(uint Object, uint Opcode, uint[] Words);
}
