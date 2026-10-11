// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Platform.Input;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Verifies the contact size of the touch screen: the decoding of the shape and orientation events and the samples of a frame.</summary>
public sealed class TouchShapeTests
{
    /// <summary>The wl_touch shape event opcode.</summary>
    private const int TouchShape = 5;

    /// <summary>The wl_touch orientation event opcode.</summary>
    private const int TouchOrientation = 6;

    /// <summary>The number of binary fraction bits of a wire fixed point number.</summary>
    private const int FixedShift = 8;

    /// <summary>The identifier of a touch contact.</summary>
    private const int Contact = 4;

    /// <summary>The identifier of a surface.</summary>
    private const uint Surface = 21;

    /// <summary>The major diameter of the contact ellipse.</summary>
    private const double Major = 40;

    /// <summary>The minor diameter of the contact ellipse.</summary>
    private const double Minor = 20;

    /// <summary>The angle of a contact that lies on its side.</summary>
    private const double Sideways = 90;

    /// <summary>The position of the contact.</summary>
    private const double Position = 15;

    /// <summary>The distance a contact moves.</summary>
    private const double Step = 2;

    /// <summary>The number of samples of a press and a move in two frames.</summary>
    private const int ExpectedSamples = 2;

    /// <summary>The tolerance of a size comparison.</summary>
    private const float Tolerance = 0.001F;

    /// <summary>The shape and orientation events reach their handlers with the contact id and the values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShapeAndOrientationAreDecoded()
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified));
        var touch = new WlTouch(connection);
        var log = new List<string>();
        touch.ShapeChanged = (id, major, minor) => log.Add($"shape {id} {major} {minor}");
        touch.OrientationChanged = (id, degrees) => log.Add($"orientation {id} {degrees}");

        Dispatch(touch, TouchShape, unchecked((uint)Contact), Fixed(Major), Fixed(Minor));
        Dispatch(touch, TouchOrientation, unchecked((uint)Contact), Fixed(Sideways));
        touch.Release(1);
        Dispatch(touch, TouchShape, unchecked((uint)Contact), Fixed(Major), Fixed(Minor));

        await Assert.That(string.Join("|", log)).IsEqualTo("shape 4 40 20|orientation 4 90");
    }

    /// <summary>The shape that arrives after a down in the same frame is part of the press sample, and a contact without a shape has no size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TheShapeOfAFrameBelongsToItsSample()
    {
        var samples = new List<WaylandTouchSample>();
        var state = new WaylandTouchState(samples.Add);

        state.Down(Contact, Surface, Position, Position);
        state.Shape(Contact, Major, Minor);
        await Assert.That(samples.Count).IsEqualTo(0);

        state.Frame();
        state.Motion(Contact, Position + 1, Position);
        state.Frame();
        state.Frame();

        await Assert.That(samples.Count).IsEqualTo(ExpectedSamples);
        await Assert.That(samples[0].Kind).IsEqualTo(InputPacket.PointerPressed);
        await Assert.That(samples[0].Width).IsEqualTo((float)Minor).Within(Tolerance);
        await Assert.That(samples[0].Height).IsEqualTo((float)Major).Within(Tolerance);
        await Assert.That(samples[1].Kind).IsEqualTo(InputPacket.PointerMoved);
        await Assert.That(samples[1].Surface).IsEqualTo(Surface);
    }

    /// <summary>A contact that reports no shape has an empty size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AContactWithoutShapeHasNoSize()
    {
        var samples = new List<WaylandTouchSample>();
        var state = new WaylandTouchState(samples.Add);

        state.Down(Contact, Surface, Position, Position);
        state.Frame();

        await Assert.That(samples[0].Width).IsEqualTo(0F);
        await Assert.That(samples[0].Height).IsEqualTo(0F);
    }

    /// <summary>The orientation turns the extent of the ellipse: a contact on its side is wide, and a contact at a right angle to the surface axes swaps width and height.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TheOrientationTurnsTheEllipse()
    {
        var upright = WaylandTouchState.BoundingSize(Major, Minor, 0);
        var sideways = WaylandTouchState.BoundingSize(Major, Minor, Sideways);

        await Assert.That(upright.Width).IsEqualTo((float)Minor).Within(Tolerance);
        await Assert.That(upright.Height).IsEqualTo((float)Major).Within(Tolerance);
        await Assert.That(sideways.Width).IsEqualTo((float)Major).Within(Tolerance);
        await Assert.That(sideways.Height).IsEqualTo((float)Minor).Within(Tolerance);
    }

    /// <summary>A release carries the last position and size after the changes of its frame, and a cancel ends every contact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReleaseAndCancelEndTheContacts()
    {
        var samples = new List<WaylandTouchSample>();
        var state = new WaylandTouchState(samples.Add);

        state.Down(Contact, Surface, Position, Position);
        state.Frame();
        state.Motion(Contact, Position + Step, Position);
        state.Up(Contact);
        state.Down(Contact + 1, Surface, Position, Position);
        state.Frame();
        state.Cancel();

        var kinds = new List<uint>();
        foreach (var sample in samples)
        {
            kinds.Add(sample.Kind);
        }

        await Assert.That(kinds).IsEquivalentTo(
            [InputPacket.PointerPressed, InputPacket.PointerMoved, InputPacket.PointerReleased, InputPacket.PointerPressed, InputPacket.PointerCanceled],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(state.Count).IsEqualTo(0);
    }

    /// <summary>Converts a number to the wire fixed point representation.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The fixed point word.</returns>
    private static uint Fixed(double value) => unchecked((uint)(int)Math.Round(value * (1 << FixedShift)));

    /// <summary>Dispatches an event whose arguments are 32 bit words.</summary>
    /// <param name="target">The object that receives the event.</param>
    /// <param name="opcode">The event opcode.</param>
    /// <param name="words">The words of the arguments.</param>
    private static void Dispatch(WaylandObject target, int opcode, params uint[] words)
    {
        var bytes = new byte[words.Length * sizeof(uint)];
        for (var index = 0; index < words.Length; index++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(index * sizeof(uint)), words[index]);
        }

        var reader = new WireReader(bytes);
        target.Dispatch(opcode, ref reader);
    }
}
