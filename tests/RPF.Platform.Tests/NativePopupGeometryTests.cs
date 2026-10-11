// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Tests the choice of the monitor of an area and the measuring of the mask of a cursor, which popup placement builds on.</summary>
public sealed class NativePopupGeometryTests
{
    /// <summary>The extent of each of the two monitors.</summary>
    private const double Extent = 100;

    /// <summary>The height of the panel that takes a strip off the work area of the second monitor.</summary>
    private const double PanelHeight = 10;

    /// <summary>A coordinate that is on the first monitor.</summary>
    private const double OnFirst = 40;

    /// <summary>A coordinate that is on the second monitor.</summary>
    private const double OnSecond = 150;

    /// <summary>A coordinate that is right of both monitors.</summary>
    private const double Beyond = 500;

    /// <summary>The side of the test areas.</summary>
    private const double Side = 20;

    /// <summary>The left edge of an area that has 10 units on the first monitor and 10 on the second.</summary>
    private const double Straddling = 90;

    /// <summary>The left edge of an area that has 15 units on the first monitor and 5 on the second.</summary>
    private const double MostlyFirst = 85;

    /// <summary>The width of the test bitmap of a cursor in pixels.</summary>
    private const int BitmapWidth = 16;

    /// <summary>The height of the mask bitmap of a cursor without colour bitmap, which holds the AND mask above the XOR mask.</summary>
    private const int StackedHeight = 32;

    /// <summary>The number of bytes of the AND mask of the test cursor.</summary>
    private const int AndLength = 32;

    /// <summary>The number of bytes of the AND mask and the XOR mask of the test cursor.</summary>
    private const int StackedLength = AndLength * 2;

    /// <summary>The index of the first drawing byte of the test mask, which is the first byte of the third row.</summary>
    private const int FirstByte = 4;

    /// <summary>The index of the last drawing byte of the test mask, which is the second byte of the tenth row.</summary>
    private const int LastByte = 19;

    /// <summary>The hot spot of the test cursor.</summary>
    private const int HotSpot = 5;

    /// <summary>The expected width of the drawn part: nine pixels, as the shell counts them.</summary>
    private const int DrawnWidth = 9;

    /// <summary>The expected height of the drawn part.</summary>
    private const int DrawnHeight = 8;

    /// <summary>The expected hot spot below the top of the drawn part.</summary>
    private const int DrawnHotY = 3;

    /// <summary>The height of the colour bitmap of the test cursor in pixels.</summary>
    private const int ColorHeight = 16;

    /// <summary>The value of a byte of the AND mask that leaves its pixels alone.</summary>
    private const byte Transparent = 0xFF;

    /// <summary>The size of the colour bitmap mask in bytes.</summary>
    private const int ColorMaskLength = 32;

    /// <summary>The size of the buffer that holds the colour bitmap mask and some bytes after it.</summary>
    private const int ColorBufferLength = ColorMaskLength * 2;

    /// <summary>The index of the byte of the XOR mask that the test sets.</summary>
    private const int XorByte = 7;

    /// <summary>Verifies there is no monitor to find among no monitors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoMonitorIsFoundWithoutMonitors()
    {
        var found = NativeMonitorLookup.TryFind([], new(0, 0, Side, Side), out _);

        await Assert.That(found).IsFalse();
    }

    /// <summary>Verifies an area that is empty or has no finite edges finds no monitor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoMonitorIsFoundForAnEmptyArea()
    {
        var found = NativeMonitorLookup.TryFind(Monitors(), Rect.Empty, out _);
        var infinite = NativeMonitorLookup.TryFind(Monitors(), new(double.NaN, 0, 0, 0), out _);

        await Assert.That(found).IsFalse();
        await Assert.That(infinite).IsFalse();
    }

    /// <summary>Verifies an area on the second monitor finds the second monitor, with its work area.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AreaOnTheSecondMonitorFindsIt()
    {
        var found = NativeMonitorLookup.TryFind(Monitors(), new(OnSecond, OnFirst, Side, Side), out var monitor);

        await Assert.That(found).IsTrue();
        await Assert.That(monitor.Bounds).IsEqualTo(new(Extent, 0, Extent, Extent));
        await Assert.That(monitor.WorkArea).IsEqualTo(new(Extent, 0, Extent, Extent - PanelHeight));
    }

    /// <summary>Verifies an area on two monitors finds the one that holds most of it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AreaOnTwoMonitorsFindsTheOneWithMostOfIt()
    {
        _ = NativeMonitorLookup.TryFind(Monitors(), new(MostlyFirst, OnFirst, Side, Side), out var mostlyFirst);
        _ = NativeMonitorLookup.TryFind(Monitors(), new(Straddling + 1, OnFirst, Side, Side), out var mostlySecond);

        await Assert.That(mostlyFirst.Bounds.X).IsEqualTo(0);
        await Assert.That(mostlySecond.Bounds.X).IsEqualTo(Extent);
    }

    /// <summary>Verifies an area that is half on each monitor finds the first, which is the primary monitor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AreaHalfOnEachMonitorFindsThePrimaryMonitor()
    {
        _ = NativeMonitorLookup.TryFind(Monitors(), new(Straddling, OnFirst, Side, Side), out var monitor);

        await Assert.That(monitor.Bounds.X).IsEqualTo(0);
    }

    /// <summary>Verifies a point finds the monitor that holds it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointFindsTheMonitorThatHoldsIt()
    {
        _ = NativeMonitorLookup.TryFind(Monitors(), new(OnSecond, OnFirst, 0, 0), out var monitor);

        await Assert.That(monitor.Bounds.X).IsEqualTo(Extent);
    }

    /// <summary>Verifies an area outside of every monitor finds the nearest one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AreaOutsideEveryMonitorFindsTheNearestOne()
    {
        _ = NativeMonitorLookup.TryFind(Monitors(), new(Beyond, OnFirst, Side, Side), out var right);
        _ = NativeMonitorLookup.TryFind(Monitors(), new(-Beyond, OnFirst, Side, Side), out var left);

        await Assert.That(right.Bounds.X).IsEqualTo(Extent);
        await Assert.That(left.Bounds.X).IsEqualTo(0);
    }

    /// <summary>Verifies a mask that draws nothing stands for the whole bitmap of the cursor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyMaskStandsForTheWholeBitmap()
    {
        var mask = new byte[StackedLength];
        Array.Fill(mask, Transparent, 0, AndLength);

        var extent = NativeCursorMask.Measure(mask, new(BitmapWidth, StackedHeight, false, HotSpot, HotSpot));

        await Assert.That((extent.Width, extent.Height, extent.HotX, extent.HotY)).IsEqualTo((BitmapWidth, StackedHeight, HotSpot, HotSpot));
    }

    /// <summary>Verifies the drawn part of a cursor with stacked masks runs from the first to the last byte that draws, as the shell counts it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StackedMaskIsMeasuredFromItsFirstAndLastDrawingByte()
    {
        var mask = new byte[StackedLength];
        Array.Fill(mask, Transparent, 0, AndLength);
        mask[FirstByte] = 0;
        mask[LastByte] = 0;

        var extent = NativeCursorMask.Measure(mask, new(BitmapWidth, StackedHeight, false, HotSpot, HotSpot));

        await Assert.That((extent.Width, extent.Height, extent.HotX, extent.HotY)).IsEqualTo((DrawnWidth, DrawnHeight, HotSpot, DrawnHotY));
    }

    /// <summary>Verifies a byte of the XOR mask that is not empty draws, though the byte of the AND mask above it leaves the pixels alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XorMaskDrawsToo()
    {
        var mask = new byte[StackedLength];
        Array.Fill(mask, Transparent, 0, AndLength);
        mask[AndLength + FirstByte] = 1;
        mask[AndLength + LastByte] = 1;

        var extent = NativeCursorMask.Measure(mask, new(BitmapWidth, StackedHeight, false, HotSpot, HotSpot));

        await Assert.That((extent.Width, extent.Height, extent.HotY)).IsEqualTo((DrawnWidth, DrawnHeight, DrawnHotY));
    }

    /// <summary>Verifies the XOR mask is left out when the cursor has a colour bitmap, whose mask is not stacked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColorCursorIgnoresTheXorMask()
    {
        var mask = new byte[ColorBufferLength];
        Array.Fill(mask, Transparent, 0, ColorMaskLength);
        mask[ColorMaskLength + XorByte] = 1;

        var extent = NativeCursorMask.Measure(mask, new(BitmapWidth, ColorHeight, true, HotSpot, HotSpot));

        await Assert.That((extent.Width, extent.Height)).IsEqualTo((BitmapWidth, ColorHeight));
    }

    /// <summary>Verifies a mask that is shorter than the bitmap it belongs to stands for the whole bitmap.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShortMaskStandsForTheWholeBitmap()
    {
        var extent = NativeCursorMask.Measure(new byte[1], new(BitmapWidth, StackedHeight, false, HotSpot, HotSpot));

        await Assert.That((extent.Width, extent.Height)).IsEqualTo((BitmapWidth, StackedHeight));
    }

    /// <summary>Creates two monitors side by side, the second of which has a panel along its bottom edge.</summary>
    /// <returns>The monitors.</returns>
    private static NativeMonitor[] Monitors() =>
    [
        new(new(0, 0, Extent, Extent), new(0, 0, Extent, Extent)),
        new(new(Extent, 0, Extent, Extent), new(Extent, 0, Extent, Extent - PanelHeight)),
    ];
}
