// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Effects;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that the renderer reads RenderingBias of BlurEffect and DropShadowEffect and matches WPF software output for both biases.</summary>
public sealed class RenderingBiasTests
{
    /// <summary>The left and top of the test square.</summary>
    private const int Origin = 24;

    /// <summary>The edge of the test square.</summary>
    private const int Extent = 16;

    /// <summary>A wide blur radius.</summary>
    private const double WideRadius = 12;

    /// <summary>A narrow blur radius.</summary>
    private const double NarrowRadius = 3;

    /// <summary>The middle of the square.</summary>
    private const int Middle = Origin + (Extent / 2);

    /// <summary>The first column past the square.</summary>
    private const int Past = Origin + Extent;

    /// <summary>An alpha of about one half, which the middle of the blurred square exceeds.</summary>
    private const byte HalfAlpha = 128;

    /// <summary>The depth of the shadow of the drop shadow tests.</summary>
    private const double Depth = 4;

    /// <summary>WPF software rendering uses the same full resolution kernel for both biases.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WideBlurIgnoresTheBias()
    {
        using var performance = RenderBlur(WideRadius, RenderingBias.Performance);
        using var quality = RenderBlur(WideRadius, RenderingBias.Quality);

        await Assert.That(RenderTestSurface.AreEqual(performance, quality)).IsTrue();
        await Assert.That(RenderTestSurface.IsPartial(performance.GetPixel(Origin - 1, Middle).Alpha)).IsTrue();
        await Assert.That(RenderTestSurface.IsPartial(quality.GetPixel(Origin - 1, Middle).Alpha)).IsTrue();
        await Assert.That(performance.GetPixel(Middle, Middle).Alpha).IsGreaterThan(HalfAlpha);
    }

    /// <summary>A narrow blur uses the Quality kernel for both biases.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NarrowBlurIgnoresTheBias()
    {
        using var performance = RenderBlur(NarrowRadius, RenderingBias.Performance);
        using var quality = RenderBlur(NarrowRadius, RenderingBias.Quality);

        await Assert.That(RenderTestSurface.AreEqual(performance, quality)).IsTrue();
    }

    /// <summary>Changing only the bias preserves the software output.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingOnlyTheBiasPreservesTheRender()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Black, new(Origin, Origin, Extent, Extent));
        var effect = new BlurEffect { Radius = WideRadius, RenderingBias = RenderingBias.Performance };
        visual.Effect = effect;
        using var before = RenderTestSurface.Render(visual);
        effect.RenderingBias = RenderingBias.Quality;
        using var after = RenderTestSurface.Render(visual);
        using var expected = RenderBlur(WideRadius, RenderingBias.Quality);

        await Assert.That(RenderTestSurface.AreEqual(before, after)).IsTrue();
        await Assert.That(RenderTestSurface.AreEqual(after, expected)).IsTrue();
    }

    /// <summary>A drop shadow follows the bias in the same way, and its content stays unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WideShadowIgnoresTheBias()
    {
        using var performance = RenderShadow(RenderingBias.Performance);
        using var quality = RenderShadow(RenderingBias.Quality);

        await Assert.That(RenderTestSurface.AreEqual(performance, quality)).IsTrue();
        await Assert.That(performance.GetPixel(Middle, Middle)).IsEqualTo(quality.GetPixel(Middle, Middle));
        await Assert.That(RenderTestSurface.IsPartial(performance.GetPixel(Past + 1, Middle).Alpha)).IsTrue();
    }

    /// <summary>Renders a blurred square.</summary>
    /// <param name="radius">The blur radius.</param>
    /// <param name="bias">The rendering bias.</param>
    /// <returns>The pixels.</returns>
    private static SKBitmap RenderBlur(double radius, RenderingBias bias)
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Black, new(Origin, Origin, Extent, Extent));
        visual.Effect = new BlurEffect { Radius = radius, RenderingBias = bias };
        return RenderTestSurface.Render(visual);
    }

    /// <summary>Renders a square with a wide drop shadow.</summary>
    /// <param name="bias">The rendering bias.</param>
    /// <returns>The pixels.</returns>
    private static SKBitmap RenderShadow(RenderingBias bias)
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        visual.Effect = new DropShadowEffect { BlurRadius = WideRadius, ShadowDepth = Depth, Color = Colors.Black, Opacity = 1, RenderingBias = bias };
        return RenderTestSurface.Render(visual);
    }
}
