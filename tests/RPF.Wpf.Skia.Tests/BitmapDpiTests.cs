// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies the bitmap resolution retained by the Skia decoder.</summary>
public sealed class BitmapDpiTests
{
    /// <summary>Uses WPF-observed BMP pixel-density behavior, including its fallback.</summary>
    /// <param name="x">Horizontal pixels per meter.</param>
    /// <param name="y">Vertical pixels per meter.</param>
    /// <param name="expectedX">Expected horizontal DPI.</param>
    /// <param name="expectedY">Expected vertical DPI.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0, 96.0, 96.0)]
    [Arguments(3780, 3780, 96.01200103759766, 96.01200103759766)]
    [Arguments(1000, 2000, 25.399999618530273, 50.79999923706055)]
    [Arguments(-1000, -2000, 96.0, 96.0)]
    [Arguments(0, 2000, 96.0, 96.0)]
    [Arguments(1, 1, 0.02539999969303608, 0.02539999969303608)]
    [Arguments(int.MaxValue, int.MaxValue, 54_546_084.0, 54_546_084.0)]
    public async Task BmpResolutionAndClone(int x, int y, double expectedX, double expectedY)
    {
        const string Fixture = "Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=";
        const int XOffset = 38;
        const int YOffset = 42;
        var bytes = Convert.FromBase64String(Fixture);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(XOffset), x);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(YOffset), y);
        var bitmap = new SkiaImageDecoder().Decode(bytes);
        var clone = (BitmapSource)bitmap.Clone();
        await Assert.That(bitmap.DpiX).IsEqualTo(expectedX);
        await Assert.That(bitmap.DpiY).IsEqualTo(expectedY);
        await Assert.That(clone.DpiX).IsEqualTo(expectedX);
        await Assert.That(clone.DpiY).IsEqualTo(expectedY);
    }
}
