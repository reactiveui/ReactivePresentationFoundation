// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Media.Effects;
using RPF.Presentation;

namespace RPF.Wpf.Skia;

/// <summary>Builds and caches the layer paints that realize <see cref="BlurEffect"/> and <see cref="DropShadowEffect"/>.</summary>
internal static class SkiaEffectPaints
{
    /// <summary>The ratio of a WPF blur radius to the Gaussian standard deviation.</summary>
    private const double RadiusPerSigma = 3;

    /// <summary>The number of degrees in half a turn.</summary>
    private const double HalfTurnDegrees = 180;

    /// <summary>The largest box kernel half width Skia is asked to convolve, in device pixels.</summary>
    private const int MaximumBoxHalfWidth = 512;

    /// <summary>The number of kernel taps on both sides of the centre per unit of half width.</summary>
    private const int KernelSides = 2;

    /// <summary>The decimals kept when comparing device scales.</summary>
    private const int ScaleDigits = 3;

    /// <summary>The number of channel values.</summary>
    private const double ChannelMaximum = 255;

    /// <summary>The per-effect cached paints, replaced when an effect property or the device scale changes.</summary>
    private static readonly ConditionalWeakTable<Effect, PaintSnapshot> Snapshots = new();

    /// <summary>Gets the paint that applies an effect to a layer.</summary>
    /// <param name="effect">The effect.</param>
    /// <param name="matrix">The current canvas matrix.</param>
    /// <returns>The shared paint, or null when the effect leaves the content unchanged.</returns>
    internal static SKPaint? GetLayerPaint(Effect effect, SKMatrix matrix)
    {
        if (!TryCreateKey(effect, matrix, out var key))
        {
            return null;
        }

        if (Snapshots.TryGetValue(effect, out var snapshot) && snapshot.Key.Equals(key))
        {
            return snapshot.Paint;
        }

        var paint = CreatePaint(effect, key);
        Snapshots.AddOrUpdate(effect, new(key, paint));
        return paint;
    }

    /// <summary>Computes the bounds a rendered effect covers, following WPF's effect bounds rules.</summary>
    /// <param name="effect">The effect, or null.</param>
    /// <param name="contentBounds">The content bounds before the effect.</param>
    /// <returns>The inflated bounds.</returns>
    internal static Rect GetRenderBounds(Effect? effect, Rect contentBounds)
    {
        if (contentBounds.IsEmpty)
        {
            return contentBounds;
        }

        if (effect is ShaderEffect)
        {
            return ShaderEffectExecutor.TryCreate(effect)?.GetRenderBounds(contentBounds) ?? contentBounds;
        }

        if (effect is BlurEffect blur)
        {
            var radius = Math.Max(blur.Radius, 0);
            return Rect.Inflate(contentBounds, radius, radius);
        }

        if (effect is not DropShadowEffect shadow)
        {
            return contentBounds;
        }

        var (offsetX, offsetY) = GetShadowOffset(shadow);
        var growth = Math.Max(shadow.BlurRadius, 0);
        var left = contentBounds.Left - growth;
        var top = contentBounds.Top - growth;
        var right = contentBounds.Right + growth;
        var bottom = contentBounds.Bottom + growth;
        left += Math.Min(offsetX, 0);
        right += Math.Max(offsetX, 0);
        top += Math.Min(offsetY, 0);
        bottom += Math.Max(offsetY, 0);
        return new(left, top, right - left, bottom - top);
    }

    /// <summary>Converts depth and direction into the screen offset of a shadow.</summary>
    /// <param name="shadow">The effect.</param>
    /// <returns>The offset, with positive Y pointing down and the direction counter-clockwise from +X.</returns>
    private static (double X, double Y) GetShadowOffset(DropShadowEffect shadow)
    {
        var direction = shadow.Direction * Math.PI / HalfTurnDegrees;
        return (shadow.ShadowDepth * Math.Cos(direction), -shadow.ShadowDepth * Math.Sin(direction));
    }

    /// <summary>Reads the effect parameters that decide the paint.</summary>
    /// <param name="effect">The effect.</param>
    /// <param name="matrix">The canvas matrix.</param>
    /// <param name="key">The parameters.</param>
    /// <returns>Whether the effect changes the content.</returns>
    private static bool TryCreateKey(Effect effect, SKMatrix matrix, out EffectKey key)
    {
        key = default;
        if (effect is BlurEffect blur)
        {
            if (!(blur.Radius > 0) || !double.IsFinite(blur.Radius))
            {
                return false;
            }

            var box = blur.KernelType == KernelType.Box;
            var scaleX = box ? MathF.Round(MathF.Sqrt((matrix.ScaleX * matrix.ScaleX) + (matrix.SkewY * matrix.SkewY)), ScaleDigits) : 0;
            var scaleY = box ? MathF.Round(MathF.Sqrt((matrix.SkewX * matrix.SkewX) + (matrix.ScaleY * matrix.ScaleY)), ScaleDigits) : 0;
            key = new(box ? SkiaEffectKind.BoxBlur : SkiaEffectKind.GaussianBlur, blur.Radius, scaleX, scaleY, 0);
            return true;
        }

        if (effect is not DropShadowEffect shadow || !(shadow.Opacity > 0) || shadow.Color.A == 0)
        {
            return false;
        }

        var alpha = Math.Clamp(shadow.Color.A * shadow.Opacity, 0, ChannelMaximum);
        var color = new SKColor(shadow.Color.R, shadow.Color.G, shadow.Color.B, (byte)Math.Round(alpha));
        key = new(SkiaEffectKind.DropShadow, Math.Max(shadow.BlurRadius, 0), shadow.ShadowDepth, shadow.Direction, (uint)color);
        return true;
    }

    /// <summary>Creates the paint for an effect.</summary>
    /// <param name="effect">The effect.</param>
    /// <param name="key">The parameters read from it.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint CreatePaint(Effect effect, in EffectKey key)
    {
        if (key.Kind == SkiaEffectKind.DropShadow)
        {
            var shadow = (DropShadowEffect)effect;
            var (offsetX, offsetY) = GetShadowOffset(shadow);
            var sigma = (float)(key.First / RadiusPerSigma);
            return new() { ImageFilter = SKImageFilter.CreateDropShadow((float)offsetX, (float)offsetY, sigma, sigma, new(key.Color)) };
        }

        var radius = key.First;
        if (key.Kind == SkiaEffectKind.GaussianBlur)
        {
            var sigma = (float)(radius / RadiusPerSigma);
            return new() { ImageFilter = SKImageFilter.CreateBlur(sigma, sigma, SKShaderTileMode.Decal) };
        }

        return new() { ImageFilter = CreateBoxBlur(radius, (float)key.Second, (float)key.Third) };
    }

    /// <summary>Creates a separable box blur whose half width is the radius in device pixels.</summary>
    /// <param name="radius">The radius in local units.</param>
    /// <param name="scaleX">The horizontal device scale.</param>
    /// <param name="scaleY">The vertical device scale.</param>
    /// <returns>The filter.</returns>
    private static SKImageFilter CreateBoxBlur(double radius, float scaleX, float scaleY)
    {
        var width = GetBoxKernel(radius * scaleX);
        var height = GetBoxKernel(radius * scaleY);
        var horizontal = CreateBoxPass(width, 1);
        var vertical = CreateBoxPass(1, height);
        return SKImageFilter.CreateCompose(vertical, horizontal);
    }

    /// <summary>Gets the odd kernel length for a half width in device pixels.</summary>
    /// <param name="deviceRadius">The half width.</param>
    /// <returns>The kernel length.</returns>
    private static int GetBoxKernel(double deviceRadius) => (Math.Clamp((int)Math.Round(deviceRadius), 0, MaximumBoxHalfWidth) * KernelSides) + 1;

    /// <summary>Creates one averaging pass.</summary>
    /// <param name="width">The kernel width.</param>
    /// <param name="height">The kernel height.</param>
    /// <returns>The convolution.</returns>
    private static SKImageFilter CreateBoxPass(int width, int height)
    {
        var kernel = new float[width * height];
        Array.Fill(kernel, 1F / kernel.Length);
        return SKImageFilter.CreateMatrixConvolution(new(width, height), kernel, 1F, 0F, new(width / KernelSides, height / KernelSides), SKShaderTileMode.Decal, true);
    }

    /// <summary>The effect parameters a paint was built from.</summary>
    /// <param name="Kind">The kind of effect.</param>
    /// <param name="First">The radius.</param>
    /// <param name="Second">The first extra parameter.</param>
    /// <param name="Third">The second extra parameter.</param>
    /// <param name="Color">The packed shadow colour.</param>
    private readonly record struct EffectKey(SkiaEffectKind Kind, double First, double Second, double Third, uint Color);

    /// <summary>Pairs a paint with the parameters it was built from.</summary>
    /// <param name="Key">The parameters.</param>
    /// <param name="Paint">The paint, released by its finalizer once the effect is collected.</param>
    private sealed record PaintSnapshot(EffectKey Key, SKPaint Paint);
}
