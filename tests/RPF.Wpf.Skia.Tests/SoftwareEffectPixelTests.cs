// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Windows.Media.Effects;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks every premultiplied BGRA byte against SoftwareEffectsWpf11.</summary>
public sealed class SoftwareEffectPixelTests
{
    /// <summary>Compares the full transparent 64 by 64 render to the native capture.</summary>
    /// <param name="shadow">Whether to draw a shadow.</param>
    /// <param name="radius">The WPF radius.</param>
    /// <param name="bias">The rendering bias.</param>
    /// <param name="expected">The SHA-256 digest of the Windows Desktop 11 capture.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false, 0, RenderingBias.Performance, "51E63B788AC1C0563CA0D19A15E6DA945F2A73925A7E0E96848285821FE40816")]
    [Arguments(false, 0, RenderingBias.Quality, "51E63B788AC1C0563CA0D19A15E6DA945F2A73925A7E0E96848285821FE40816")]
    [Arguments(false, 12, RenderingBias.Performance, "D81C3B4A2DA267ECAB2DBAA10C6449755C826E09E3D430EFB838E5BEE1E387E0")]
    [Arguments(false, 12, RenderingBias.Quality, "D81C3B4A2DA267ECAB2DBAA10C6449755C826E09E3D430EFB838E5BEE1E387E0")]
    [Arguments(false, 2, RenderingBias.Performance, "DEAF326C95D4787C913E7D2CA8B90CCD306B56F91706C9E83F2ADA044E6CDA5D")]
    [Arguments(false, 2, RenderingBias.Quality, "DEAF326C95D4787C913E7D2CA8B90CCD306B56F91706C9E83F2ADA044E6CDA5D")]
    [Arguments(false, 6, RenderingBias.Performance, "7F594D7FE3A9F25B93CAC2CF1FB65FD5A7352FA465CC2E38FC2F397EB9B7FF91")]
    [Arguments(false, 6, RenderingBias.Quality, "7F594D7FE3A9F25B93CAC2CF1FB65FD5A7352FA465CC2E38FC2F397EB9B7FF91")]
    [Arguments(true, 0, RenderingBias.Performance, "1DFECE134BAFBCC7EDD282344C08052A3CF1DF3357A266FD79DA8A5A63058FD0")]
    [Arguments(true, 0, RenderingBias.Quality, "1DFECE134BAFBCC7EDD282344C08052A3CF1DF3357A266FD79DA8A5A63058FD0")]
    [Arguments(true, 12, RenderingBias.Performance, "C45E23AD610A75F04EFD67A1407226950A484CE17186C12C98B0566A2BB79878")]
    [Arguments(true, 12, RenderingBias.Quality, "C45E23AD610A75F04EFD67A1407226950A484CE17186C12C98B0566A2BB79878")]
    [Arguments(true, 2, RenderingBias.Performance, "E410E037869F27BFEFE37873296EDB8384FA2F9D742134255B1D27D8DAE58554")]
    [Arguments(true, 2, RenderingBias.Quality, "E410E037869F27BFEFE37873296EDB8384FA2F9D742134255B1D27D8DAE58554")]
    [Arguments(true, 6, RenderingBias.Performance, "19D451A0EB5845E49B27A28DC1119B2C5D304B03BFABA62FF842DBA63589BBFC")]
    [Arguments(true, 6, RenderingBias.Quality, "19D451A0EB5845E49B27A28DC1119B2C5D304B03BFABA62FF842DBA63589BBFC")]
    public async Task MatchesSoftwareReference(bool shadow, int radius, RenderingBias bias, string expected)
    {
        const int origin = 24;
        const int size = 16;
        const int depth = 5;
        const int direction = 315;
        const double opacity = 0.5;
        var visual = RenderTestSurface.Rectangle(Brushes.Black, new(origin, origin, size, size));
        visual.Effect = shadow
            ? new DropShadowEffect { BlurRadius = radius, ShadowDepth = depth, Direction = direction, Opacity = opacity, RenderingBias = bias }
            : new BlurEffect { Radius = radius, RenderingBias = bias };
        using var bitmap = RenderTestSurface.Render(visual);
        await Assert.That(Convert.ToHexString(SHA256.HashData(bitmap.GetPixelSpan()))).IsEqualTo(expected);
    }

    /// <summary>Compares additional transformed, colored and nested software effects against Windows Desktop 11.</summary>
    /// <param name="scene">The reference scene.</param>
    /// <param name="expected">The SHA-256 digest of the captured BGRA pixels.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("box", "1331F7B6554540E48D2C9C739F77D41E0052B36581CFB71D4901AA88126FB1A6")]
    [Arguments("color", "32944A0678CAE06B4369718EDE360067D0547516FFFE2BAC2C27011E3050DADF")]
    [Arguments("fraction", "63EB499218B08866F9E826FF12E38B8C984BB2D9EAA890704892391D9563FF50")]
    [Arguments("nested", "4EB5E043148E433C3E48E40903E59D430680EA9CB0C33E887B51E2745AD4C019")]
    [Arguments("rotated", "53A7E77FD7418A148102FBDFB67C5EB249734F9BCF906EE265B4C3E460796CD1")]
    [Arguments("scale", "AF4D0992DE6CF3F688940A03FBD09A5D98D6102E0B97F0F80E40FBE2AA350644")]
    [Arguments("sharp", "7FA0D4B93076AA8CE499FB42639E9A8FFB5ED9BB133B62E6AA748CD2B5F0D1A0")]
    [Arguments("translucent", "2EE710FA42B7D5582319622A51A071DCCDCD18D160C54A94B4914B20156004A7")]
    public async Task MatchesAdditionalSoftwareScenes(string scene, string expected)
    {
        const int origin = 24;
        const int size = 16;
        const int pivot = 32;
        const int depth = 10;
        const int diagonalDepth = 5;
        const int direction = 135;
        const int radius = 6;
        const int quarterTurn = 90;
        const byte half = 128;
        const double opacity = 0.8;
        const double fractional = 3.9;
        const double scale = 1.5;
        var fill = scene == "translucent" ? new SolidColorBrush(Color.FromArgb(half, byte.MaxValue, 0, 0)) : Brushes.Black;
        var visual = RenderTestSurface.Rectangle(fill, new(origin, origin, size, size));
        visual.Effect = scene switch
        {
            "color" or "translucent" => new DropShadowEffect { ShadowDepth = diagonalDepth, Direction = direction, BlurRadius = radius, Opacity = opacity, Color = Colors.Coral },
            "box" => new BlurEffect { Radius = radius, KernelType = KernelType.Box },
            "fraction" or "scale" => new BlurEffect { Radius = fractional },
            _ => new DropShadowEffect { ShadowDepth = depth, Direction = 0, BlurRadius = 0, Color = Colors.Black },
        };
        if (scene == "rotated")
        {
            visual.Transform = new RotateTransform(quarterTurn, pivot, pivot);
        }
        else if (scene == "scale")
        {
            visual.Transform = new ScaleTransform(scale, scale, pivot, pivot);
        }

        ContainerVisual root = new();
        _ = root.Children.Add(visual);
        if (scene == "nested")
        {
            root.Effect = new BlurEffect { Radius = radius };
        }

        using var bitmap = RenderTestSurface.Render(root);
        await Assert.That(Convert.ToHexString(SHA256.HashData(bitmap.GetPixelSpan()))).IsEqualTo(expected);
    }

    /// <summary>Replaying a clean effect layer reuses the filtered image.</summary>
    /// <param name="shadow">Whether to use a shadow.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task RetainedSoftwareEffectDoesNotAllocate(bool shadow)
    {
        const int iterations = 128;
        const int size = 16;
        var visual = RenderTestSurface.Rectangle(Brushes.Black, new(size, size, size, size));
        visual.Effect = shadow ? new DropShadowEffect() : new BlurEffect();
        using SKBitmap bitmap = new(RenderTestSurface.Edge, RenderTestSurface.Edge);
        using SKCanvas canvas = new(bitmap);
        SkiaVisualRenderer renderer = new();
        for (var i = 0; i < iterations; i++)
        {
            renderer.Render(visual, canvas);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
        {
            renderer.Render(visual, canvas);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        await Assert.That(allocated).IsEqualTo(0L);
    }
}
