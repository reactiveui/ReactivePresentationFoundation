// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using RPF.Presentation;

namespace RPF.Wpf.Skia;

/// <summary>Composes independent native viewport leases in the existing desktop drawing order.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>Defines the packed BGRA pixel width.</summary>
    private const int NativeViewportPixelBytes = 4;

    /// <summary>Retains one copied image per weak source and observes actual target retirement.</summary>
    private static readonly ConditionalWeakTable<ViewportSceneSource, ViewportImageCache> ViewportImages = new();

    /// <summary>Gets or sets the native renderer owned by this desktop host.</summary>
    public IViewportFrameProvider? ViewportFrameProvider { get; set; }

    /// <summary>Rejects invalid packed-image metadata before Skia reads the native image.</summary>
    /// <param name="frame">The independently retained image.</param>
    private static void ValidateViewportFrame(IViewportFrameLease frame)
    {
        if (frame.PixelWidth > 0 && frame.PixelHeight > 0 && frame.PixelAddress != IntPtr.Zero
            && frame.RowBytes >= checked(frame.PixelWidth * NativeViewportPixelBytes)
            && frame.ByteLength >= checked((long)frame.RowBytes * frame.PixelHeight))
        {
            return;
        }

        throw new InvalidOperationException("The native viewport frame does not describe a bounded BGRA premultiplied image.");
    }

    /// <summary>Paints one copied viewport image and restores the canvas before returning or throwing.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="command">The retained composition rectangle and opacity.</param>
    /// <param name="image">The copied Skia image owned by the viewport cache.</param>
    private static void PaintViewport(SKCanvas canvas, ViewportDrawCommand command, SKImage image)
    {
        var state = canvas.Save();
        try
        {
            var rectangle = new SKRect((float)command.Rect.Left, (float)command.Rect.Top, (float)command.Rect.Right, (float)command.Rect.Bottom);
            canvas.ClipRect(rectangle);
            using var paint = command.Opacity < 1 ? new SKPaint { Color = SKColors.White.WithAlpha((byte)Math.Round(command.Opacity * byte.MaxValue)) } : null;
            canvas.DrawImage(image, rectangle, new SKSamplingOptions(SKFilterMode.Linear), paint);
        }
        finally
        {
            canvas.RestoreToCount(state);
        }
    }

    /// <summary>Composes the most recent completed image without waiting on native GPU work.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="command">The retained viewport drawing command.</param>
    private void DrawViewport(SKCanvas canvas, ViewportDrawCommand command)
    {
        if (command.Rect.Width <= 0 || command.Rect.Height <= 0 || command.Opacity <= 0)
        {
            return;
        }

        var provider = ViewportFrameProvider ?? ViewportServices.Provider
            ?? throw new PlatformNotSupportedException("A native Viewport3D frame provider is required by this desktop host.");
        var matrix = canvas.TotalMatrix;
        var scaleX = Math.Sqrt((matrix.ScaleX * matrix.ScaleX) + (matrix.SkewY * matrix.SkewY));
        var scaleY = Math.Sqrt((matrix.SkewX * matrix.SkewX) + (matrix.ScaleY * matrix.ScaleY));
        if (scaleX == 0 || scaleY == 0)
        {
            return;
        }

        var snapshot = command.Source.Prepare(scaleX, scaleY);
        if (snapshot is null)
        {
            return;
        }

        ObserveViewportSource(command.Source);
        using var frame = provider.AcquireFrame(command.Source, scaleX, scaleY);
        if (frame is null)
        {
            return;
        }

        ValidateViewportFrame(frame);
        var image = ViewportImages.GetValue(command.Source, ViewportImageCache.Create).GetImage(frame, snapshot.TargetRevision);
        PaintViewport(canvas, command, image);
    }
}
