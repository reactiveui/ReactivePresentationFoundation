// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Protocol;

namespace RPF.Wayland.Tests;

/// <summary>Checks the KDE blur protocol: the requests that blur what is behind a window, and that a compositor without it leaves the window as it is.</summary>
public sealed class KwinBlurTests
{
    /// <summary>The registry name of the blur manager.</summary>
    private const uint BlurManager = 20;

    /// <summary>The opcode of org_kde_kwin_blur_manager.create.</summary>
    private const int CreateRequest = 0;

    /// <summary>The opcode of org_kde_kwin_blur_manager.unset.</summary>
    private const int UnsetRequest = 1;

    /// <summary>The opcode of org_kde_kwin_blur.commit.</summary>
    private const int CommitRequest = 0;

    /// <summary>The opcode of org_kde_kwin_blur.release.</summary>
    private const int ReleaseRequest = 2;

    /// <summary>The window size of the checks.</summary>
    private const int WindowSize = 200;

    /// <summary>Gets the blur manager global.</summary>
    private static (uint Name, string Interface, uint Version) BlurGlobal => (BlurManager, KwinBlurManager.InterfaceName, 1);

    /// <summary>Blurring a window creates the blur object of its surface and commits it, and the frames get an alpha channel.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlurCreatesAndCommitsTheBlurOfTheSurface()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(BlurGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "blur"u8, WindowSize, WindowSize);
        var alphaBefore = window.UsesAlpha;

        var accepted = window.SetBlur(enabled: true);
        client.Connection.Roundtrip();
        var manager = compositor.BoundId(BlurManager);
        var blur = compositor.FirstWords(manager, CreateRequest);

        using (Assert.Multiple())
        {
            await Assert.That(client.SupportsBlur).IsTrue();
            await Assert.That(accepted).IsTrue();
            await Assert.That(window.HasBlur).IsTrue();
            await Assert.That(alphaBefore).IsFalse();
            await Assert.That(window.UsesAlpha).IsTrue();
            await Assert.That(blur.Length).IsEqualTo(1);
            await Assert.That(compositor.SecondWords(manager, CreateRequest)[0]).IsEqualTo(window.SurfaceId);
            await Assert.That(compositor.Count(blur[0], CommitRequest)).IsEqualTo(1);
        }
    }

    /// <summary>Turning the blur off unsets it on the surface, releases the blur object and takes the alpha channel away again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnblurUnsetsAndReleases()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(BlurGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "unblur"u8, WindowSize, WindowSize);
        _ = window.SetBlur(enabled: true);
        client.Connection.Roundtrip();
        var manager = compositor.BoundId(BlurManager);
        var blur = compositor.FirstWords(manager, CreateRequest)[0];

        var accepted = window.SetBlur(enabled: false);
        client.Connection.Roundtrip();

        using (Assert.Multiple())
        {
            await Assert.That(accepted).IsTrue();
            await Assert.That(window.HasBlur).IsFalse();
            await Assert.That(window.UsesAlpha).IsFalse();
            await Assert.That(compositor.FirstWords(manager, UnsetRequest)[0]).IsEqualTo(window.SurfaceId);
            await Assert.That(compositor.Count(blur, ReleaseRequest)).IsEqualTo(1);
        }
    }

    /// <summary>Blurring twice creates one blur object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlurringTwiceCreatesOneObject()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor(BlurGlobal);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "twice"u8, WindowSize, WindowSize);

        _ = window.SetBlur(enabled: true);
        var second = window.SetBlur(enabled: true);
        client.Connection.Roundtrip();

        await Assert.That(second).IsTrue();
        await Assert.That(compositor.Count(compositor.BoundId(BlurManager), CreateRequest)).IsEqualTo(1);
    }

    /// <summary>A compositor without the protocol cannot blur, and the window stays as it was.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutTheProtocolNothingChanges()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedOutputCompositor();
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "plain"u8, WindowSize, WindowSize);

        var accepted = window.SetBlur(enabled: true);

        using (Assert.Multiple())
        {
            await Assert.That(client.SupportsBlur).IsFalse();
            await Assert.That(accepted).IsFalse();
            await Assert.That(window.HasBlur).IsFalse();
            await Assert.That(window.UsesAlpha).IsFalse();
        }
    }
}
