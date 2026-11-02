// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies touch contact values, frame coordinate conversion and frame delivery.</summary>
public sealed class TouchTests
{
    /// <summary>The timestamp given to the frame under test.</summary>
    private const int FrameTimestamp = 42;

    /// <summary>The name of the internal frame delivery method.</summary>
    private const string ReportFrameName = "ReportFrame";

    /// <summary>The number of contacts in the second frame under test.</summary>
    private const int ContactCount = 2;

    /// <summary>The number of contacts in the frame under test.</summary>
    private const int SingleContact = 1;

    /// <summary>The window-local contact x coordinate.</summary>
    private const double ContactX = 5;

    /// <summary>The window-local contact y coordinate.</summary>
    private const double ContactY = 6;

    /// <summary>The contact width.</summary>
    private const double ContactWidth = 2;

    /// <summary>The contact height.</summary>
    private const double ContactHeight = 3;

    /// <summary>The window-local contact position.</summary>
    private static readonly Point ContactPosition = new(ContactX, ContactY);

    /// <summary>The window-local contact bounds.</summary>
    private static readonly Rect ContactBounds = new(ContactX, ContactY, ContactWidth, ContactHeight);

    /// <summary>A contact exposes the position, bounds, size and action it was created with.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContactExposesItsValues()
    {
        TouchPoint point = new(null, ContactPosition, ContactBounds, TouchAction.Move);
        await Assert.That(point.Position).IsEqualTo(ContactPosition);
        await Assert.That(point.Bounds).IsEqualTo(ContactBounds);
        await Assert.That(point.Size).IsEqualTo(ContactBounds.Size);
        await Assert.That(point.Action).IsEqualTo(TouchAction.Move);
    }

    /// <summary>Contacts with the same values are equal and different actions are not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContactsWithSameValuesAreEqual()
    {
        TouchPoint first = new(null, ContactPosition, ContactBounds, TouchAction.Down);
        TouchPoint same = new(null, ContactPosition, ContactBounds, TouchAction.Down);
        TouchPoint other = new(null, ContactPosition, ContactBounds, TouchAction.Up);
        await Assert.That(first.Equals(same)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(same.GetHashCode());
        await Assert.That(first.Equals(other)).IsFalse();
    }

    /// <summary>The contact collection keeps contacts in the order they were added.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContactCollectionKeepsOrder()
    {
        var points = new TouchPointCollection();
        TouchPoint first = new(null, ContactPosition, ContactBounds, TouchAction.Down);
        TouchPoint second = new(null, ContactPosition, ContactBounds, TouchAction.Up);
        points.Add(first);
        points.Add(second);
        await Assert.That(points.Count).IsEqualTo(ContactCount);
        await Assert.That(points[0]).IsSameReferenceAs(first);
        await Assert.That(points[1]).IsSameReferenceAs(second);
    }

    /// <summary>A frame converts its contacts into the coordinates of the element it is read for.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameConvertsContactsToElementCoordinates()
    {
        TouchPointCollection points = [new(null, ContactPosition, ContactBounds, TouchAction.Move)];
        var frame = CreateFrame(FrameTimestamp, points);
        var border = new Border();
        var converted = frame.GetTouchPoints(border);
        await Assert.That(frame.Timestamp).IsEqualTo(FrameTimestamp);
        await Assert.That(converted.Count).IsEqualTo(SingleContact);
        await Assert.That(converted[0].Position).IsEqualTo(ContactPosition);
        await Assert.That(frame.GetPrimaryTouchPoint(border).Size).IsEqualTo(ContactBounds.Size);
    }

    /// <summary>An empty frame has no primary contact, and conversion requires an element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyFrameHasNoPrimaryContact()
    {
        var frame = CreateFrame(FrameTimestamp, []);
        await Assert.That(frame.GetPrimaryTouchPoint(new Border())).IsNull();
        await Assert.That(() => frame.GetTouchPoints(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>A reported frame is delivered to the touch frame subscribers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReportedFrameReachesSubscribers()
    {
        var received = new List<int>();
        TouchFrameEventHandler handler = (_, e) => received.Add(e.Timestamp);
        Touch.FrameReported += handler;
        try
        {
            ReportFrame(CreateFrame(FrameTimestamp, []));
        }
        finally
        {
            Touch.FrameReported -= handler;
        }

        await Assert.That(received.Count).IsEqualTo(SingleContact);
        await Assert.That(received[0]).IsEqualTo(FrameTimestamp);
    }

    /// <summary>Creates a frame with the framework constructor.</summary>
    /// <param name="timestamp">The frame timestamp.</param>
    /// <param name="points">The contact points.</param>
    /// <returns>The frame.</returns>
    private static TouchFrameEventArgs CreateFrame(int timestamp, TouchPointCollection points) =>
        (TouchFrameEventArgs)Activator.CreateInstance(
            typeof(TouchFrameEventArgs),
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [timestamp, points],
            null)!;

    /// <summary>Reports a frame through the framework's internal delivery path.</summary>
    /// <param name="frame">The frame to report.</param>
    private static void ReportFrame(TouchFrameEventArgs frame) =>
        typeof(Touch).GetMethod(ReportFrameName, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [frame]);
}
