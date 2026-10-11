// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the rotation and flip options shared by the JPEG and Windows Media Photo encoders.</summary>
internal sealed class EncoderTransform
{
    /// <summary>The bits in a BGRA pixel.</summary>
    private const int BitsPerPixel = 32;

    /// <summary>The degrees in a quarter turn.</summary>
    private const double QuarterTurn = 90;

    /// <summary>Gets or sets the lossless rotation.</summary>
    internal Rotation Rotation { get; set; }

    /// <summary>Gets or sets a value indicating whether the image is flipped horizontally.</summary>
    internal bool FlipHorizontal { get; set; }

    /// <summary>Gets or sets a value indicating whether the image is flipped vertically.</summary>
    internal bool FlipVertical { get; set; }

    /// <summary>Applies the rotation and then the flips to a frame.</summary>
    /// <param name="frame">The source frame.</param>
    /// <returns>The transformed frame, or the original when no transform applies.</returns>
    internal EncoderFrame Apply(EncoderFrame frame)
    {
        if (Rotation == Rotation.Rotate0 && !FlipHorizontal && !FlipVertical)
        {
            return frame;
        }

        var matrix = Matrix.Identity;
        matrix.Rotate((int)Rotation * QuarterTurn);
        matrix.Scale(FlipHorizontal ? -1 : 1, FlipVertical ? -1 : 1);
        if (!BitmapPixelOperations.TryClassify(matrix, out var swapsAxes, out var flipX, out var flipY))
        {
            return frame;
        }

        var pixels = BitmapPixelOperations.Permute(frame.Pixels, frame.Width, frame.Height, BitsPerPixel, swapsAxes, flipX, flipY);
        return swapsAxes
            ? new EncoderFrame(frame.Height, frame.Width, (frame.DpiY, frame.DpiX), pixels) { Metadata = frame.Metadata }
            : new EncoderFrame(frame.Width, frame.Height, (frame.DpiX, frame.DpiY), pixels) { Metadata = frame.Metadata };
    }
}
