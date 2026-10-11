// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies stylus event data and the tablet catalogue that has no hardware behind it.</summary>
public sealed class StylusEventArgsTests
{
    /// <summary>The timestamp given to the events under test.</summary>
    private const int Timestamp = 123;

    /// <summary>The identifier of the stylus under test.</summary>
    private const int StylusId = 3;

    /// <summary>The name of the stylus under test.</summary>
    private const string StylusName = "Pen";

    /// <summary>The name of the button under test.</summary>
    private const string ButtonName = "Eraser";

    /// <summary>The bubbling stylus probe event.</summary>
    private static readonly RoutedEvent StylusProbe = EventManager.RegisterRoutedEvent(
        "StylusEventArgsProbe",
        RoutingStrategy.Bubble,
        typeof(StylusEventHandler),
        typeof(StylusEventArgsTests));

    /// <summary>A stylus event reports the stylus, timestamp and inactive state it was created with.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StylusEventExposesStylusAndInactiveState()
    {
        var stylus = CreateStylus();
        var args = new StylusEventArgs(stylus, Timestamp);
        await Assert.That(args.StylusDevice).IsSameReferenceAs(stylus);
        await Assert.That(args.Timestamp).IsEqualTo(Timestamp);
        await Assert.That(args.InAir).IsFalse();
        await Assert.That(args.Inverted).IsFalse();
        await Assert.That(() => args.GetPosition(null)).Throws<InvalidOperationException>();
        await Assert.That(() => args.GetStylusPoints(null)).Throws<InvalidOperationException>();
    }

    /// <summary>A typed handler receives stylus input through the routed event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedHandlerReceivesStylusInputThroughRoute()
    {
        var border = new Border();
        var received = new List<StylusEventArgs>();
        StylusEventHandler handler = (_, e) => received.Add(e);
        border.AddHandler(StylusProbe, handler);
        border.RaiseEvent(new StylusEventArgs(CreateStylus(), Timestamp) { RoutedEvent = StylusProbe });
        await Assert.That(received.Count).IsEqualTo(1);
        await Assert.That(received[0].Timestamp).IsEqualTo(Timestamp);
        GC.KeepAlive(handler);
    }

    /// <summary>A stylus down event starts with no tap count, which tap tracking will later report.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StylusDownStartsWithNoTapCount()
    {
        var args = new StylusDownEventArgs(CreateStylus(), Timestamp);
        await Assert.That(args.TapCount).IsEqualTo(0);
        await Assert.That(args.StylusDevice).IsNotNull();
    }

    /// <summary>A button event reports the button that changed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonEventReportsChangedButton()
    {
        var button = (StylusButton)Activator.CreateInstance(
            typeof(StylusButton),
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [null, ButtonName, Guid.Empty, default(StylusButtonState)],
            null)!;
        var args = new StylusButtonEventArgs(CreateStylus(), Timestamp, button);
        await Assert.That(args.StylusButton).IsSameReferenceAs(button);
    }

    /// <summary>A system gesture event reports the gesture that was performed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemGestureEventReportsGesture()
    {
        var args = new StylusSystemGestureEventArgs(CreateStylus(), Timestamp, default(SystemGesture));
        await Assert.That(args.SystemGesture).IsEqualTo(default(SystemGesture));
    }

    /// <summary>The tablet catalogue is empty and has no current tablet until hardware is connected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabletCatalogueIsEmptyWithoutHardware()
    {
        await Assert.That(Tablet.TabletDevices.Count).IsEqualTo(0);
        await Assert.That(Tablet.CurrentTabletDevice).IsNull();
    }

    /// <summary>Creates a stylus device with the framework constructor, since no hardware provides one.</summary>
    /// <returns>The stylus device.</returns>
    private static StylusDevice CreateStylus() => (StylusDevice)Activator.CreateInstance(
        typeof(StylusDevice),
        BindingFlags.NonPublic | BindingFlags.Instance,
        null,
        [null, StylusId, StylusName, new List<StylusButton>()],
        null)!;
}
