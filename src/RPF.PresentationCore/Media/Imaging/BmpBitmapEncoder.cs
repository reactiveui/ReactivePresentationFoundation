// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Encodes a single frame as a Windows bitmap.</summary>
public sealed class BmpBitmapEncoder : BitmapEncoder
{
    /// <summary>Initializes a new instance of the <see cref="BmpBitmapEncoder"/> class.</summary>
    public BmpBitmapEncoder()
        : base(BitmapContainerFormat.Bmp)
    {
    }

    /// <inheritdoc/>
    internal override byte[] Encode(IReadOnlyList<EncoderFrame> frames) => BmpWriter.Encode(EncoderFrame.RequireSingle(frames));
}
