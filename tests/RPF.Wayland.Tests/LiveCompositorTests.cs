// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace RPF.Wayland.Tests;

/// <summary>Runs the client against the session's real compositor; skipped when none is running.</summary>
public class LiveCompositorTests
{
    /// <summary>The xdg shell version introducing popup reposition requests.</summary>
    private const uint PopupRepositionVersion = 3;

    /// <summary>The milliseconds the window stays on screen so the compositor maps it.</summary>
    private const int DisplayMilliseconds = 300;

    /// <summary>The window width in surface units.</summary>
    private const int WindowWidth = 320;

    /// <summary>The window height in surface units.</summary>
    private const int WindowHeight = 200;

    /// <summary>The popup's offset from the owner's top-left corner.</summary>
    private const int PopupOffset = 20;

    /// <summary>The popup's width and height.</summary>
    private const int PopupSize = 100;

    /// <summary>The largest value of one colour channel.</summary>
    private const int ChannelMax = 255;

    /// <summary>The fixed blue channel of the test gradient.</summary>
    private const uint BlueChannel = 0x80;

    /// <summary>The bit position of the red channel in a 0x00RRGGBB pixel.</summary>
    private const int RedShift = 16;

    /// <summary>The bit position of the green channel in a 0x00RRGGBB pixel.</summary>
    private const int GreenShift = 8;

    /// <summary>The milliseconds between pumps while the window is shown.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The maximum wait for a compositor state transition.</summary>
    private const int StateWaitMilliseconds = 5000;

    /// <summary>The Linux key code of the A key (KEY_A).</summary>
    private const uint LetterAKey = 30;

    /// <summary>The wl_shm format code for 32-bit RGB.</summary>
    private const uint Xrgb8888 = 1;

    /// <summary>Connecting binds the globals a window needs.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ConnectingBindsTheRequiredGlobals()
    {
        SkipWithoutCompositor();

        using var client = WaylandClient.Connect();

        await Assert.That(client.Compositor.Id).IsGreaterThan(0U);
        await Assert.That(client.Shm.Formats.Contains(Xrgb8888)).IsTrue();
        await Assert.That(client.OutputScale).IsGreaterThanOrEqualTo(1);
    }

    /// <summary>The compositor's keymap loads through libxkbcommon and the A key produces a letter.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task KeymapProducesTextForLetterKeys()
    {
        SkipWithoutCompositor();

        using var client = WaylandClient.Connect();
        if (!client.CanProduceText)
        {
            Skip.Test("The session offers no keyboard or libxkbcommon is missing.");
        }

        var scalar = client.TextFor(LetterAKey);

        await Assert.That(scalar).IsGreaterThan(0U);
        await Assert.That(char.IsLetter((char)scalar)).IsTrue();
    }

    /// <summary>A window is configured by the compositor and accepts a presented frame.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task WindowOpensAndPresentsAFrame()
    {
        SkipWithoutCompositor();

        using var client = WaylandClient.Connect();
        using var window = WaylandWindow.Open(client, "RPF Wayland test"u8, WindowWidth, WindowHeight);
        var width = window.Width * window.Scale;
        var height = window.Height * window.Scale;
        var pixels = Gradient(width, height);

        var presented = Present(window, pixels, width, height);

        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < DisplayMilliseconds)
        {
            window.Update();
            await Task.Delay(PumpIntervalMilliseconds);
        }

        await Assert.That(presented).IsTrue();
        await Assert.That(window.IsOpen).IsTrue();
        await Assert.That(window.Width).IsGreaterThan(0);
    }

    /// <summary>A mapped toplevel can maximize, restore and present a frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowMaximizesAndRestoresNormalSize()
    {
        SkipWithoutCompositor();

        using var client = WaylandClient.Connect();
        using var window = WaylandWindow.Open(client, "RPF restore test"u8, WindowWidth, WindowHeight);
        var originalWidth = window.Width;
        var originalHeight = window.Height;
        var width = window.PixelWidth;
        var height = window.PixelHeight;
        var presented = Present(window, Gradient(width, height), width, height);
        await Assert.That(presented).IsTrue();

        window.SetMaximized(true);
        var maximized = await WaitForMaximized(window, true);
        await Assert.That(maximized).IsTrue();
        width = window.PixelWidth;
        height = window.PixelHeight;
        presented = Present(window, Gradient(width, height), width, height);
        await Assert.That(presented).IsTrue();
        window.SetMaximized(false);
        var restored = await WaitForMaximized(window, false);
        await Assert.That(restored).IsTrue();
        await Assert.That(window.Width).IsGreaterThan(0);
        await Assert.That(window.Height).IsGreaterThan(0);
        if (Environment.GetEnvironmentVariable("RPF_EXPECT_RESTORED_SIZE") == "1")
        {
            await Assert.That(window.Width).IsEqualTo(originalWidth);
            await Assert.That(window.Height).IsEqualTo(originalHeight);
        }

        width = window.PixelWidth;
        height = window.PixelHeight;
        presented = Present(window, Gradient(width, height), width, height);
        await Assert.That(presented).IsTrue();
        window.Update();
    }

    /// <summary>A popup anchored to a window is placed by the compositor and accepts a frame.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PopupIsPlacedAndPresentsAFrame()
    {
        SkipWithoutCompositor();

        using var client = WaylandClient.Connect();
        using var owner = WaylandWindow.Open(client, "RPF popup owner"u8, WindowWidth, WindowHeight);
        var ownerWidth = owner.PixelWidth;
        var ownerHeight = owner.PixelHeight;
        var ownerPresented = Present(owner, Gradient(ownerWidth, ownerHeight), ownerWidth, ownerHeight);
        await Assert.That(ownerPresented).IsTrue();
        owner.Update();
        PopupBounds bounds = new(PopupOffset, PopupOffset, PopupSize, PopupSize);
        using var popup = WaylandWindow.OpenPopup(client, owner, bounds);
        var width = popup.Width * popup.Scale;
        var height = popup.Height * popup.Scale;

        var presented = Present(popup, Gradient(width, height), width, height);
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < DisplayMilliseconds)
        {
            owner.Update();
            popup.Update();
            await Task.Delay(PumpIntervalMilliseconds);
        }

        await Assert.That(presented).IsTrue();
        await Assert.That(popup.IsOpen).IsTrue();
        await Assert.That(popup.Width).IsGreaterThan(0);
    }

    /// <summary>An unchanged popup placement succeeds even when the compositor cannot reposition.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PopupAcceptsRepeatedPlacementOnOlderCompositors()
    {
        SkipWithoutCompositor();

        using var client = WaylandClient.Connect();
        using var owner = WaylandWindow.Open(client, "RPF popup owner"u8, WindowWidth, WindowHeight);
        var ownerWidth = owner.PixelWidth;
        var ownerHeight = owner.PixelHeight;
        var ownerPresented = Present(owner, Gradient(ownerWidth, ownerHeight), ownerWidth, ownerHeight);
        await Assert.That(ownerPresented).IsTrue();
        owner.Update();
        PopupBounds bounds = new(PopupOffset, PopupOffset, PopupSize, PopupSize);
        using var popup = WaylandWindow.OpenPopup(client, owner, bounds);
        var unchanged = popup.Reposition(bounds);
        var moved = popup.Reposition(bounds with { X = bounds.X + 1 });
        var repeated = popup.Reposition(moved ? bounds with { X = bounds.X + 1 } : bounds);

        await Assert.That(unchanged).IsTrue();
        await Assert.That(moved).IsEqualTo(client.BoundVersion("xdg_wm_base") >= PopupRepositionVersion);
        await Assert.That(repeated).IsTrue();
    }

    /// <summary>Pumps the window until the compositor confirms a state or the wait expires.</summary>
    /// <param name="window">The window to pump.</param>
    /// <param name="maximized">The expected maximized state.</param>
    /// <returns>Whether the expected state was observed.</returns>
    private static async Task<bool> WaitForMaximized(WaylandWindow window, bool maximized)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < StateWaitMilliseconds)
        {
            window.Update();
            if (window.IsMaximized == maximized)
            {
                return true;
            }

            await Task.Delay(PumpIntervalMilliseconds);
        }

        return false;
    }

    /// <summary>Builds a red-green gradient in 0x00RRGGBB pixels.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The pixels.</returns>
    private static uint[] Gradient(int width, int height)
    {
        var pixels = new uint[width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var red = (uint)(x * ChannelMax / width);
                var green = (uint)(y * ChannelMax / height);
                pixels[(y * width) + x] = (red << RedShift) | (green << GreenShift) | BlueChannel;
            }
        }

        return pixels;
    }

    /// <summary>Presents pixels to a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="pixels">The pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>Whether the frame was committed.</returns>
    private static unsafe bool Present(WaylandWindow window, uint[] pixels, int width, int height)
    {
        fixed (uint* first = pixels)
        {
            return window.Present((nint)first, width, height);
        }
    }

    /// <summary>Skips the test when no Wayland session is available.</summary>
    private static void SkipWithoutCompositor()
    {
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")))
        {
            return;
        }

        Skip.Test("No Wayland compositor is running in this session.");
    }
}
