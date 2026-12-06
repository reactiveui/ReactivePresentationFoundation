// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland.Tests;

/// <summary>Checks the window that is a <c>wl_subsurface</c> of another window, which a <c>WS_CHILD</c> window source stands for.</summary>
public sealed class SubsurfaceWindowTests
{
    /// <summary>The global name of the subcompositor.</summary>
    private const uint SubcompositorName = 20;

    /// <summary>The version of the subcompositor.</summary>
    private const uint SubcompositorVersion = 1;

    /// <summary>The opcode of wl_subcompositor.get_subsurface.</summary>
    private const int GetSubsurface = 1;

    /// <summary>The opcode of wl_subsurface.destroy.</summary>
    private const int DestroySubsurface = 0;

    /// <summary>The opcode of wl_subsurface.set_position.</summary>
    private const int SetPosition = 1;

    /// <summary>The opcode of wl_subsurface.set_desync.</summary>
    private const int SetDesync = 5;

    /// <summary>The opcode of wl_surface.commit.</summary>
    private const int Commit = 6;

    /// <summary>The logical width and height of the parent.</summary>
    private const int ParentSize = 300;

    /// <summary>The horizontal position of the subsurface.</summary>
    private const int ChildX = 12;

    /// <summary>The vertical position of the subsurface.</summary>
    private const int ChildY = 34;

    /// <summary>The width of the subsurface.</summary>
    private const int ChildWidth = 120;

    /// <summary>The height of the subsurface.</summary>
    private const int ChildHeight = 80;

    /// <summary>The horizontal position the test moves the subsurface to.</summary>
    private const int MovedX = 50;

    /// <summary>The vertical position the test moves the subsurface to.</summary>
    private const int MovedY = -6;

    /// <summary>The width the test resizes the subsurface to.</summary>
    private const int ResizedWidth = 64;

    /// <summary>The height the test resizes the subsurface to.</summary>
    private const int ResizedHeight = 48;

    /// <summary>The number of set_position requests of the move test: the one that places the subsurface and the one for the new position.</summary>
    private const int PositionRequests = 2;

    /// <summary>The opcode of wl_surface.attach.</summary>
    private const int Attach = 1;

    /// <summary>Gets the window title of the tests.</summary>
    private static ReadOnlySpan<byte> Title => "parent"u8;

    /// <summary>Gets the subcompositor global the scripted compositor offers.</summary>
    private static (uint Name, string Interface, uint Version) SubcompositorGlobal => (SubcompositorName, WlSubcompositor.InterfaceName, SubcompositorVersion);

    /// <summary>Opening a subsurface window makes its surface a subsurface of the parent, with desync and the position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpeningASubsurfaceWindowSendsTheRequests()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        Synchronize(client);
        var subcompositor = compositor.BoundId(SubcompositorName);
        var subsurface = compositor.FirstWords(subcompositor, GetSubsurface)[0];

        using (Assert.Multiple())
        {
            await Assert.That(compositor.SecondWords(subcompositor, GetSubsurface)).IsEquivalentTo([child.SurfaceId]);
            await Assert.That(compositor.Count(subsurface, SetDesync)).IsEqualTo(1);
            await Assert.That(compositor.FirstWords(subsurface, SetPosition)).IsEquivalentTo([(uint)ChildX]);
            await Assert.That(compositor.SecondWords(subsurface, SetPosition)).IsEquivalentTo([(uint)ChildY]);
            await Assert.That(child.IsSubsurface).IsTrue();
            await Assert.That(child.IsOpen).IsTrue();
            await Assert.That(child.Parent).IsSameReferenceAs(parent);
            await Assert.That(child.Width).IsEqualTo(ChildWidth);
            await Assert.That(child.Height).IsEqualTo(ChildHeight);
            await Assert.That(parent.IsSubsurface).IsFalse();
        }
    }

    /// <summary>A compositor without a subcompositor gives no subsurface window.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WithoutASubcompositorThereIsNoSubsurfaceWindow()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor();
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);

        await Assert.That(WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))).IsNull();
    }

    /// <summary>Moving the subsurface sends set_position once for a new position and commits the parent, and the same position sends nothing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MovingTheSubsurfaceSetsThePositionAndCommitsTheParent()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        Synchronize(client);
        var subsurface = compositor.FirstWords(compositor.BoundId(SubcompositorName), GetSubsurface)[0];
        var commits = compositor.Count(parent.SurfaceId, Commit);

        child.SetPosition(MovedX, MovedY);
        child.SetPosition(MovedX, MovedY);
        Synchronize(client);

        using (Assert.Multiple())
        {
            await Assert.That(compositor.Count(subsurface, SetPosition)).IsEqualTo(PositionRequests);
            await Assert.That((int)compositor.FirstWords(subsurface, SetPosition)[1]).IsEqualTo(MovedX);
            await Assert.That((int)compositor.SecondWords(subsurface, SetPosition)[1]).IsEqualTo(MovedY);
            await Assert.That(compositor.Count(parent.SurfaceId, Commit)).IsEqualTo(commits + 1);
            await Assert.That(child.SubsurfaceX).IsEqualTo(MovedX);
            await Assert.That(child.SubsurfaceY).IsEqualTo(MovedY);
        }
    }

    /// <summary>A size request sets the size of the subsurface at once, as it has no configure of its own, and the toplevel limits do not apply.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ASizeRequestResizesTheSubsurface()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;

        child.SetRequestedSize(ResizedWidth, double.NaN);
        var widthOnly = (child.Width, child.Height);
        child.SetRequestedSize(ResizedWidth, ResizedHeight);

        using (Assert.Multiple())
        {
            await Assert.That(widthOnly).IsEqualTo((ResizedWidth, ChildHeight));
            await Assert.That(child.Width).IsEqualTo(ResizedWidth);
            await Assert.That(child.Height).IsEqualTo(ResizedHeight);
            await Assert.That(child.PixelWidth).IsEqualTo(ResizedWidth * child.Scale);
        }
    }

    /// <summary>A frame is attached to the surface of the subsurface and committed there, not to the parent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AFrameIsCommittedOnTheSurfaceOfTheSubsurface()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        Synchronize(client);
        var parentAttaches = compositor.Count(parent.SurfaceId, Attach);

        child.CommitFrame(client.Connection.Add<WlBuffer>(new(client.Connection)), child.PixelWidth, child.PixelHeight);
        Synchronize(client);

        using (Assert.Multiple())
        {
            await Assert.That(compositor.Count(child.SurfaceId, Attach)).IsEqualTo(1);
            await Assert.That(compositor.Count(parent.SurfaceId, Attach)).IsEqualTo(parentAttaches);
        }
    }

    /// <summary>Disposing the subsurface window destroys its subsurface before its surface, and the window closes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposingTheSubsurfaceWindowDestroysTheSubsurface()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        Synchronize(client);
        var subsurface = compositor.FirstWords(compositor.BoundId(SubcompositorName), GetSubsurface)[0];

        child.Dispose();
        Synchronize(client);

        using (Assert.Multiple())
        {
            await Assert.That(child.IsOpen).IsFalse();
            await Assert.That(compositor.Count(subsurface, DestroySubsurface)).IsEqualTo(1);
            await Assert.That(parent.IsOpen).IsTrue();
        }
    }

    /// <summary>Completes the requests the client has made.</summary>
    /// <param name="client">The client.</param>
    private static void Synchronize(WaylandClient client)
    {
        client.Connection.Roundtrip();
        client.Connection.Roundtrip();
    }
}
