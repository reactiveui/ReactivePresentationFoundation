// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the contact size that a host reports becomes the bounds and the size of the touch point.</summary>
[NotInParallel]
public sealed class HostTouchContactSizeTests
{
    /// <summary>The horizontal position of the contact relative to the root.</summary>
    private const double PointX = 30;

    /// <summary>The vertical position of the contact relative to the root.</summary>
    private const double PointY = 40;

    /// <summary>The width of the contact area.</summary>
    private const float ContactWidth = 20;

    /// <summary>The height of the contact area.</summary>
    private const float ContactHeight = 12;

    /// <summary>The number of halves of the contact size that lie on each side of its center.</summary>
    private const float Halves = 2;

    /// <summary>The identifier of the touch contact.</summary>
    private const int ContactId = 3;

    /// <summary>The time of the reports in milliseconds.</summary>
    private const int Time = 1000;

    /// <summary>A contact with a size has bounds of that size centered on its position, both relative to the root and to an element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheBoundsAreCenteredOnTheContact()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            TouchPoint? inRoot = null;
            TouchPoint? inChild = null;
            host.Root.TouchDown += (_, e) =>
            {
                inRoot = e.GetTouchPoint(null);
                inChild = e.GetTouchPoint(host.Child);
            };
            host.Processor.Process(new(HostPointerDevice.Touch, HostPointerAction.Down, ContactId, new(PointX, PointY), 1, 0, 0, HostPenState.None, Time, ContactWidth, ContactHeight));
            host.Processor.Process(new(HostPointerDevice.Touch, HostPointerAction.Up, ContactId, new(PointX, PointY), 0, 0, 0, HostPenState.None, Time + 1));
            return (inRoot!, inChild!);
        });

        await Assert.That(result.Item1.Size).IsEqualTo(new(ContactWidth, ContactHeight));
        await Assert.That(result.Item1.Bounds).IsEqualTo(new(PointX - (ContactWidth / Halves), PointY - (ContactHeight / Halves), ContactWidth, ContactHeight));
        await Assert.That(result.Item2.Size).IsEqualTo(new(ContactWidth, ContactHeight));
        await Assert.That(result.Item2.Bounds.X).IsEqualTo(result.Item2.Position.X - (ContactWidth / Halves));
    }

    /// <summary>A contact that reports no size has empty bounds at its position, as before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AContactWithoutSizeHasEmptyBounds()
    {
        var size = PenTouchHarness.Run(static host =>
        {
            TouchPoint? point = null;
            host.Root.TouchDown += (_, e) => point = e.GetTouchPoint(null);
            host.Processor.Process(new(HostPointerDevice.Touch, HostPointerAction.Down, ContactId, new(PointX, PointY), 1, 0, 0, HostPenState.None, Time));
            host.Processor.Process(new(HostPointerDevice.Touch, HostPointerAction.Up, ContactId, new(PointX, PointY), 0, 0, 0, HostPenState.None, Time + 1));
            return point!.Size;
        });

        await Assert.That(size).IsEqualTo(new(0, 0));
    }

    /// <summary>The intermediate points of a contact carry the size as well.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IntermediatePointsCarryTheSize()
    {
        var sizes = PenTouchHarness.Run(static host =>
        {
            var result = new List<Size>();
            host.Root.TouchDown += (_, e) =>
            {
                foreach (var point in e.TouchDevice.GetIntermediateTouchPoints(null))
                {
                    result.Add(point.Size);
                }
            };
            host.Processor.Process(new(HostPointerDevice.Touch, HostPointerAction.Down, ContactId, new(PointX, PointY), 1, 0, 0, HostPenState.None, Time, ContactWidth, ContactHeight));
            host.Processor.Process(new(HostPointerDevice.Touch, HostPointerAction.Up, ContactId, new(PointX, PointY), 0, 0, 0, HostPenState.None, Time + 1));
            return result;
        });

        await Assert.That(sizes.Count).IsGreaterThan(0);
        await Assert.That(sizes[0]).IsEqualTo(new(ContactWidth, ContactHeight));
    }
}
