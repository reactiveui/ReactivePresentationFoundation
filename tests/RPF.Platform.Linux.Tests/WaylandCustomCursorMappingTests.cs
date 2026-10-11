// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Linux.Tests;

/// <summary>Verifies how decoded cursor files become the cursors of the Wayland client.</summary>
public sealed class WaylandCustomCursorMappingTests
{
    /// <summary>The waiting time that means no limit.</summary>
    private const int NoLimit = -1;

    /// <summary>The shorter waiting time in milliseconds.</summary>
    private const int Short = 30;

    /// <summary>The longer waiting time in milliseconds.</summary>
    private const int Long = 40;

    /// <summary>The width of the wide frame.</summary>
    private const int WideWidth = 2;

    /// <summary>The number of frames in the cursor of the test.</summary>
    private const int FrameCount = 2;

    /// <summary>The cases of <see cref="EarliestPicksTheShorterLimit"/>: the two times and the result.</summary>
    /// <returns>The cases.</returns>
    public static IEnumerable<(int First, int Second, int Expected)> Limits()
    {
        yield return (NoLimit, NoLimit, NoLimit);
        yield return (NoLimit, Short, Short);
        yield return (Long, NoLimit, Long);
        yield return (Long, Short, Short);
        yield return (0, Short, 0);
    }

    /// <summary>The images, order and timing of a decoded cursor reach the Wayland cursor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DecodedCursorKeepsFramesSequenceAndDelays()
    {
        byte[] firstPixels = [1, 2, 3, 255];
        byte[] secondPixels = [4, 5, 6, 255, 7, 8, 9, 0];
        int[] sequence = [1, 0];
        int[] delays = [100, 200];
        var first = new CursorFrame(1, 1, 0, 0, firstPixels);
        var second = new CursorFrame(WideWidth, 1, 1, 0, secondPixels);
        var decoded = new DecodedCursor([first, second], sequence, delays);

        var cursor = WaylandNativeWindowBackend.ToCustomCursor(decoded);

        await Assert.That(cursor.Frames.Length).IsEqualTo(FrameCount);
        await Assert.That(cursor.Frames[1].Width).IsEqualTo(WideWidth);
        await Assert.That(cursor.Frames[1].HotspotX).IsEqualTo(1);
        await Assert.That(cursor.Sequence.SequenceEqual(sequence)).IsTrue();
        await Assert.That(cursor.DelaysMilliseconds.SequenceEqual(delays)).IsTrue();
        await Assert.That(cursor.IsAnimated).IsTrue();
    }

    /// <summary>A waiting time below zero means no limit, and the shorter of two limits wins.</summary>
    /// <param name="first">The first time.</param>
    /// <param name="second">The second time.</param>
    /// <param name="expected">The expected result.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(Limits))]
    public async Task EarliestPicksTheShorterLimit(int first, int second, int expected) =>
        await Assert.That(WaylandNativeWindowBackend.Earliest(first, second)).IsEqualTo(expected);
}
