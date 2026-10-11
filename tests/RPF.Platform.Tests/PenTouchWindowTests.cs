// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Platform.Tests;

/// <summary>Checks that the pen and touch packets of a native window reach the stylus and touch pipeline and are promoted to the mouse.</summary>
/// <remarks>A text measurer is registered because showing a window lays out the elements that other tests left in the layout queue.</remarks>
[NotInParallel]
public sealed class PenTouchWindowTests
{
    /// <summary>The test surface extent.</summary>
    private const uint Extent = 40;

    /// <summary>The position of the pointer inside the surface.</summary>
    private const float Position = 5;

    /// <summary>The pointer event category.</summary>
    private const uint PointerCategory = 2;

    /// <summary>The pointer motion kind.</summary>
    private const uint Moved = 3;

    /// <summary>The pointer press kind.</summary>
    private const uint Pressed = 4;

    /// <summary>The pointer release kind.</summary>
    private const uint Released = 5;

    /// <summary>The pointer kind for a pen that came into range.</summary>
    private const uint ProximityEntered = 8;

    /// <summary>The pointer kind for a pen that left the range.</summary>
    private const uint ProximityLeft = 9;

    /// <summary>The device value of a pen.</summary>
    private const uint Pen = 1;

    /// <summary>The device value of a touch contact.</summary>
    private const uint TouchContact = 2;

    /// <summary>The pen flag of a held barrel button.</summary>
    private const uint BarrelFlag = 2;

    /// <summary>The identifier of the contact the tests use.</summary>
    private const uint ContactId = 7;

    /// <summary>The pressure of a firm press.</summary>
    private const float FirmPressure = 0.75F;

    /// <summary>A tap of a finger raises the touch events and clicks a button through the promotion to the mouse.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ATouchTapRaisesTouchEventsAndClicksAButton()
    {
        var button = new Button();
        var clicks = 0;
        var touchDowns = 0;
        var touchUps = 0;
        button.Click += (_, _) => clicks++;
        button.TouchDown += (_, _) => touchDowns++;
        button.TouchUp += (_, _) => touchUps++;
        var window = new Window { Content = button, Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        var backend = new PacketBackend();
        var host = new PlatformWpfWindow(window, backend);
        var previousMeasurer = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new RPF.Wpf.Skia.SkiaTextMeasurer();
            host.Show();
            backend.Events.Enqueue(Packet(Pressed, TouchContact, 1));
            host.Pump();
            backend.Events.Enqueue(Packet(Released, TouchContact, 0));
            host.Pump();
        }
        finally
        {
            host.Dispose();
            TextServices.Measurer = previousMeasurer;
        }

        await Assert.That(touchDowns).IsEqualTo(1);
        await Assert.That(touchUps).IsEqualTo(1);
        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>A pen that hovers and presses raises the stylus events, and the mouse events that it is promoted to report the stylus device.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task APenRaisesStylusEventsAndPromotedMouseEventsReportTheStylus()
    {
        var button = new Button();
        var events = new List<string>();
        var mouseStylus = new List<bool>();
        button.StylusInRange += (_, _) => events.Add("inrange");
        button.StylusDown += (_, e) => events.Add($"down {e.GetStylusPoints(button)[0].PressureFactor}");
        button.StylusUp += (_, _) => events.Add("up");
        button.StylusOutOfRange += (_, _) => events.Add("outofrange");
        button.PreviewMouseLeftButtonDown += (_, e) => mouseStylus.Add(e.StylusDevice is not null);
        var window = new Window { Content = button, Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        var backend = new PacketBackend();
        var host = new PlatformWpfWindow(window, backend);
        var previousMeasurer = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new RPF.Wpf.Skia.SkiaTextMeasurer();
            host.Show();
            backend.Events.Enqueue(Packet(ProximityEntered, Pen, 0));
            backend.Events.Enqueue(Packet(Pressed, Pen, FirmPressure));
            backend.Events.Enqueue(Packet(Released, Pen, 0));
            backend.Events.Enqueue(Packet(ProximityLeft, Pen, 0));
            host.Pump();
        }
        finally
        {
            host.Dispose();
            TextServices.Measurer = previousMeasurer;
        }

        await Assert.That(string.Join(",", events)).IsEqualTo("inrange,down 0.75,up,outofrange");
        await Assert.That(mouseStylus.Count).IsEqualTo(1);
        await Assert.That(mouseStylus[0]).IsTrue();
    }

    /// <summary>A pen tap with the barrel button held reaches the elements as the right mouse button and does not click a button.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ABarrelTapRaisesTheRightMouseButton()
    {
        var button = new Button();
        var events = new List<string>();
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        button.PreviewMouseRightButtonDown += (_, e) => events.Add($"rightdown {e.StylusDevice is not null}");
        button.MouseRightButtonUp += (_, e) => events.Add($"rightup {e.StylusDevice is not null}");
        button.PreviewMouseLeftButtonDown += (_, _) => events.Add("leftdown");
        var window = new Window { Content = button, Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        var backend = new PacketBackend();
        var host = new PlatformWpfWindow(window, backend);
        var previousMeasurer = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new RPF.Wpf.Skia.SkiaTextMeasurer();
            host.Show();
            backend.Events.Enqueue(Packet(ProximityEntered, Pen, 0));
            backend.Events.Enqueue(Packet(Pressed, Pen, FirmPressure) with { PenFlags = BarrelFlag });
            backend.Events.Enqueue(Packet(Released, Pen, 0) with { PenFlags = BarrelFlag });
            backend.Events.Enqueue(Packet(ProximityLeft, Pen, 0));
            host.Pump();
        }
        finally
        {
            host.Dispose();
            TextServices.Measurer = previousMeasurer;
        }

        await Assert.That(string.Join(",", events)).IsEqualTo("rightdown True,rightup True");
        await Assert.That(clicks).IsEqualTo(0);
    }

    /// <summary>Mouse packets keep their path: they raise mouse events with no stylus device and no stylus events.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MousePacketsAreUnchanged()
    {
        var button = new Button();
        var stylusEvents = 0;
        var devices = new List<bool>();
        button.PreviewStylusDown += (_, _) => stylusEvents++;
        button.PreviewMouseLeftButtonDown += (_, e) => devices.Add(e.StylusDevice is null);
        var window = new Window { Content = button, Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        var backend = new PacketBackend();
        var host = new PlatformWpfWindow(window, backend);
        var previousMeasurer = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new RPF.Wpf.Skia.SkiaTextMeasurer();
            host.Show();
            backend.Events.Enqueue(Packet(Pressed, 0, 0));
            backend.Events.Enqueue(Packet(Released, 0, 0));
            host.Pump();
        }
        finally
        {
            host.Dispose();
            TextServices.Measurer = previousMeasurer;
        }

        await Assert.That(stylusEvents).IsEqualTo(0);
        await Assert.That(devices.Count).IsEqualTo(1);
        await Assert.That(devices[0]).IsTrue();
    }

    /// <summary>Creates a pointer packet at the test position.</summary>
    /// <param name="kind">The pointer kind.</param>
    /// <param name="device">The device value.</param>
    /// <param name="pressure">The pressure.</param>
    /// <returns>The packet.</returns>
    private static NativeWindowEvent Packet(uint kind, uint device, float pressure) => new()
    {
        Version = 1,
        Category = PointerCategory,
        Kind = kind,
        X = Position,
        Y = Position,
        Button = 1,
        Device = device,
        PointerId = ContactId,
        Pressure = pressure,
    };

    /// <summary>Supplies the packets of a test window.</summary>
    private sealed class PacketBackend : InertWindowBackend, INativeWindowBackend
    {
        /// <summary>Gets the pending packets.</summary>
        public Queue<NativeWindowEvent> Events { get; } = new();

        /// <inheritdoc />
        public new ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => 1;

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public new int Poll(ulong handle, out NativeWindowState state)
        {
            state = new() { Open = 1, Width = Extent, Height = Extent };
            return 0;
        }

        /// <inheritdoc />
        public new int NextEvent(ulong handle, uint version, uint size, out NativeWindowEvent input) => Events.TryDequeue(out input) ? 1 : 0;

        /// <inheritdoc />
        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;
    }
}
