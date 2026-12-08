// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Protocol;

namespace RPF.Wayland.Tests;

/// <summary>Checks that the client follows outputs that come and go, takes their logical geometry from xdg_output, and tells the system metrics about each change.</summary>
public sealed class OutputLifecycleTests
{
    /// <summary>The registry name of the first output.</summary>
    private const uint FirstOutput = 10;

    /// <summary>The registry name of the second output.</summary>
    private const uint SecondOutput = 11;

    /// <summary>The registry name of the output manager.</summary>
    private const uint OutputManager = 12;

    /// <summary>The registry name of the fractional scale manager.</summary>
    private const uint FractionalScaleManager = 13;

    /// <summary>The version of wl_output that has the release request.</summary>
    private const uint OutputVersion = 4;

    /// <summary>The version of the output manager that sends no done event.</summary>
    private const uint ManagerVersion = 3;

    /// <summary>The version of the output manager that sends done events of its own.</summary>
    private const uint OldManagerVersion = 2;

    /// <summary>The opcode of wl_output.release.</summary>
    private const int OutputRelease = 0;

    /// <summary>The opcode of zxdg_output_manager_v1.get_xdg_output.</summary>
    private const int GetXdgOutput = 1;

    /// <summary>The opcode of zxdg_output_v1.destroy.</summary>
    private const int XdgOutputDestroy = 0;

    /// <summary>The opcode of zxdg_output_v1.done.</summary>
    private const int XdgOutputDone = 2;

    /// <summary>The opcode of the fractional scale request that creates the scale object of a surface.</summary>
    private const int GetFractionalScale = 1;

    /// <summary>The opcode of the preferred scale event.</summary>
    private const int PreferredScaleEvent = 0;

    /// <summary>The width of the first output in pixels.</summary>
    private const int FullWidth = 3840;

    /// <summary>The height of the first output in pixels.</summary>
    private const int FullHeight = 2160;

    /// <summary>The width of the first output at a scale of two.</summary>
    private const int HalfWidth = 1920;

    /// <summary>The height of the first output at a scale of two.</summary>
    private const int HalfHeight = 1080;

    /// <summary>The scale of the first output.</summary>
    private const int DoubleScale = 2;

    /// <summary>The logical width of an output at a scale of one and a half.</summary>
    private const int FractionalWidth = 2560;

    /// <summary>The logical height of an output at a scale of one and a half.</summary>
    private const int FractionalHeight = 1440;

    /// <summary>The logical left edge xdg_output reports for the second output.</summary>
    private const int LogicalLeft = 2560;

    /// <summary>The window size of the checks that open a window.</summary>
    private const int WindowSize = 200;

    /// <summary>The preferred scale of one and a half, in 1/120.</summary>
    private const uint OneAndAHalf = 180;

    /// <summary>The preferred scale of one and a half, as a multiple of one.</summary>
    private const double ScaleOneAndAHalf = 1.5;

    /// <summary>The number of outputs of the checks that have two.</summary>
    private const int TwoOutputs = 2;

    /// <summary>Gets the first output global.</summary>
    private static (uint Name, string Interface, uint Version) FirstOutputGlobal => (FirstOutput, "wl_output", OutputVersion);

    /// <summary>Gets the second output global.</summary>
    private static (uint Name, string Interface, uint Version) SecondOutputGlobal => (SecondOutput, "wl_output", OutputVersion);

    /// <summary>Gets the output manager global.</summary>
    private static (uint Name, string Interface, uint Version) OutputManagerGlobal => (OutputManager, ZxdgOutputManagerV1.InterfaceName, ManagerVersion);

    /// <summary>A removed output is no longer a screen, is released, and tells the system metrics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedOutputLeavesTheScreens()
    {
        RequireLinux();
        using var compositor = new ScriptedOutputCompositor(FirstOutputGlobal, SecondOutputGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        compositor.SendOutput(compositor.BoundId(FirstOutput), 0, 0, FullWidth, FullHeight, DoubleScale);
        compositor.SendOutput(compositor.BoundId(SecondOutput), HalfWidth, 0, HalfWidth, HalfHeight, 1);
        Synchronize(client);
        var before = client.GetScreens();
        var changes = 0;
        client.MetricsChanged += (_, _) => changes++;
        var secondId = compositor.BoundId(SecondOutput);

        compositor.RemoveGlobal(SecondOutput);
        Synchronize(client);
        var after = client.GetScreens();

        using (Assert.Multiple())
        {
            await Assert.That(before.Count).IsEqualTo(TwoOutputs);
            await Assert.That(after.Count).IsEqualTo(1);
            await Assert.That(after[0]).IsEqualTo(new(0, 0, HalfWidth, HalfHeight));
            await Assert.That(client.Outputs.Count).IsEqualTo(1);
            await Assert.That(changes).IsEqualTo(1);
            await Assert.That(compositor.Count(secondId, OutputRelease)).IsEqualTo(1);
        }
    }

    /// <summary>When the primary output goes away the next one is the first screen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NextOutputBecomesPrimaryWhenTheFirstGoesAway()
    {
        RequireLinux();
        using var compositor = new ScriptedOutputCompositor(FirstOutputGlobal, SecondOutputGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        compositor.SendOutput(compositor.BoundId(FirstOutput), 0, 0, FullWidth, FullHeight, DoubleScale);
        compositor.SendOutput(compositor.BoundId(SecondOutput), HalfWidth, 0, FullWidth, FullHeight, 1);
        Synchronize(client);

        compositor.RemoveGlobal(FirstOutput);
        Synchronize(client);
        var screens = client.GetScreens();

        await Assert.That(screens.Count).IsEqualTo(1);
        await Assert.That(screens[0]).IsEqualTo(new(HalfWidth, 0, FullWidth, FullHeight));
    }

    /// <summary>The largest scale follows the outputs that are still there.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutputScaleIgnoresARemovedOutput()
    {
        RequireLinux();
        using var compositor = new ScriptedOutputCompositor(FirstOutputGlobal, SecondOutputGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        compositor.SendOutput(compositor.BoundId(FirstOutput), 0, 0, FullWidth, FullHeight, DoubleScale);
        compositor.SendOutput(compositor.BoundId(SecondOutput), HalfWidth, 0, HalfWidth, HalfHeight, 1);
        Synchronize(client);
        var before = client.OutputScale;

        compositor.RemoveGlobal(FirstOutput);
        Synchronize(client);

        await Assert.That(before).IsEqualTo(DoubleScale);
        await Assert.That(client.OutputScale).IsEqualTo(1);
    }

    /// <summary>The logical position and size of xdg_output replace the position of wl_output and the mode over the scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LogicalGeometryReplacesTheModeOverTheScale()
    {
        RequireLinux();
        using var compositor = new ScriptedOutputCompositor(FirstOutputGlobal, OutputManagerGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        var output = compositor.BoundId(FirstOutput);
        var xdgOutput = compositor.FirstWords(compositor.BoundId(OutputManager), GetXdgOutput)[0];
        compositor.SendOutput(output, 0, 0, FullWidth, FullHeight, DoubleScale);
        compositor.SendLogicalGeometry(xdgOutput, LogicalLeft, 0, FractionalWidth, FractionalHeight);
        compositor.SendDone(output);
        Synchronize(client);
        var screens = client.GetScreens();

        using (Assert.Multiple())
        {
            await Assert.That(xdgOutput).IsNotEqualTo(0U);
            await Assert.That(compositor.SecondWords(compositor.BoundId(OutputManager), GetXdgOutput)[0]).IsEqualTo(output);
            await Assert.That(screens.Count).IsEqualTo(1);
            await Assert.That(screens[0]).IsEqualTo(new(LogicalLeft, 0, FractionalWidth, FractionalHeight));
        }
    }

    /// <summary>An output manager that is announced after the outputs still gets a logical geometry object for each of them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LateOutputManagerAttachesToTheOutputs()
    {
        RequireLinux();
        using var compositor = new ScriptedOutputCompositor(FirstOutputGlobal, SecondOutputGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));

        compositor.SendGlobal(OutputManager, ZxdgOutputManagerV1.InterfaceName, ManagerVersion);
        Synchronize(client);
        var manager = compositor.BoundId(OutputManager);

        await Assert.That(manager).IsNotEqualTo(0U);
        await Assert.That(compositor.Count(manager, GetXdgOutput)).IsEqualTo(TwoOutputs);
    }

    /// <summary>A removed output destroys its logical geometry object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedOutputDestroysItsLogicalGeometry()
    {
        RequireLinux();
        using var compositor = new ScriptedOutputCompositor(FirstOutputGlobal, OutputManagerGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        var xdgOutput = compositor.FirstWords(compositor.BoundId(OutputManager), GetXdgOutput)[0];

        compositor.RemoveGlobal(FirstOutput);
        Synchronize(client);

        await Assert.That(compositor.Count(xdgOutput, XdgOutputDestroy)).IsEqualTo(1);
    }

    /// <summary>A manager before version 3 ends a group of changes with its own done event, which tells the system metrics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OldManagerDoneTellsTheSystemMetrics()
    {
        RequireLinux();
        (uint Name, string Interface, uint Version) oldManager = (OutputManager, ZxdgOutputManagerV1.InterfaceName, OldManagerVersion);
        using var compositor = new ScriptedOutputCompositor(FirstOutputGlobal, oldManager);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        var xdgOutput = compositor.FirstWords(compositor.BoundId(OutputManager), GetXdgOutput)[0];
        var changes = 0;
        client.MetricsChanged += (_, _) => changes++;

        compositor.Send(xdgOutput, XdgOutputDone);
        Synchronize(client);

        await Assert.That(changes).IsEqualTo(1);
    }

    /// <summary>A manager of version 3 sends no done event of its own, so the done of wl_output is the only notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentManagerDoesNotNotifyOnItsOwn()
    {
        RequireLinux();
        using var compositor = new ScriptedOutputCompositor(FirstOutputGlobal, OutputManagerGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        var xdgOutput = compositor.FirstWords(compositor.BoundId(OutputManager), GetXdgOutput)[0];
        var changes = 0;
        client.MetricsChanged += (_, _) => changes++;

        compositor.Send(xdgOutput, XdgOutputDone);
        Synchronize(client);

        await Assert.That(changes).IsEqualTo(0);
    }

    /// <summary>A window gets the scale object of its surface, and the scale the compositor prefers is a fraction of 120.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowReadsTheFractionalScaleOfItsSurface()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        (uint Name, string Interface, uint Version) scaleManager = (FractionalScaleManager, WpFractionalScaleManagerV1.InterfaceName, 1);
        using var compositor = new ScriptedOutputCompositor(FirstOutputGlobal, scaleManager);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "fractional"u8, WindowSize, WindowSize);
        var manager = compositor.BoundId(FractionalScaleManager);
        var scaleObject = compositor.FirstWords(manager, GetFractionalScale)[0];
        var changes = 0;
        client.MetricsChanged += (_, _) => changes++;
        var before = window.FractionalScale;

        compositor.Send(scaleObject, PreferredScaleEvent, OneAndAHalf);
        Synchronize(client);

        using (Assert.Multiple())
        {
            await Assert.That(compositor.SecondWords(manager, GetFractionalScale)[0]).IsEqualTo(window.SurfaceId);
            await Assert.That(before).IsEqualTo(1.0);
            await Assert.That(window.FractionalScale).IsEqualTo(ScaleOneAndAHalf);
            await Assert.That(changes).IsEqualTo(1);
        }
    }

    /// <summary>Requires the Linux transport used by the scripted compositor.</summary>
    private static void RequireLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("The Wayland output lifecycle test requires Linux.");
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
