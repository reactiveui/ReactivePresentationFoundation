// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Tests;

/// <summary>Verifies the pixels and the shape of custom cursors on Wayland.</summary>
public sealed class WaylandCustomCursorTests
{
    /// <summary>The buffer scale of the output in the tests.</summary>
    private const int Scale = 2;

    /// <summary>The bytes in one pixel.</summary>
    private const int BytesPerPixel = WaylandCustomCursor.BytesPerPixel;

    /// <summary>Pixels are premultiplied and enlarged by the buffer scale.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RenderPremultipliesAndEnlarges()
    {
        // The first pixel is half transparent, the second is clear.
        byte[] pixels = [200, 100, 50, 128, 10, 20, 30, 0];
        byte[] left = [100, 50, 25, 128];
        byte[] clear = [0, 0, 0, 0];
        var frame = new WaylandCursorFrame(Scale, 1, 0, 0, pixels);
        const int rowBytes = Scale * Scale * BytesPerPixel;
        var buffer = new byte[rowBytes * Scale];

        WaylandCustomCursor.Render(frame, Scale, buffer);

        const int secondPixel = BytesPerPixel;
        const int thirdPixel = Scale * BytesPerPixel;
        const int fourthPixel = rowBytes - BytesPerPixel;
        await Assert.That(buffer.AsSpan(0, BytesPerPixel).SequenceEqual(left)).IsTrue();
        await Assert.That(buffer.AsSpan(secondPixel, BytesPerPixel).SequenceEqual(left)).IsTrue();
        await Assert.That(buffer.AsSpan(thirdPixel, BytesPerPixel).SequenceEqual(clear)).IsTrue();
        await Assert.That(buffer.AsSpan(rowBytes, BytesPerPixel).SequenceEqual(left)).IsTrue();
        await Assert.That(buffer.AsSpan(rowBytes + fourthPixel, BytesPerPixel).SequenceEqual(clear)).IsTrue();
    }

    /// <summary>A destination that is too small and a scale below one are rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RenderRejectsBadArguments()
    {
        byte[] pixels = [1, 2, 3, 255];
        var frame = new WaylandCursorFrame(1, 1, 0, 0, pixels);
        var small = new byte[BytesPerPixel];

        await Assert.That(() => WaylandCustomCursor.Render(frame, 0, small)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => WaylandCustomCursor.Render(frame, Scale, small)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>A cursor needs frames and one delay for each step.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorValidatesTheSequence()
    {
        byte[] pixels = [1, 2, 3, 255];
        var frame = new WaylandCursorFrame(1, 1, 0, 0, pixels);

        await Assert.That(static () => new WaylandCustomCursor([], [0], [0])).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new WaylandCustomCursor([frame], [0, 0], [0])).Throws<ArgumentOutOfRangeException>();
        await Assert.That(new WaylandCustomCursor([frame], [0], [0]).IsAnimated).IsFalse();
    }
}
