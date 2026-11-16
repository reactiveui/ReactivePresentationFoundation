// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/SystemDrawingHelper.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Reads the comment of a GIF image, which is where a fortified ink stream hides the ink.</summary>
internal static class GifCommentReader
{
    /// <summary>The length of the header that starts a GIF image.</summary>
    private const int HeaderLength = 6;

    /// <summary>The length of the logical screen descriptor.</summary>
    private const int ScreenDescriptorLength = 7;

    /// <summary>The length of an image descriptor, without its introducer.</summary>
    private const int ImageDescriptorLength = 9;

    /// <summary>The index of the packed field of the logical screen descriptor.</summary>
    private const int ScreenPackedIndex = 10;

    /// <summary>The introducer of an extension block.</summary>
    private const int ExtensionIntroducer = 0x21;

    /// <summary>The introducer of an image.</summary>
    private const int ImageSeparator = 0x2C;

    /// <summary>The introducer of the end of the image.</summary>
    private const int Trailer = 0x3B;

    /// <summary>The label of the comment extension.</summary>
    private const int CommentLabel = 0xFE;

    /// <summary>The flag of a packed field that tells that a color table follows.</summary>
    private const int ColorTableFlag = 0x80;

    /// <summary>The mask of the size of a color table in a packed field.</summary>
    private const int ColorTableSizeMask = 0x07;

    /// <summary>The number of bytes of a color table entry.</summary>
    private const int ColorEntryLength = 3;

    /// <summary>The number of bytes of the introducer and label of an extension block.</summary>
    private const int ExtensionHeaderLength = 2;

    /// <summary>Reads the comment of a GIF image.</summary>
    /// <param name="stream">The stream that holds the image, positioned at its start.</param>
    /// <returns>A stream that holds the comment, which is positioned at its start.</returns>
    internal static MemoryStream GetComment(Stream stream)
    {
        var data = ReadAll(stream);
        var position = HeaderLength + ScreenDescriptorLength;
        if (data.Length <= position)
        {
            throw new InvalidOperationException(IsfMessages.OperationFailed);
        }

        position += ColorTableLength(data[ScreenPackedIndex]);
        var comment = new MemoryStream();
        while (position < data.Length && data[position] != Trailer)
        {
            position = data[position] switch
            {
                ExtensionIntroducer => ReadExtension(data, position, comment),
                ImageSeparator => SkipImage(data, position),
                _ => throw new InvalidOperationException(IsfMessages.OperationFailed),
            };
        }

        if (comment.Length == 0)
        {
            throw new InvalidOperationException(IsfMessages.OperationFailed);
        }

        comment.Position = 0;
        return comment;
    }

    /// <summary>Reads a stream to its end.</summary>
    /// <param name="stream">The stream to read.</param>
    /// <returns>The bytes of the stream.</returns>
    private static byte[] ReadAll(Stream stream)
    {
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    /// <summary>Gets the number of bytes of a color table.</summary>
    /// <param name="packed">The packed field that describes the table.</param>
    /// <returns>The number of bytes, which is zero when there is no table.</returns>
    private static int ColorTableLength(byte packed) =>
        (packed & ColorTableFlag) == 0 ? 0 : ColorEntryLength << ((packed & ColorTableSizeMask) + 1);

    /// <summary>Reads an extension block and keeps the data of a comment.</summary>
    /// <param name="data">The bytes of the image.</param>
    /// <param name="position">The index of the introducer of the extension.</param>
    /// <param name="comment">Receives the data of a comment.</param>
    /// <returns>The index of the byte after the extension.</returns>
    private static int ReadExtension(byte[] data, int position, MemoryStream comment)
    {
        var isComment = position + 1 < data.Length && data[position + 1] == CommentLabel;
        position += ExtensionHeaderLength;
        while (position < data.Length && data[position] != 0)
        {
            var length = data[position];
            if (position + 1 + length > data.Length)
            {
                throw new InvalidOperationException(IsfMessages.OperationFailed);
            }

            if (isComment)
            {
                comment.Write(data, position + 1, length);
            }

            position += 1 + length;
        }

        return position + 1;
    }

    /// <summary>Skips an image block.</summary>
    /// <param name="data">The bytes of the image.</param>
    /// <param name="position">The index of the separator of the image.</param>
    /// <returns>The index of the byte after the image.</returns>
    private static int SkipImage(byte[] data, int position)
    {
        var packedIndex = position + ImageDescriptorLength;
        if (packedIndex >= data.Length)
        {
            throw new InvalidOperationException(IsfMessages.OperationFailed);
        }

        position = packedIndex + 1 + ColorTableLength(data[packedIndex]) + 1;
        while (position < data.Length && data[position] != 0)
        {
            position += 1 + data[position];
        }

        return position + 1;
    }
}
