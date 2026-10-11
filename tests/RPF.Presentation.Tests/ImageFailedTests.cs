// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a bitmap that cannot be decoded or downloaded is reported through <c>BitmapSource.DecodeFailed</c> and <c>Image.ImageFailed</c>.</summary>
[NotInParallel]
public sealed class ImageFailedTests
{
    /// <summary>The longest time in seconds a test waits for a download to fail.</summary>
    private const int WaitSeconds = 10;

    /// <summary>The dots per inch of the test bitmap.</summary>
    private const double BitmapDpi = 96;

    /// <summary>The bytes of a row of the test bitmap.</summary>
    private const int Stride = 4;

    /// <summary>The size of the box the test image is measured in.</summary>
    private const double Box = 100;

    /// <summary>The signature of a PNG file, which the data of the tests starts with.</summary>
    private static readonly byte[] PngSignature = Convert.FromHexString("89504E470D0A1A0A00000000");

    /// <summary>The field of the image services that holds the decoder.</summary>
    private static readonly FieldInfo DecoderField = typeof(ImageServices).GetField("_decoder", BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("The decoder field is missing.");

    /// <summary>Verifies damaged data of a known format gives an empty image and a <c>DecodeFailed</c> event rather than an exception.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DamagedImageRaisesDecodeFailed()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var previous = GetDecoder();
            SetDecoder(new FailingDecoder());
            try
            {
                var image = new BitmapImage();
                Exception? failure = null;
                var count = 0;
                image.DecodeFailed += (_, e) =>
                {
                    count++;
                    failure = e.ErrorException;
                };
                image.BeginInit();
                image.StreamSource = new MemoryStream(PngSignature);
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.EndInit();
                return (count, failure, image.PixelWidth);
            }
            finally
            {
                SetDecoder(previous);
            }
        });

        await Assert.That(result.count).IsEqualTo(1);
        await Assert.That(result.failure).IsTypeOf<InvalidDataException>();
        await Assert.That(result.PixelWidth).IsEqualTo(1);
    }

    /// <summary>Verifies data that no known format holds is not recovered from: EndInit throws the exception of an unknown component, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownDataStillThrows()
    {
        var thrown = await PopupTests.OnUiThread(static _ =>
        {
            var previous = GetDecoder();
            SetDecoder(new FailingDecoder());
            try
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.StreamSource = new MemoryStream("junk"u8.ToArray());
                try
                {
                    image.EndInit();
                    return false;
                }
                catch (NotSupportedException)
                {
                    return true;
                }
            }
            finally
            {
                SetDecoder(previous);
            }
        });

        await Assert.That(thrown).IsTrue();
    }

    /// <summary>Verifies a frozen bitmap, whose events cannot be subscribed to, is accepted as the source of an image.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenSourceIsAccepted()
    {
        var kept = await PopupTests.OnUiThread(static _ =>
        {
            var bitmap = BitmapSource.Create(1, 1, BitmapDpi, BitmapDpi, PixelFormats.Pbgra32, null, new byte[Stride], Stride);
            bitmap.Freeze();
            var image = new Image { Source = bitmap };
            image.Source = null;
            image.Source = bitmap;
            return ReferenceEquals(image.Source, bitmap);
        });

        await Assert.That(kept).IsTrue();
    }

    /// <summary>Verifies an image whose source cannot be decoded raises <c>ImageFailed</c> once and drops the source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageRaisesImageFailedWhenTheSourceCannotBeDecoded()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var previous = GetDecoder();
            SetDecoder(new FailingDecoder());
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.StreamSource = new MemoryStream(PngSignature);
                bitmap.CreateOptions = BitmapCreateOptions.DelayCreation;
                bitmap.EndInit();
                var image = new Image { Source = bitmap };
                var raised = new List<Exception>();
                image.ImageFailed += (_, e) => raised.Add(e.ErrorException);
                image.Measure(new(Box, Box));
                return (raised.Count, raised.Count > 0 ? raised[0] : null, image.Source);
            }
            finally
            {
                SetDecoder(previous);
            }
        });

        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Item2).IsTypeOf<InvalidDataException>();
        await Assert.That(result.Source).IsNull();
    }

    /// <summary>Verifies an image whose source cannot be downloaded raises <c>ImageFailed</c>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageRaisesImageFailedWhenTheDownloadFails()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new("http://127.0.0.1:9/missing.png");
            bitmap.EndInit();
            var image = new Image { Source = bitmap };
            var raised = new List<Exception>();
            var frame = new DispatcherFrame();
            image.ImageFailed += (_, e) =>
            {
                raised.Add(e.ErrorException);
                frame.Continue = false;
            };
            var timeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(WaitSeconds) };
            timeout.Tick += (_, _) => frame.Continue = false;
            timeout.Start();
            Dispatcher.PushFrame(frame);
            timeout.Stop();
            return (raised.Count, image.Source);
        });

        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Source).IsNull();
    }

    /// <summary>Gets the decoder of the host.</summary>
    /// <returns>The decoder, or null when there is none, which the public property does not allow.</returns>
    private static IImageDecoder? GetDecoder() => (IImageDecoder?)DecoderField.GetValue(null);

    /// <summary>Replaces the decoder of the host, also by none, which the public property does not allow.</summary>
    /// <param name="decoder">The new decoder, or null for none.</param>
    private static void SetDecoder(IImageDecoder? decoder) => DecoderField.SetValue(null, decoder);

    /// <summary>A decoder that rejects everything it is given.</summary>
    private sealed class FailingDecoder : IImageDecoder
    {
        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => throw new InvalidDataException("The data cannot be decoded.");
    }
}
