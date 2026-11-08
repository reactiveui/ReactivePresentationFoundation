// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Tests;

/// <summary>Tests the profile exposed by a pixel-format color context.</summary>
public sealed class StandardColorContextTests
{
    /// <summary>A portable context exposes a readable profile that represents sRGB.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextProfileCanBeParsedAndConverted()
    {
        const float Red = 0.5F;
        const float Green = 0.25F;
        const float Blue = 0.75F;
        const float Tolerance = 0.01F;
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var context = new ColorContext(PixelFormats.Default);
        await using var stream = context.OpenProfileStream();
        await using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        var result = IccMatrixProfile.Parse(copy.ToArray()).ConvertToSrgb(Red, Green, Blue);
        await Assert.That(Math.Abs(result.R - Red)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.G - Green)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.B - Blue)).IsLessThan(Tolerance);
    }
}
