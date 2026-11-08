// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks the optional unconverted first-frame pixel decoding capability.</summary>
public sealed class UnmanagedColorImageDecoderTests
{
    /// <summary>The width of the test images.</summary>
    private const int TestWidth = 2;

    /// <summary>The PNG quality used for the fixtures.</summary>
    private const int PngQuality = 100;

    /// <summary>Decoding ignores conflicting embedded profiles and preserves straight-alpha BGRA bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddedProfilesDoNotChangePixels()
    {
        byte[] expected = [17, 83, 201, 127, 221, 41, 7, 255];
        using var srgb = SKColorSpace.CreateSrgb();
        using var linear = SKColorSpace.CreateSrgbLinear();
        var taggedSrgb = CreatePng(expected, srgb);
        var taggedLinear = CreatePng(expected, linear);
        var decoder = new SkiaImageDecoder();
        await Assert.That(System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(taggedSrgb, taggedLinear)).IsFalse();
        var first = decoder.DecodeBgra32(taggedSrgb, out var width, out var height);
        var second = decoder.DecodeBgra32(taggedLinear, out _, out _);
        await Assert.That(width).IsEqualTo(TestWidth);
        await Assert.That(height).IsEqualTo(1);
        await Assert.That(first.SequenceEqual(expected)).IsTrue();
        await Assert.That(second.SequenceEqual(expected)).IsTrue();
        first[0] = 0;
        await Assert.That(second[0]).IsEqualTo(expected[0]);
        await Assert.That(decoder.DecodeBgra32(taggedSrgb, out _, out _)[0]).IsEqualTo(expected[0]);
    }

    /// <summary>Rejects oversized input and dimensions before pixel allocation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OversizedImagesAreRejected()
    {
        const int TooManyBytes = (32 * 1024 * 1024) + 1;
        const int WidthOffset = 18;
        const int TooWide = 32_769;
        const string Bmp = "Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=";
        var decoder = new SkiaImageDecoder();
        var oversizedHeader = Convert.FromBase64String(Bmp);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(oversizedHeader.AsSpan(WidthOffset), TooWide);
        await Assert.That(() => decoder.DecodeBgra32(new byte[TooManyBytes], out _, out _)).Throws<FormatException>();
        await Assert.That(() => decoder.DecodeBgra32(oversizedHeader, out _, out _)).Throws<FormatException>();
    }

    /// <summary>Animated images use the first frame and malformed input is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstFrameAndInvalidPayload()
    {
        const string Gif = "R0lGODlhAgABAIEAAP8AAAAAAAAAAAAAACH/C05FVFNDQVBFMi4wAwEAAAAh+QQACgAAACwAAAAAAgABAAAIBQABAAgIACH5BAEKAAEALAAAAAACAAEAgQAA/wAAAAAAAAAAAAgFAAEACAgAOw==";
        var decoder = new SkiaImageDecoder();
        var pixels = decoder.DecodeBgra32(Convert.FromBase64String(Gif), out var width, out var height);
        await Assert.That(width).IsEqualTo(TestWidth);
        await Assert.That(height).IsEqualTo(1);
        await Assert.That(pixels.SequenceEqual(Convert.FromHexString("0000FFFF0000FFFF"))).IsTrue();
        await Assert.That(() => decoder.DecodeBgra32([], out _, out _)).Throws<FormatException>();
        await Assert.That(() => decoder.DecodeBgra32(Convert.FromHexString("010203"), out _, out _)).Throws<FormatException>();
    }

    /// <summary>Creates a PNG with explicit unpremultiplied pixels and an embedded color space.</summary>
    /// <param name="pixels">The input BGRA pixels.</param>
    /// <param name="colorSpace">The encoded profile.</param>
    /// <returns>The PNG bytes.</returns>
    private static byte[] CreatePng(byte[] pixels, SKColorSpace colorSpace)
    {
        var info = new SKImageInfo(TestWidth, 1, SKColorType.Bgra8888, SKAlphaType.Unpremul, colorSpace);
        using var bitmap = new SKBitmap(info);
        System.Runtime.InteropServices.Marshal.Copy(pixels, 0, bitmap.GetPixels(), pixels.Length);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, PngQuality);
        return data.ToArray();
    }
}
