// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform.Tests;

/// <summary>Verifies the colour that the frame of a window is cleared to: transparent where a backdrop shows, the window colour otherwise, with the window background on top.</summary>
[NotInParallel]
public sealed class WindowCompositionBackgroundTests
{
    /// <summary>The offset of the blue byte in a pixel of blue, green, red and alpha bytes.</summary>
    private const int BlueOffset = 0;

    /// <summary>The offset of the green byte in a pixel of blue, green, red and alpha bytes.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red byte in a pixel of blue, green, red and alpha bytes.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha byte in a pixel of blue, green, red and alpha bytes.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The opaque alpha.</summary>
    private const byte Opaque = 255;

    /// <summary>A window that shows a backdrop and has a transparent background presents pixels that are fully transparent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransparentBackgroundShowsTheBackdrop()
    {
        var frame = Present(new() { Background = Brushes.Transparent }, showsBehind: true);

        using (Assert.Multiple())
        {
            await Assert.That(frame[AlphaOffset]).IsEqualTo((byte)0);
            await Assert.That(frame[RedOffset]).IsEqualTo((byte)0);
            await Assert.That(frame[GreenOffset]).IsEqualTo((byte)0);
            await Assert.That(frame[BlueOffset]).IsEqualTo((byte)0);
        }
    }

    /// <summary>A window without a backdrop gets the window colour behind a transparent background, as WPF restores it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutBackdropTheWindowColourShows()
    {
        var frame = Present(new() { Background = Brushes.Transparent }, showsBehind: false);
        var expected = SystemColors.WindowColor;

        using (Assert.Multiple())
        {
            await Assert.That(frame[AlphaOffset]).IsEqualTo(Opaque);
            await Assert.That(frame[RedOffset]).IsEqualTo(expected.R);
            await Assert.That(frame[GreenOffset]).IsEqualTo(expected.G);
            await Assert.That(frame[BlueOffset]).IsEqualTo(expected.B);
        }
    }

    /// <summary>An opaque window background still paints over the backdrop, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpaqueBackgroundHidesTheBackdrop()
    {
        var frame = Present(new() { Background = Brushes.Blue }, showsBehind: true);

        using (Assert.Multiple())
        {
            await Assert.That(frame[AlphaOffset]).IsEqualTo(Opaque);
            await Assert.That(frame[BlueOffset]).IsEqualTo(Opaque);
            await Assert.That(frame[RedOffset]).IsEqualTo((byte)0);
        }
    }

    /// <summary>Shows a window over a fake backend and returns the first pixel of the last presented frame.</summary>
    /// <param name="window">The window.</param>
    /// <param name="showsBehind">Whether the fake native window shows what is behind it.</param>
    /// <returns>The bytes of the frame.</returns>
    private static byte[] Present(Window window, bool showsBehind)
    {
        var backend = new PlacementWindowBackend { ShowsBehindResult = showsBehind };
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new Factory(backend);
        try
        {
            window.WindowStyle = WindowStyle.None;
            window.Show();
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }

        return backend.LastFrame!;
    }

    /// <summary>Creates the window host over the backend.</summary>
    /// <param name="backend">The backend.</param>
    private sealed class Factory(PlacementWindowBackend backend) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => new PlatformWpfWindow(window, backend);
    }
}
