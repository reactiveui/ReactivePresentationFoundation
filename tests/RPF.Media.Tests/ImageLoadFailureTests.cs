// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks that decode failures are mapped to the exceptions that WPF throws for the Windows Imaging Component codes.</summary>
[NotInParallel]
public sealed class ImageLoadFailureTests
{
    /// <summary>The number of frames of the test host.</summary>
    private const int Frames = 1;

    /// <summary>WINCODEC_ERR_COMPONENTNOTFOUND is a NotSupportedException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComponentNotFoundIsNotSupported() =>
        await Assert.That(ImagingFailures.FromHResult(ImagingFailures.ComponentNotFound)).IsTypeOf<NotSupportedException>();

    /// <summary>The unknown format, bad image, missing frame and bad stream codes are FileFormatExceptions.</summary>
    /// <param name="code">The code.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x88982F07U)]
    [Arguments(0x88982F60U)]
    [Arguments(0x88982F62U)]
    [Arguments(0x88982F70U)]
    public async Task DamagedDataCodesAreFileFormatExceptions(uint code) =>
        await Assert.That(ImagingFailures.FromHResult(unchecked((int)code))).IsTypeOf<FileFormatException>();

    /// <summary>The state and range codes map to their argument and state exceptions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StateAndRangeCodesMapToArgumentAndStateExceptions()
    {
        await Assert.That(ImagingFailures.FromHResult(ImagingFailures.WrongState)).IsTypeOf<InvalidOperationException>();
        await Assert.That(ImagingFailures.FromHResult(ImagingFailures.ValueOutOfRange)).IsTypeOf<ArgumentException>();
        await Assert.That(ImagingFailures.FromHResult(ImagingFailures.UnsupportedPixelFormat)).IsTypeOf<NotSupportedException>();
    }

    /// <summary>A code that is not a Windows Imaging Component code is recognized as such.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyWicCodesAreRecognized()
    {
        await Assert.That(ImagingFailures.IsWicCode(ImagingFailures.BadImage)).IsTrue();
        await Assert.That(ImagingFailures.IsWicCode(ImagingFailures.InvalidArgument)).IsFalse();
    }

    /// <summary>A failure of an unknown container is a NotSupportedException and a failure of a known container is a FileFormatException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecodeFailuresFollowTheContainer()
    {
        var unknown = ImagingFailures.FromDecodeFailure(new FormatException(), BitmapContainerFormat.Unknown);
        var known = ImagingFailures.FromDecodeFailure(new InvalidDataException(), BitmapContainerFormat.Png);
        var kept = ImagingFailures.FromDecodeFailure(new TimeoutException(), BitmapContainerFormat.Png);

        await Assert.That(unknown).IsTypeOf<NotSupportedException>();
        await Assert.That(known).IsTypeOf<FileFormatException>();
        await Assert.That(kept).IsTypeOf<TimeoutException>();
    }

    /// <summary>A host failure that carries a WIC HRESULT is mapped by its code.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostFailureWithAWicCodeIsMapped()
    {
        var failure = new HostFailure(ImagingFailures.BadStreamData);
        await Assert.That(ImagingFailures.FromDecodeFailure(failure, BitmapContainerFormat.Jpeg)).IsTypeOf<FileFormatException>();
    }

    /// <summary>Empty data has no codec, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyDataIsNotSupported()
    {
        Exception? caught = null;
        BitmapMetadataTestImages.WithHost(Frames, () =>
        {
            try
            {
                _ = BitmapDecoder.Create(new MemoryStream(), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
            }
            catch (NotSupportedException exception)
            {
                caught = exception;
            }
        });

        await Assert.That(caught).IsTypeOf<NotSupportedException>();
    }

    /// <summary>The built-in JPEG codec reports the extensions of WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegCodecInfoListsTheExifExtension()
    {
        string? extensions = null;
        BitmapMetadataTestImages.WithDecoder(BitmapMetadataTestImages.Jpeg(BitmapMetadataTestImages.JfifSegment()), Frames, decoder => extensions = decoder.CodecInfo.FileExtensions);

        await Assert.That(extensions).IsEqualTo(".jpeg,.jpe,.jpg,.jfif,.exif");
    }

    /// <summary>A failure of the host that carries an HRESULT.</summary>
    private sealed class HostFailure : Exception
    {
        /// <summary>Initializes a new instance of the <see cref="HostFailure"/> class.</summary>
        internal HostFailure()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="HostFailure"/> class.</summary>
        /// <param name="message">The message.</param>
        internal HostFailure(string message)
            : base(message)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="HostFailure"/> class.</summary>
        /// <param name="message">The message.</param>
        /// <param name="inner">The inner exception.</param>
        internal HostFailure(string message, Exception inner)
            : base(message, inner)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="HostFailure"/> class.</summary>
        /// <param name="hresult">The HRESULT of the failure.</param>
        internal HostFailure(int hresult)
            : base("host") => HResult = hresult;
    }
}
