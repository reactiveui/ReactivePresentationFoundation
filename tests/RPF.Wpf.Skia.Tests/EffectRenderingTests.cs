// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Effects;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that BlurEffect, DropShadowEffect and ShaderEffect change the rendered pixels as WPF documents.</summary>
public sealed class EffectRenderingTests
{
    /// <summary>The left and top of the test square.</summary>
    private const int Origin = 24;

    /// <summary>The edge of the test square.</summary>
    private const int Extent = 16;

    /// <summary>The blur radius used by most tests.</summary>
    private const double Radius = 6;

    /// <summary>The alpha of a half opaque pixel.</summary>
    private const int HalfAlpha = 128;

    /// <summary>WPF composites an opaque software shadow with 255 cubed divided by 65536.</summary>
    private const byte OpaqueShadow = 253;

    /// <summary>The half opacity used by the tests.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>A quarter turn in degrees.</summary>
    private const double QuarterTurn = 90;

    /// <summary>The centre of the surface.</summary>
    private const int Pivot = RenderTestSurface.Edge / 2;

    /// <summary>The sample inset.</summary>
    private const int Inset = 2;

    /// <summary>Both sides of a radius.</summary>
    private const double Both = 2;

    /// <summary>A small blur radius.</summary>
    private const double SmallBlur = 2;

    /// <summary>The decimals compared for bounds.</summary>
    private const int Digits = 3;

    /// <summary>The permitted channel rounding error.</summary>
    private const int Tolerance = 3;

    /// <summary>The shadow depth used by the direction tests.</summary>
    private const double Depth = 10;

    /// <summary>The sample distance outside a square edge.</summary>
    private const int Outside = 4;

    /// <summary>The middle of the square.</summary>
    private const int Middle = Origin + (Extent / 2);

    /// <summary>The first column past the square.</summary>
    private const int Past = Origin + Extent;

    /// <summary>A sample position far beyond the blur reach.</summary>
    private const int FarOutside = 8;

    /// <summary>Right-angled shadow directions as degrees counter-clockwise from the +X axis.</summary>
    private const double Up = 90;

    /// <summary>The left direction.</summary>
    private const double Left = 180;

    /// <summary>The down direction.</summary>
    private const double Down = 270;

    /// <summary>The lower right direction.</summary>
    private const double LowerRight = 315;

    /// <summary>The sample inside the lower right shadow only.</summary>
    private const int DiagonalSample = Past + 3;

    /// <summary>A blurred opaque square fades out within the radius, symmetrically, and not beyond it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlurSpreadsSymmetricallyWithinRadius()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Black, new(Origin, Origin, Extent, Extent));
        visual.Effect = new BlurEffect { Radius = Radius };
        using var bitmap = RenderTestSurface.Render(visual);
        var left = bitmap.GetPixel(Origin - 1, Middle).Alpha;
        var right = bitmap.GetPixel(Past, Middle).Alpha;
        var top = bitmap.GetPixel(Middle, Origin - 1).Alpha;
        var bottom = bitmap.GetPixel(Middle, Past).Alpha;
        await Assert.That(RenderTestSurface.IsPartial(left)).IsTrue();
        await Assert.That(Math.Abs(left - right) <= 1).IsTrue();
        await Assert.That(Math.Abs(top - bottom) <= 1).IsTrue();
        await Assert.That(Math.Abs(left - top) <= 1).IsTrue();
        await Assert.That(bitmap.GetPixel(Origin - FarOutside - 1, Middle).Alpha).IsEqualTo((byte)0);
        await Assert.That(bitmap.GetPixel(Past + FarOutside, Middle).Alpha).IsEqualTo((byte)0);
        await Assert.That(bitmap.GetPixel(Middle, Middle).Alpha).IsEqualTo(byte.MaxValue);
    }

    /// <summary>A zero radius blur renders exactly like no effect.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ZeroRadiusBlurEqualsNoEffect()
    {
        var plain = RenderTestSurface.Rectangle(Brushes.Black, new(Origin, Origin, Extent, Extent));
        var blurred = RenderTestSurface.Rectangle(Brushes.Black, new(Origin, Origin, Extent, Extent));
        blurred.Effect = new BlurEffect { Radius = 0 };
        using var expected = RenderTestSurface.Render(plain);
        using var actual = RenderTestSurface.Render(blurred);
        await Assert.That(RenderTestSurface.AreEqual(expected, actual)).IsTrue();
    }

    /// <summary>The box and Gaussian kernels produce different falloffs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoxKernelDiffersFromGaussian()
    {
        var gaussian = RenderTestSurface.Rectangle(Brushes.Black, new(Origin, Origin, Extent, Extent));
        gaussian.Effect = new BlurEffect { Radius = Radius, KernelType = KernelType.Gaussian };
        var box = RenderTestSurface.Rectangle(Brushes.Black, new(Origin, Origin, Extent, Extent));
        box.Effect = new BlurEffect { Radius = Radius, KernelType = KernelType.Box };
        using var gaussianBitmap = RenderTestSurface.Render(gaussian);
        using var boxBitmap = RenderTestSurface.Render(box);
        var boxEdge = boxBitmap.GetPixel(Origin - 1, Middle).Alpha;
        await Assert.That(boxEdge != 0).IsTrue();
        await Assert.That(RenderTestSurface.AreEqual(gaussianBitmap, boxBitmap)).IsFalse();
        await Assert.That(boxBitmap.GetPixel(Origin - FarOutside - Outside, Middle).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>Changing an effect property between frames changes the next frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangedEffectPropertyRendersAgain()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Black, new(Origin, Origin, Extent, Extent));
        var effect = new BlurEffect { Radius = 0 };
        visual.Effect = effect;
        SkiaVisualRenderer renderer = new();
        using var sharp = RenderTestSurface.Render(renderer, visual);
        effect.Radius = Radius;
        using var soft = RenderTestSurface.Render(renderer, visual);
        await Assert.That(sharp.GetPixel(Origin - 1, Middle).Alpha).IsEqualTo((byte)0);
        await Assert.That(soft.GetPixel(Origin - 1, Middle).Alpha != 0).IsTrue();
    }

    /// <summary>The shadow appears on the side given by the direction, tinted and under the element.</summary>
    /// <param name="direction">The direction in degrees.</param>
    /// <param name="sampleX">The shadow sample column.</param>
    /// <param name="sampleY">The shadow sample row.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0, Past + Outside, Middle)]
    [Arguments(Up, Middle, Origin - Outside - 1)]
    [Arguments(Left, Origin - Outside - 1, Middle)]
    [Arguments(Down, Middle, Past + Outside)]
    [Arguments(LowerRight, DiagonalSample, DiagonalSample)]
    public async Task ShadowFollowsDirection(double direction, int sampleX, int sampleY)
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        visual.Effect = new DropShadowEffect { Color = Colors.Blue, Opacity = HalfOpacity, ShadowDepth = Depth, Direction = direction, BlurRadius = 0 };
        using var bitmap = RenderTestSurface.Render(visual);
        var shadow = bitmap.GetPixel(sampleX, sampleY);
        var element = bitmap.GetPixel(Middle, Middle);
        await Assert.That(Math.Abs(shadow.Alpha - HalfAlpha) <= Tolerance).IsTrue();
        await Assert.That(shadow.Blue).IsEqualTo(byte.MaxValue);
        await Assert.That(shadow.Red).IsEqualTo((byte)0);
        await Assert.That(element).IsEqualTo(SKColors.Red);
    }

    /// <summary>A blurred shadow leaves partial coverage next to its edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShadowBlurSoftensItsEdge()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        visual.Effect = new DropShadowEffect { Color = Colors.Black, ShadowDepth = Depth, Direction = 0, BlurRadius = Radius };
        using var bitmap = RenderTestSurface.Render(visual);
        var edge = bitmap.GetPixel(Past + (int)Depth, Middle).Alpha;
        await Assert.That(RenderTestSurface.IsPartial(edge)).IsTrue();
    }

    /// <summary>A pixel shader effect draws its input unchanged and does not throw.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShaderEffectDrawsInputUnmodified()
    {
        var plain = RenderTestSurface.Rectangle(Brushes.Green, new(Origin, Origin, Extent, Extent));
        var shaded = RenderTestSurface.Rectangle(Brushes.Green, new(Origin, Origin, Extent, Extent));
        shaded.Effect = new PassThroughShader();
        using var expected = RenderTestSurface.Render(plain);
        using var actual = RenderTestSurface.Render(shaded);
        await Assert.That(RenderTestSurface.AreEqual(expected, actual)).IsTrue();
    }

    /// <summary>The effect applies before the visual's opacity, so overlapping shadow and content fade together.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EffectAppliesBeforeOpacity()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        visual.Effect = new DropShadowEffect { Color = Colors.Black, ShadowDepth = Depth, Direction = 0, BlurRadius = 0 };
        visual.Opacity = HalfOpacity;
        using var bitmap = RenderTestSurface.Render(visual);
        var element = bitmap.GetPixel(Past - Outside, Middle);
        var shadow = bitmap.GetPixel(Past + Outside, Middle);
        await Assert.That(Math.Abs(element.Alpha - HalfAlpha) <= Tolerance).IsTrue();
        await Assert.That(element.Red).IsEqualTo(byte.MaxValue);
        await Assert.That(Math.Abs(shadow.Alpha - HalfAlpha) <= Tolerance).IsTrue();
    }

    /// <summary>The visual's clip cuts the shadow because the effect is applied before the clip.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClipCutsShadow()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        visual.Effect = new DropShadowEffect { Color = Colors.Black, ShadowDepth = Depth, Direction = 0, BlurRadius = 0 };
        visual.Clip = new RectangleGeometry(new(0, 0, Past + 1, RenderTestSurface.Edge));
        using var bitmap = RenderTestSurface.Render(visual);
        await Assert.That(bitmap.GetPixel(Middle, Middle)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(Past + Outside, Middle).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>A rotating transform rotates the shadow with the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformRotatesTheShadow()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        visual.Effect = new DropShadowEffect { Color = Colors.Black, ShadowDepth = Depth, Direction = 0, BlurRadius = 0 };
        visual.Transform = new RotateTransform(QuarterTurn, Pivot, Pivot);
        using var bitmap = RenderTestSurface.Render(visual);
        await Assert.That(bitmap.GetPixel(Middle, Past + Outside).Alpha).IsEqualTo(OpaqueShadow);
        await Assert.That(bitmap.GetPixel(Past + Outside, Middle).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>An opacity mask applies after the effect and so also masks the shadow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpacityMaskMasksTheShadow()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        visual.Effect = new DropShadowEffect { Color = Colors.Black, ShadowDepth = Depth, Direction = 0, BlurRadius = 0 };
        visual.OpacityMask = new SolidColorBrush(Colors.Black) { Opacity = HalfOpacity };
        using var bitmap = RenderTestSurface.Render(visual);
        await Assert.That(Math.Abs(bitmap.GetPixel(Past + Outside, Middle).Alpha - HalfAlpha) <= Tolerance).IsTrue();
    }

    /// <summary>A nested effect on a child is blurred again by its parent's effect.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedEffectsCompose()
    {
        var child = RenderTestSurface.Rectangle(Brushes.Black, new(Origin, Origin, Extent, Extent));
        child.Effect = new DropShadowEffect { Color = Colors.Black, ShadowDepth = Depth, Direction = 0, BlurRadius = 0 };
        ContainerVisual sharpParent = new();
        _ = sharpParent.Children.Add(child);
        var softChild = RenderTestSurface.Rectangle(Brushes.Black, new(Origin, Origin, Extent, Extent));
        softChild.Effect = new DropShadowEffect { Color = Colors.Black, ShadowDepth = Depth, Direction = 0, BlurRadius = 0 };
        ContainerVisual softParent = new() { Effect = new BlurEffect { Radius = Radius } };
        _ = softParent.Children.Add(softChild);
        using var sharp = RenderTestSurface.Render(sharpParent);
        using var soft = RenderTestSurface.Render(softParent);
        const int ShadowEdge = Past + (int)Depth;
        await Assert.That(sharp.GetPixel(ShadowEdge - 1, Middle).Alpha).IsEqualTo(OpaqueShadow);
        await Assert.That(sharp.GetPixel(ShadowEdge + 1, Middle).Alpha).IsEqualTo((byte)0);
        await Assert.That(soft.GetPixel(ShadowEdge + 1, Middle).Alpha != 0).IsTrue();
        await Assert.That(soft.GetPixel(ShadowEdge - 1, Middle).Alpha < byte.MaxValue).IsTrue();
    }

    /// <summary>Hit testing sees the content, not the blur halo, while rendered bounds include the halo.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HitTestingAndDescendantBoundsIgnoreTheHalo()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Black, new(Origin, Origin, Extent, Extent));
        var effect = new BlurEffect { Radius = Radius };
        visual.Effect = effect;
        var inside = VisualTreeHelper.HitTest(visual, new(Middle, Middle));
        var halo = VisualTreeHelper.HitTest(visual, new(Origin - Inset, Middle));
        var bounds = VisualTreeHelper.GetDescendantBounds(visual);
        var rendered = SkiaEffectPaints.GetRenderBounds(effect, bounds);
        await Assert.That(inside).IsNotNull();
        await Assert.That(halo).IsNull();
        await Assert.That(bounds).IsEqualTo(new(Origin, Origin, Extent, Extent));
        await Assert.That(rendered).IsEqualTo(new(Origin - Radius, Origin - Radius, Extent + (Radius * Both), Extent + (Radius * Both)));
    }

    /// <summary>Shadow render bounds grow towards the shadow as WPF's bounds computation does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShadowRenderBoundsFollowDirection()
    {
        Rect content = new(0, 0, Extent, Extent);
        var effect = new DropShadowEffect { BlurRadius = SmallBlur, ShadowDepth = Depth, Direction = Left };
        var bounds = SkiaEffectPaints.GetRenderBounds(effect, content);
        await Assert.That(Math.Round(bounds.Left, Digits)).IsEqualTo(-Depth - SmallBlur);
        await Assert.That(Math.Round(bounds.Right, Digits)).IsEqualTo(Extent + SmallBlur);
        await Assert.That(Math.Round(bounds.Top, Digits)).IsEqualTo(-SmallBlur);
        await Assert.That(Math.Round(bounds.Bottom, Digits)).IsEqualTo(Extent + SmallBlur);
    }

    /// <summary>A shader effect without a compiled shader.</summary>
    private sealed class PassThroughShader : ShaderEffect;
}
