// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using RPF.Wayland.Protocol;

namespace RPF.Wayland.Tests;

/// <summary>
/// Checks what a window that is a <c>wl_subsurface</c> of another window adds on Wayland: showing and hiding it alone, moving it to another parent, handing it the
/// keyboard focus of its parent, popups that are anchored to it, and the focus and enabled state of the surfaces that an HwndHost shows.
/// </summary>
public sealed class SubsurfaceHostingTests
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

    /// <summary>The opcode of wl_surface.attach.</summary>
    private const int Attach = 1;

    /// <summary>The opcode of wl_surface.commit.</summary>
    private const int Commit = 6;

    /// <summary>The opcode of xdg_wm_base.create_positioner.</summary>
    private const int CreatePositioner = 1;

    /// <summary>The opcode of xdg_wm_base.get_xdg_surface.</summary>
    private const int GetXdgSurface = 2;

    /// <summary>The opcode of xdg_surface.get_toplevel.</summary>
    private const int GetToplevel = 1;

    /// <summary>The opcode of xdg_surface.get_popup.</summary>
    private const int GetPopup = 2;

    /// <summary>The opcode of xdg_positioner.set_anchor_rect.</summary>
    private const int SetAnchorRect = 2;

    /// <summary>The opcode of xdg_positioner.set_offset.</summary>
    private const int SetOffset = 6;

    /// <summary>The xdg_toplevel state number of activated.</summary>
    private const uint ActivatedState = 4;

    /// <summary>The logical width and height of a parent.</summary>
    private const int ParentSize = 300;

    /// <summary>The horizontal position of the subsurface.</summary>
    private const int ChildX = 12;

    /// <summary>The vertical position of the subsurface.</summary>
    private const int ChildY = 34;

    /// <summary>The width of the subsurface.</summary>
    private const int ChildWidth = 8;

    /// <summary>The height of the subsurface.</summary>
    private const int ChildHeight = 4;

    /// <summary>The number of subsurface requests that a move to another parent makes: one for each parent.</summary>
    private const int TwoSubsurfaces = 2;

    /// <summary>The evdev code of the A key.</summary>
    private const uint KeyA = 30;

    /// <summary>The number of packets that a key press with text makes: the key and the text.</summary>
    private const int KeyAndText = 2;

    /// <summary>The number of bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The number of buffers of the release check.</summary>
    private const int TwoBuffers = 2;

    /// <summary>Gets the window title of the tests.</summary>
    private static ReadOnlySpan<byte> Title => "parent"u8;

    /// <summary>Gets the subcompositor global the scripted compositor offers.</summary>
    private static (uint Name, string Interface, uint Version) SubcompositorGlobal => (SubcompositorName, WlSubcompositor.InterfaceName, SubcompositorVersion);

    /// <summary>Hiding a subsurface attaches no buffer and commits it; the subsurface stays open and a frame committed while it is hidden attaches no buffer either.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HidingASubsurfaceAttachesNoBuffer()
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
        var attaches = compositor.Count(child.SurfaceId, Attach);
        var commits = compositor.Count(child.SurfaceId, Commit);

        child.SetSubsurfaceVisible(false);
        child.SetSubsurfaceVisible(false);
        child.CommitFrame(client.Connection.Add<WlBuffer>(new(client.Connection)), child.PixelWidth, child.PixelHeight);
        Synchronize(client);
        var buffers = compositor.FirstWords(child.SurfaceId, Attach);

        using (Assert.Multiple())
        {
            await Assert.That(child.IsSubsurfaceVisible).IsFalse();
            await Assert.That(child.IsOpen).IsTrue();
            await Assert.That(buffers.Length).IsEqualTo(attaches + TwoSubsurfaces);
            await Assert.That(buffers[attaches]).IsEqualTo(0U);
            await Assert.That(buffers[attaches + 1]).IsEqualTo(0U);
            await Assert.That(compositor.Count(child.SurfaceId, Commit)).IsEqualTo(commits + TwoSubsurfaces);
        }
    }

    /// <summary>A frame that is presented while the subsurface is hidden is not shown, and showing the subsurface presents it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AFrameWhileHiddenIsPresentedWhenTheSubsurfaceIsShown()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        child.SetSubsurfaceVisible(false);
        Synchronize(client);
        var attaches = compositor.Count(child.SurfaceId, Attach);
        var pixels = Marshal.AllocHGlobal(ChildWidth * ChildHeight * BytesPerPixel);
        try
        {
            var presented = child.Present(pixels, ChildWidth, ChildHeight);
            Synchronize(client);
            var whileHidden = compositor.Count(child.SurfaceId, Attach);
            child.SetSubsurfaceVisible(true);
            Synchronize(client);
            var buffers = compositor.FirstWords(child.SurfaceId, Attach);

            using (Assert.Multiple())
            {
                await Assert.That(presented).IsTrue();
                await Assert.That(whileHidden).IsEqualTo(attaches);
                await Assert.That(child.IsSubsurfaceVisible).IsTrue();
                await Assert.That(buffers.Length).IsEqualTo(attaches + 1);
                await Assert.That(buffers[attaches]).IsNotEqualTo(0U);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(pixels);
        }
    }

    /// <summary>A subsurface that was presented before it was hidden shows that frame again, without a new frame from the application.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShowingAHiddenSubsurfaceRestoresTheLastFrame()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        var pixels = Marshal.AllocHGlobal(ChildWidth * ChildHeight * BytesPerPixel);
        try
        {
            _ = child.Present(pixels, ChildWidth, ChildHeight);
            Synchronize(client);
            var attaches = compositor.Count(child.SurfaceId, Attach);

            child.SetSubsurfaceVisible(false);
            child.SetSubsurfaceVisible(true);
            Synchronize(client);
            var buffers = compositor.FirstWords(child.SurfaceId, Attach);

            using (Assert.Multiple())
            {
                await Assert.That(buffers.Length).IsEqualTo(attaches + TwoSubsurfaces);
                await Assert.That(buffers[attaches]).IsEqualTo(0U);
                await Assert.That(buffers[attaches + 1]).IsNotEqualTo(0U);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(pixels);
        }
    }

    /// <summary>Attaching a subsurface to another window destroys its subsurface and makes a new one for the new parent, at the same position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ASubsurfaceMovesToAnotherParent()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var first = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var second = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, first, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        Synchronize(client);
        var subcompositor = compositor.BoundId(SubcompositorName);
        var firstSubsurface = compositor.FirstWords(subcompositor, GetSubsurface)[0];

        var moved = child.Attach(second);
        var again = child.Attach(second);
        Synchronize(client);
        var created = compositor.FirstWords(subcompositor, GetSubsurface);
        var secondSubsurface = created[1];

        using (Assert.Multiple())
        {
            await Assert.That(moved).IsTrue();
            await Assert.That(again).IsTrue();
            await Assert.That(child.Parent).IsSameReferenceAs(second);
            await Assert.That(created.Length).IsEqualTo(TwoSubsurfaces);
            await Assert.That(compositor.Count(firstSubsurface, DestroySubsurface)).IsEqualTo(1);
            await Assert.That(compositor.SecondWords(subcompositor, GetSubsurface)).IsEquivalentTo([child.SurfaceId, child.SurfaceId]);
            await Assert.That(compositor.Count(secondSubsurface, SetDesync)).IsEqualTo(1);
            await Assert.That(compositor.FirstWords(secondSubsurface, SetPosition)).IsEquivalentTo([(uint)ChildX]);
            await Assert.That(compositor.SecondWords(secondSubsurface, SetPosition)).IsEquivalentTo([(uint)ChildY]);
            await Assert.That(child.IsSubsurface).IsTrue();
        }
    }

    /// <summary>A detached subsurface has no parent, stays open and can be attached again; a window cannot become a child of itself or of its own child.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ADetachedSubsurfaceCanBeAttachedAgain()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        using var grandchild = WaylandWindow.OpenSubsurface(client, child, new(1, 1, ChildWidth, ChildHeight))!;
        Synchronize(client);
        var selfAttached = child.Attach(child);
        var cycle = child.Attach(grandchild);

        grandchild.Detach();
        var detachedParent = grandchild.Parent;
        var detachedIsOpen = grandchild.IsOpen;
        var reattached = grandchild.Attach(parent);
        Synchronize(client);

        using (Assert.Multiple())
        {
            await Assert.That(selfAttached).IsFalse();
            await Assert.That(cycle).IsFalse();
            await Assert.That(detachedParent).IsNull();
            await Assert.That(detachedIsOpen).IsTrue();
            await Assert.That(reattached).IsTrue();
            await Assert.That(grandchild.Parent).IsSameReferenceAs(parent);
            await Assert.That(compositor.Count(compositor.BoundId(SubcompositorName), GetSubsurface)).IsEqualTo(TwoSubsurfaces + 1);
        }
    }

    /// <summary>While a subsurface holds the keyboard focus of its parent, the keys of the parent go to the subsurface; releasing the focus sends them back.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeysGoToTheSubsurfaceThatHoldsTheFocus()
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

        var focused = parent.SetKeyboardDelegate(child);
        parent.OnKey(KeyA, true, 0, 'a', '\0');
        var toChild = (child.Input.Count, parent.Input.Count);
        var childActiveBeforeActivation = child.IsActive;
        Activate(compositor, client);
        var childActive = child.IsActive;
        var hasFocus = parent.HasChildFocus(child.SurfaceId);

        _ = parent.SetKeyboardDelegate(null);
        parent.OnKey(KeyA, false, 0, 0, '\0');
        parent.OnKey(KeyA, true, 0, 'a', '\0');

        using (Assert.Multiple())
        {
            await Assert.That(focused).IsTrue();
            await Assert.That(toChild).IsEqualTo((KeyAndText, 0));
            await Assert.That(childActiveBeforeActivation).IsFalse();
            await Assert.That(childActive).IsTrue();
            await Assert.That(hasFocus).IsTrue();
            await Assert.That(parent.Input.Count).IsEqualTo(KeyAndText + 1);
            await Assert.That(child.Input.Count).IsEqualTo(KeyAndText);
            await Assert.That(child.IsActive).IsFalse();
            await Assert.That(parent.HasChildFocus(child.SurfaceId)).IsFalse();
        }
    }

    /// <summary>A disabled subsurface cannot take the focus, loses it when it is disabled, takes no input and is not given the focus when it is detached.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ADisabledSubsurfaceHoldsNoFocus()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var other = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        Synchronize(client);
        var focused = parent.SetKeyboardDelegate(child);

        child.SetSubsurfaceEnabled(false);
        var afterDisable = (parent.FocusedChildSurface, child.IsSubsurfaceEnabled, child.Input.IsSuppressed);
        var refused = parent.SetKeyboardDelegate(child);
        child.SetSubsurfaceEnabled(true);
        var accepted = parent.SetKeyboardDelegate(child);
        var foreign = other.SetKeyboardDelegate(child);
        child.Detach();

        using (Assert.Multiple())
        {
            await Assert.That(focused).IsTrue();
            await Assert.That(afterDisable).IsEqualTo((0U, false, true));
            await Assert.That(refused).IsFalse();
            await Assert.That(accepted).IsTrue();
            await Assert.That(child.Input.IsSuppressed).IsFalse();
            await Assert.That(foreign).IsFalse();
            await Assert.That(parent.FocusedChildSurface).IsEqualTo(0U);
        }
    }

    /// <summary>A popup that is anchored to a subsurface is a popup of the window that carries the subsurface, moved by the position of the subsurface.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task APopupOfASubsurfaceIsAnchoredInItsToplevel()
    {
        const int offsetX = 5;
        const int offsetY = 6;
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        Synchronize(client);
        var shell = compositor.BoundId(ScriptedOutputCompositor.ShellGlobal);
        var parentXdgSurface = compositor.FirstWords(shell, GetXdgSurface)[0];

        using var popup = WaylandWindow.OpenPopup(client, child, new(offsetX, offsetY, ChildWidth, ChildHeight));
        Synchronize(client);
        var popupXdgSurface = compositor.FirstWords(shell, GetXdgSurface)[1];
        var positioner = compositor.FirstWords(shell, CreatePositioner)[0];

        using (Assert.Multiple())
        {
            await Assert.That(compositor.SecondWords(popupXdgSurface, GetPopup)).IsEquivalentTo([parentXdgSurface]);
            await Assert.That(popup.Owner).IsSameReferenceAs(parent);
            await Assert.That(compositor.FirstWords(positioner, SetAnchorRect)).IsEquivalentTo([(uint)(ChildX + offsetX)]);
            await Assert.That(compositor.SecondWords(positioner, SetAnchorRect)).IsEquivalentTo([(uint)(ChildY + offsetY)]);
            await Assert.That(compositor.Count(positioner, SetOffset)).IsEqualTo(1);
            await Assert.That(child.PopupRoot).IsSameReferenceAs(parent);
            await Assert.That(parent.PopupRoot).IsSameReferenceAs(parent);
        }
    }

    /// <summary>A subsurface that is detached carries no popup, and a popup cannot be opened for it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ADetachedSubsurfaceCarriesNoPopup()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        child.Detach();

        await Assert.That(child.PopupRoot).IsNull();
        await Assert.That(() => WaylandWindow.OpenPopup(client, child, new(0, 0, ChildWidth, ChildHeight))).Throws<InvalidOperationException>();
    }

    /// <summary>A hosted child surface holds the focus of its window until it is disabled, detached or replaced by another child.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AHostedChildSurfaceFollowsTheFocusOfItsWindow()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var first = client.CreateChildSurface()!;
        using var second = client.CreateChildSurface()!;
        var unplaced = first.Focus();
        _ = first.Attach(parent);
        _ = second.Attach(parent);
        Synchronize(client);

        var focusedFirst = first.Focus();
        var beforeActivation = first.HasFocus;
        Activate(compositor, client);
        var active = first.HasFocus;
        var focusedSecond = second.Focus();
        var afterSwitch = (first.HasFocus, second.HasFocus);
        second.SetEnabled(false);
        var afterDisable = (second.HasFocus, second.IsEnabled, second.Focus());
        first.SetEnabled(true);
        _ = first.Focus();
        first.Detach();

        using (Assert.Multiple())
        {
            await Assert.That(unplaced).IsFalse();
            await Assert.That(focusedFirst).IsTrue();
            await Assert.That(beforeActivation).IsFalse();
            await Assert.That(active).IsTrue();
            await Assert.That(focusedSecond).IsTrue();
            await Assert.That(afterSwitch).IsEqualTo((false, true));
            await Assert.That(afterDisable).IsEqualTo((false, false, false));
            await Assert.That(first.HasFocus).IsFalse();
            await Assert.That(parent.FocusedChildSurface).IsEqualTo(0U);
        }
    }

    /// <summary>A buffer that a caller committed and that was shown when the subsurface was hidden is attached again when it is shown, without a new frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShowingAHiddenSubsurfaceAttachesTheCommittedBufferAgain()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        var buffer = client.Connection.Add<WlBuffer>(new(client.Connection));
        child.CommitFrame(buffer, child.PixelWidth, child.PixelHeight);
        Synchronize(client);
        var attaches = compositor.Count(child.SurfaceId, Attach);

        child.SetSubsurfaceVisible(false);
        child.SetSubsurfaceVisible(true);
        Synchronize(client);
        var buffers = compositor.FirstWords(child.SurfaceId, Attach);

        using (Assert.Multiple())
        {
            await Assert.That(buffers.Length).IsEqualTo(attaches + TwoSubsurfaces);
            await Assert.That(buffers[attaches]).IsEqualTo(0U);
            await Assert.That(buffers[attaches + 1]).IsEqualTo(buffer.Id);
        }
    }

    /// <summary>
    /// The buffers committed while the subsurface is hidden are kept, the newest one is attached when it is shown, and the release of a kept buffer reaches its owner only
    /// once a newer buffer replaced it.
    /// </summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TheNewestBufferCommittedWhileHiddenIsAttachedWhenShown()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        var releases = new int[TwoBuffers];
        var shown = client.Connection.Add<WlBuffer>(new(client.Connection));
        shown.Released = () => releases[0]++;
        var newer = client.Connection.Add<WlBuffer>(new(client.Connection));
        newer.Released = () => releases[1]++;
        child.CommitFrame(shown, child.PixelWidth, child.PixelHeight);
        Synchronize(client);

        child.SetSubsurfaceVisible(false);
        compositor.Send(shown.Id, 0);
        Synchronize(client);
        var heldWhileKept = releases[0];
        child.CommitFrame(newer, child.PixelWidth, child.PixelHeight);
        var releasedWhenReplaced = releases[0];
        Synchronize(client);
        var attaches = compositor.Count(child.SurfaceId, Attach);
        child.SetSubsurfaceVisible(true);
        Synchronize(client);
        var buffers = compositor.FirstWords(child.SurfaceId, Attach);

        using (Assert.Multiple())
        {
            await Assert.That(heldWhileKept).IsEqualTo(0);
            await Assert.That(releasedWhenReplaced).IsEqualTo(1);
            await Assert.That(releases[1]).IsEqualTo(0);
            await Assert.That(buffers.Length).IsEqualTo(attaches + 1);
            await Assert.That(buffers[attaches]).IsEqualTo(newer.Id);
        }
    }

    /// <summary>A kept buffer that its owner destroyed while the subsurface was hidden is not attached again, and a frame presented while hidden replaces a kept buffer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ADestroyedOrReplacedBufferIsNotAttachedWhenShown()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        var destroyed = client.Connection.Add<WlBuffer>(new(client.Connection));
        child.CommitFrame(destroyed, child.PixelWidth, child.PixelHeight);
        child.SetSubsurfaceVisible(false);
        destroyed.Destroy();
        Synchronize(client);
        var beforeShow = compositor.Count(child.SurfaceId, Attach);
        child.SetSubsurfaceVisible(true);
        Synchronize(client);
        var afterDestroyed = compositor.Count(child.SurfaceId, Attach);

        var replaced = client.Connection.Add<WlBuffer>(new(client.Connection));
        var released = 0;
        replaced.Released = () => released++;
        child.CommitFrame(replaced, child.PixelWidth, child.PixelHeight);
        child.SetSubsurfaceVisible(false);
        var pixels = Marshal.AllocHGlobal(ChildWidth * ChildHeight * BytesPerPixel);
        try
        {
            _ = child.Present(pixels, ChildWidth, ChildHeight);
            var releasedByFrame = released;
            Synchronize(client);
            var attaches = compositor.Count(child.SurfaceId, Attach);
            child.SetSubsurfaceVisible(true);
            Synchronize(client);
            var buffers = compositor.FirstWords(child.SurfaceId, Attach);

            using (Assert.Multiple())
            {
                await Assert.That(afterDestroyed).IsEqualTo(beforeShow);
                await Assert.That(releasedByFrame).IsEqualTo(0);
                await Assert.That(buffers.Length).IsEqualTo(attaches + 1);
                await Assert.That(buffers[attaches]).IsNotEqualTo(0U);
                await Assert.That(buffers[attaches]).IsNotEqualTo(replaced.Id);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(pixels);
        }
    }

    /// <summary>The key filter of the seat is told when a subsurface takes the keyboard focus of its parent and when the parent takes it back.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TheKeyFilterFollowsTheSubsurfaceThatHoldsTheFocus()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(SubcompositorGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var parent = WaylandWindow.Open(client, Title, ParentSize, ParentSize);
        using var child = WaylandWindow.OpenSubsurface(client, parent, new(ChildX, ChildY, ChildWidth, ChildHeight))!;
        var filter = new RedirectRecorder();
        client.KeyFilter = filter;

        _ = parent.SetKeyboardDelegate(child);
        var delegated = parent.KeyboardDelegateSurface;
        _ = parent.SetKeyboardDelegate(null);

        using (Assert.Multiple())
        {
            await Assert.That(delegated).IsEqualTo(child.SurfaceId);
            await Assert.That(parent.KeyboardDelegateSurface).IsEqualTo(0U);
            await Assert.That(filter.Redirects).IsEquivalentTo([(parent.SurfaceId, child.SurfaceId), (parent.SurfaceId, 0U)]);
        }
    }

    /// <summary>Warmed cycles of a committed buffer, hiding and showing the subsurface allocate nothing on the calling thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WarmedHideAndShowOfACommittedBufferAllocatesNothing()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        const int Cycles = 64;
        using var adapter = new SubsurfaceFrameBenchmarkAdapter();
        await Assert.That(adapter.MeasureCycleAllocations(Cycles)).IsEqualTo(0L);
    }

    /// <summary>Makes the first window of the compositor active.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="client">The client.</param>
    private static void Activate(ScriptedOutputCompositor compositor, WaylandClient client)
    {
        const uint arrayBytes = 4;
        const uint serial = 2;
        var xdgSurface = compositor.FirstWords(compositor.BoundId(ScriptedOutputCompositor.ShellGlobal), GetXdgSurface)[0];
        var toplevel = compositor.FirstWords(xdgSurface, GetToplevel)[0];
        compositor.Send(toplevel, 0, 0, 0, arrayBytes, ActivatedState);
        compositor.Send(xdgSurface, 0, serial);
        Synchronize(client);
    }

    /// <summary>Completes the requests the client has made.</summary>
    /// <param name="client">The client.</param>
    private static void Synchronize(WaylandClient client)
    {
        client.Connection.Roundtrip();
        client.Connection.Roundtrip();
    }

    /// <summary>Records the keyboard redirects that a key filter is told about and takes no key.</summary>
    private sealed class RedirectRecorder : IWaylandKeyFilter
    {
        /// <summary>Gets the redirects in order.</summary>
        internal List<(uint Surface, uint Target)> Redirects { get; } = [];

        /// <inheritdoc />
        public bool TryFilter(WaylandWindow window, in WaylandKeyEvent key) => false;

        /// <inheritdoc />
        public void OnKeyboardFocus(uint surface)
        {
            // The redirects are what these tests check.
        }

        /// <inheritdoc />
        public void OnKeyboardRedirect(uint surface, uint target) => Redirects.Add((surface, target));
    }
}
