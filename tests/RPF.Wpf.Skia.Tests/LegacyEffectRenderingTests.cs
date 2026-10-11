// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Windows.Media.Effects;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that the retired effect pipeline preserves rendered pixels and canvas scopes.</summary>
public sealed class LegacyEffectRenderingTests
{
    /// <summary>The bitmap extent.</summary>
    private const int Extent = 16;

    /// <summary>The width of each independently colored half.</summary>
    private const int HalfExtent = 8;

    /// <summary>Direct command and drawing-resource playback ignore legacy effect pixels.</summary>
    /// <param name="asResource">Whether to replay through a retained drawing resource.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CustomEffectsNeverExecuteAndDoNotAlterPixels(bool asResource)
    {
        var source = new DrawingVisual();
        var effect = new ThrowingEffect();
        var input = new BitmapEffectInput { AreaToApplyEffect = Rect.Empty };
        using (var context = source.RenderOpen())
        {
            context.PushTransform(new TranslateTransform(HalfExtent, 0));
            PushLegacy(context, effect, input);
            context.DrawRectangle(Brushes.Red, null, new(0, 0, HalfExtent, Extent));
            context.Pop();
            context.Pop();
            context.DrawRectangle(Brushes.Blue, null, new(0, 0, HalfExtent, Extent));
        }

        var target = source;
        if (asResource)
        {
            target = new();
            using var context = target.RenderOpen();
            context.DrawDrawing(source.Drawing);
        }

        using SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.White);
        var saveCount = canvas.SaveCount;
        new SkiaVisualRenderer().Render(target, canvas);
        var group = (DrawingGroup)((DrawingGroup)source.Drawing.Children[0]).Children[0];
        await Assert.That(bitmap.GetPixel(1, 1)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(Extent - 1, 1)).IsEqualTo(SKColors.Red);
        await Assert.That(canvas.SaveCount).IsEqualTo(saveCount);
        await Assert.That(group.BitmapEffect).IsSameReferenceAs(effect);
        await Assert.That(group.BitmapEffectInput).IsSameReferenceAs(input);
    }

    /// <summary>Invokes only the compatibility API under its obsolete warning suppression.</summary>
    /// <param name="context">The drawing context.</param>
    /// <param name="effect">The retained effect.</param>
    /// <param name="input">The retained input.</param>
    private static void PushLegacy(DrawingContext context, BitmapEffect effect, BitmapEffectInput input)
    {
#pragma warning disable CS0618 // Exercise the canonical obsolete compatibility API.
        context.PushEffect(effect, input);
#pragma warning restore CS0618
    }

    /// <summary>Fails immediately if a retired unmanaged extension callback executes.</summary>
    private sealed class ThrowingEffect : BitmapEffect
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ThrowingEffect();

        /// <inheritdoc/>
        [SuppressMessage("Design", "SST2310", Justification = "The obsolete extension override is required to test the canonical API.")]
        [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
        protected override SafeHandle CreateUnmanagedEffect() => throw new InvalidOperationException("The retired effect factory must not run.");

        /// <inheritdoc/>
        [SuppressMessage("Design", "SST2310", Justification = "The obsolete extension override is required to test the canonical API.")]
        [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
        protected override void UpdateUnmanagedPropertyState(SafeHandle unmanagedEffect) => throw new InvalidOperationException("The retired effect updater must not run.");
    }
}
