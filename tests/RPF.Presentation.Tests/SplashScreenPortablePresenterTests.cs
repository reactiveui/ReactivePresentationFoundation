// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks that <see cref="SplashScreen"/> shows its image in a window of the portable runtime once the presentation runtime is
/// reached, as the platform bootstrap does before any application exists. The image is the <c>splash.png</c> entry of the generated
/// resource set of this test assembly (Fixtures/DocumentSourceResources.g.resources).
/// </summary>
[NotInParallel]
public sealed class SplashScreenPortablePresenterTests
{
    /// <summary>The name of the image resource as the developer writes it.</summary>
    private const string ResourceName = "Splash.png";

    /// <summary>Showing the splash screen opens one window, which stays above others only when asked, and closing it releases the window.</summary>
    /// <param name="topMost">Whether the splash screen stays above other windows.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShowOpensOneWindowAndCloseReleasesIt(bool topMost)
    {
        var result = await WithDecoder(() => PopupTests.OnUiThread(factory =>
        {
            var splash = new SplashScreen(typeof(SplashScreenPortablePresenterTests).Assembly, ResourceName);
            splash.Show(autoClose: false, topMost);
            var opened = factory.Hosts.Count == 1 && factory.Hosts[0].IsOpen;
            var topmost = factory.Hosts[0].Topmost;
            splash.Close(TimeSpan.Zero);
            return (opened, topmost, released: factory.Hosts[0].Disposed);
        }));

        await Assert.That(result.opened).IsTrue();
        await Assert.That(result.topmost).IsEqualTo(topMost);
        await Assert.That(result.released).IsTrue();
    }

    /// <summary>Showing the splash screen twice leaves the one window in place.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShowingTwiceKeepsOneWindow()
    {
        var count = await WithDecoder(static () => PopupTests.OnUiThread(static factory =>
        {
            var splash = new SplashScreen(typeof(SplashScreenPortablePresenterTests).Assembly, ResourceName);
            splash.Show(autoClose: false);
            splash.Show(autoClose: false);
            var windows = factory.Hosts.Count;
            splash.Close(TimeSpan.Zero);
            return windows;
        }));

        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>Runs a scenario with a decoder that turns any bytes into a small image, and restores the earlier decoder.</summary>
    /// <typeparam name="T">The type of the value that the scenario produces.</typeparam>
    /// <param name="scenario">The scenario.</param>
    /// <returns>The scenario result.</returns>
    private static async Task<T> WithDecoder<T>(Func<Task<T>> scenario)
    {
        IImageDecoder? previous = null;
        try
        {
            previous = ImageServices.Decoder;
        }
        catch (InvalidOperationException)
        {
            // No decoder was registered, so none is restored.
        }

        ImageServices.Decoder = new FixedImageDecoder();
        try
        {
            return await scenario();
        }
        finally
        {
            if (previous is not null)
            {
                ImageServices.Decoder = previous;
            }
        }
    }

    /// <summary>Decodes every input to the same opaque image.</summary>
    private sealed class FixedImageDecoder : IImageDecoder
    {
        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => new FixedBitmap();
    }

    /// <summary>A bitmap of a few pixels whose encoded form is never read.</summary>
    private sealed class FixedBitmap : BitmapSource
    {
        /// <summary>The width of the bitmap in pixels.</summary>
        private const int PixelsAcross = 4;

        /// <summary>The height of the bitmap in pixels.</summary>
        private const int PixelsDown = 2;

        /// <summary>Initializes a new instance of the <see cref="FixedBitmap"/> class.</summary>
        public FixedBitmap()
            : base([1], PixelsAcross, PixelsDown)
        {
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FixedBitmap();
    }
}
