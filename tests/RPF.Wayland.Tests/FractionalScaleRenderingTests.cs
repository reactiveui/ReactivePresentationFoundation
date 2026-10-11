// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland.Tests;

/// <summary>Verifies that a window renders at the fractional scale of the compositor through a viewport, and falls back to the integer scale without the protocols.</summary>
public sealed class FractionalScaleRenderingTests
{
    /// <summary>The version of wl_output the checks announce.</summary>
    private const uint OutputVersion = 4;

    /// <summary>The version of the scale and viewport protocols.</summary>
    private const uint ProtocolVersion = 1;

    /// <summary>The registry name of the first output.</summary>
    private const uint FirstOutput = 10;

    /// <summary>The registry name of the fractional scale manager.</summary>
    private const uint FractionalScaleManager = 13;

    /// <summary>The registry name of the viewporter.</summary>
    private const uint Viewporter = 14;

    /// <summary>The opcode of the request that creates the scale object of a surface.</summary>
    private const int GetFractionalScale = 1;

    /// <summary>The opcode of the preferred scale event.</summary>
    private const int PreferredScaleEvent = 0;

    /// <summary>The opcode of the viewporter request that creates the viewport of a surface.</summary>
    private const int GetViewport = 1;

    /// <summary>The opcode of the viewport request that sets the destination.</summary>
    private const int SetDestination = 2;

    /// <summary>The opcode of the surface request that sets the buffer scale.</summary>
    private const int SetBufferScale = 8;

    /// <summary>The logical size of the window; odd, so that the rounding of the protocol shows.</summary>
    private const int LogicalSize = 101;

    /// <summary>The width of the first output in pixels.</summary>
    private const int OutputWidth = 3840;

    /// <summary>The height of the first output in pixels.</summary>
    private const int OutputHeight = 2160;

    /// <summary>The integer scale of the first output.</summary>
    private const int OutputScale = 2;

    /// <summary>The scale 1.25 in 1/120.</summary>
    private const uint Scale125 = 150;

    /// <summary>The scale 1.5 in 1/120.</summary>
    private const uint Scale150 = 180;

    /// <summary>The scale 1.75 in 1/120.</summary>
    private const uint Scale175 = 210;

    /// <summary>The buffer size at 1.25 for the logical size, 126.25 rounded.</summary>
    private const int Pixels125 = 126;

    /// <summary>The buffer size at 1.5 for the logical size, 151.5 rounded half away from zero.</summary>
    private const int Pixels150 = 152;

    /// <summary>The buffer size at 1.75 for the logical size, 176.75 rounded.</summary>
    private const int Pixels175 = 177;

    /// <summary>The number of scale announcements of the test that changes the scale.</summary>
    private const int ScaleChanges = 2;

    /// <summary>The pointer position in surface units.</summary>
    private const double PointerPosition = 40;

    /// <summary>The pointer position in buffer pixels at 1.25.</summary>
    private const float PointerPixels = 50;

    /// <summary>The factor 1.25.</summary>
    private const double Factor125 = 1.25;

    /// <summary>Gets the first output global.</summary>
    private static (uint Name, string Interface, uint Version) OutputGlobal => (FirstOutput, "wl_output", OutputVersion);

    /// <summary>Gets the fractional scale manager global.</summary>
    private static (uint Name, string Interface, uint Version) ScaleManagerGlobal => (FractionalScaleManager, WpFractionalScaleManagerV1.InterfaceName, ProtocolVersion);

    /// <summary>Gets the viewporter global.</summary>
    private static (uint Name, string Interface, uint Version) ViewporterGlobal => (Viewporter, WpViewporter.InterfaceName, ProtocolVersion);

    /// <summary>Gets the title of the windows.</summary>
    private static ReadOnlySpan<byte> Title => "fractional"u8;

    /// <summary>Gets the sizes and scales the buffer size is checked for.</summary>
    /// <returns>The scale in 1/120 and the buffer size.</returns>
    public static IEnumerable<(uint Scale, int Pixels)> Sizes()
    {
        yield return (Scale125, Pixels125);
        yield return (Scale150, Pixels150);
        yield return (Scale175, Pixels175);
    }

    /// <summary>The buffer of a logical size is the product with the scale, rounded half away from zero.</summary>
    /// <param name="scale">The scale in 1/120.</param>
    /// <param name="pixels">The expected buffer size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Sizes))]
    public async Task BufferLengthRoundsHalfAwayFromZero(uint scale, int pixels)
    {
        await Assert.That(WaylandFractionalScale.BufferLength(LogicalSize, scale)).IsEqualTo(pixels);
        await Assert.That(WaylandFractionalScale.BufferLength(0, scale)).IsEqualTo(0);
        await Assert.That(WaylandFractionalScale.BufferLength(1, 1)).IsEqualTo(1);
    }

    /// <summary>With the fractional scale and a viewporter the window gets a viewport, buffers at the preferred scale, and a destination of its logical size.</summary>
    /// <param name="scale">The scale in 1/120.</param>
    /// <param name="pixels">The expected buffer size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Sizes))]
    public async Task WindowRendersAtTheFractionalScale(uint scale, int pixels)
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(OutputGlobal, ScaleManagerGlobal, ViewporterGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        compositor.SendOutput(compositor.BoundId(FirstOutput), 0, 0, OutputWidth, OutputHeight, OutputScale);
        Synchronize(client);
        using var window = WaylandWindow.Open(client, Title, LogicalSize, LogicalSize);
        var scaleObject = compositor.FirstWords(compositor.BoundId(FractionalScaleManager), GetFractionalScale)[0];
        compositor.Send(scaleObject, PreferredScaleEvent, scale);
        Synchronize(client);
        window.CommitFrame(client.Connection.Add<WlBuffer>(new(client.Connection)), window.PixelWidth, window.PixelHeight);
        Synchronize(client);
        var viewport = compositor.FirstWords(compositor.BoundId(Viewporter), GetViewport)[0];

        using (Assert.Multiple())
        {
            await Assert.That(compositor.SecondWords(compositor.BoundId(Viewporter), GetViewport)[0]).IsEqualTo(window.SurfaceId);
            await Assert.That(window.UsesViewport).IsTrue();
            await Assert.That(window.PixelWidth).IsEqualTo(pixels);
            await Assert.That(window.PixelHeight).IsEqualTo(pixels);
            await Assert.That(window.ScaleFactor).IsEqualTo((double)scale / WpFractionalScaleV1.Denominator);
            await Assert.That(compositor.FirstWords(window.SurfaceId, SetBufferScale)).IsEquivalentTo([1U]);
            await Assert.That(compositor.FirstWords(viewport, SetDestination)).IsEquivalentTo([(uint)LogicalSize]);
            await Assert.That(compositor.SecondWords(viewport, SetDestination)).IsEquivalentTo([(uint)LogicalSize]);
        }
    }

    /// <summary>A new preferred scale tells the system metrics, changes the buffer size, and leaves the destination of the viewport alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScaleChangeResizesTheBufferAndNotifiesTheMetrics()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(OutputGlobal, ScaleManagerGlobal, ViewporterGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, Title, LogicalSize, LogicalSize);
        var scaleObject = compositor.FirstWords(compositor.BoundId(FractionalScaleManager), GetFractionalScale)[0];
        var changes = 0;
        client.MetricsChanged += (_, _) => changes++;

        compositor.Send(scaleObject, PreferredScaleEvent, Scale125);
        Synchronize(client);
        window.CommitFrame(client.Connection.Add<WlBuffer>(new(client.Connection)), window.PixelWidth, window.PixelHeight);
        compositor.Send(scaleObject, PreferredScaleEvent, Scale150);
        Synchronize(client);
        window.CommitFrame(client.Connection.Add<WlBuffer>(new(client.Connection)), window.PixelWidth, window.PixelHeight);
        Synchronize(client);
        var viewport = compositor.FirstWords(compositor.BoundId(Viewporter), GetViewport)[0];

        using (Assert.Multiple())
        {
            await Assert.That(changes).IsEqualTo(ScaleChanges);
            await Assert.That(window.PixelWidth).IsEqualTo(Pixels150);
            await Assert.That(client.SystemScale).IsEqualTo((double)Scale150 / WpFractionalScaleV1.Denominator);
            await Assert.That(compositor.Count(viewport, SetDestination)).IsEqualTo(1);
        }
    }

    /// <summary>The position of the pointer is in buffer pixels at the fractional scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerPositionFollowsTheFractionalScale()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(OutputGlobal, ScaleManagerGlobal, ViewporterGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, Title, LogicalSize, LogicalSize);
        compositor.Send(compositor.FirstWords(compositor.BoundId(FractionalScaleManager), GetFractionalScale)[0], PreferredScaleEvent, Scale125);
        Synchronize(client);

        window.OnPointerMoved(PointerPosition, PointerPosition);

        using (Assert.Multiple())
        {
            await Assert.That(window.PointerX).IsEqualTo(PointerPixels);
            await Assert.That(window.PointerY).IsEqualTo(PointerPixels);
            await Assert.That(window.ScaleFactor).IsEqualTo(Factor125);
        }
    }

    /// <summary>Without a viewporter the window keeps the integer buffer scale, even when the compositor announces a fraction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutViewporterTheIntegerScaleStays()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(OutputGlobal, ScaleManagerGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        compositor.SendOutput(compositor.BoundId(FirstOutput), 0, 0, OutputWidth, OutputHeight, OutputScale);
        Synchronize(client);
        using var window = WaylandWindow.Open(client, Title, LogicalSize, LogicalSize);
        compositor.Send(compositor.FirstWords(compositor.BoundId(FractionalScaleManager), GetFractionalScale)[0], PreferredScaleEvent, Scale125);
        Synchronize(client);
        window.CommitFrame(client.Connection.Add<WlBuffer>(new(client.Connection)), window.PixelWidth, window.PixelHeight);
        Synchronize(client);

        using (Assert.Multiple())
        {
            await Assert.That(window.UsesViewport).IsFalse();
            await Assert.That(window.ScaleFactor).IsEqualTo((double)OutputScale);
            await Assert.That(window.PixelWidth).IsEqualTo(LogicalSize * OutputScale);
            await Assert.That(compositor.FirstWords(window.SurfaceId, SetBufferScale)).IsEquivalentTo([(uint)OutputScale]);
        }
    }

    /// <summary>Without either protocol the window uses the integer scale of its output and creates no viewport.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutTheProtocolsTheIntegerScaleStays()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(OutputGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        compositor.SendOutput(compositor.BoundId(FirstOutput), 0, 0, OutputWidth, OutputHeight, OutputScale);
        Synchronize(client);
        using var window = WaylandWindow.Open(client, Title, LogicalSize, LogicalSize);
        window.CommitFrame(client.Connection.Add<WlBuffer>(new(client.Connection)), window.PixelWidth, window.PixelHeight);
        Synchronize(client);

        using (Assert.Multiple())
        {
            await Assert.That(window.UsesViewport).IsFalse();
            await Assert.That(window.ScaleFactor).IsEqualTo((double)OutputScale);
            await Assert.That(window.PixelHeight).IsEqualTo(LogicalSize * OutputScale);
            await Assert.That(compositor.BoundId(Viewporter)).IsEqualTo(0U);
            await Assert.That(compositor.FirstWords(window.SurfaceId, SetBufferScale)).IsEquivalentTo([(uint)OutputScale]);
        }
    }

    /// <summary>Synchronizes events and the requests they cause.</summary>
    /// <param name="client">The client.</param>
    private static void Synchronize(WaylandClient client)
    {
        client.Connection.Roundtrip();
        client.Connection.Roundtrip();
    }
}
