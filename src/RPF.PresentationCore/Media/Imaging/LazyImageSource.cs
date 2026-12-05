// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Imaging/BitmapDecoder.cs.
using System.Buffers;

namespace System.Windows.Media.Imaging;

/// <summary>Holds the encoded bytes of a bitmap image, or the stream they are read from, until its pixels are decoded on first use.</summary>
/// <remarks>
/// As in WPF (<c>BitmapDecoder.GetIStreamFromStream</c>), a stream that cannot seek, or that is read-only and at most 1 MiB, is read into memory when the source is created
/// and is not used again; any other stream, and a file larger than that, is read on first use, so the caller has to keep it open until then.
/// </remarks>
internal sealed class LazyImageSource
{
    /// <summary>The size of the first prefix that is read to find the header, 64 KiB.</summary>
    private const int FirstPrefixSize = 65_536;

    /// <summary>The largest prefix that is read to find the header, 16 MiB.</summary>
    private const int LargestPrefixSize = 16_777_216;

    /// <summary>The factor by which the prefix grows while the header is incomplete.</summary>
    private const int PrefixGrowth = 2;

    /// <summary>The longest read-only stream that is read into memory at once, 1 MiB, as WPF does.</summary>
    private const int SmallStreamLength = 1_048_576;

    /// <summary>Whether the stream belongs to the source and is closed with it.</summary>
    private readonly bool _ownsStream;

    /// <summary>The position of the first byte of the image in the stream.</summary>
    private readonly long _start;

    /// <summary>The stream the bytes are read from, or null when they are in memory or the source was released.</summary>
    private Stream? _stream;

    /// <summary>The encoded bytes, once they are in memory.</summary>
    private byte[]? _bytes;

    /// <summary>Initializes a new instance of the <see cref="LazyImageSource"/> class for bytes in memory.</summary>
    /// <param name="bytes">The encoded image.</param>
    private LazyImageSource(byte[] bytes) => _bytes = bytes;

    /// <summary>Initializes a new instance of the <see cref="LazyImageSource"/> class for a stream that is read on first use.</summary>
    /// <param name="stream">The stream, positioned at the first byte of the image.</param>
    /// <param name="ownsStream">Whether the stream is closed when the source releases it.</param>
    private LazyImageSource(Stream stream, bool ownsStream)
    {
        _stream = stream;
        _ownsStream = ownsStream;
        _start = stream.Position;
    }

    /// <summary>Creates a source over bytes that are already in memory.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The source.</returns>
    internal static LazyImageSource FromBytes(byte[] bytes) => new(bytes);

    /// <summary>Creates a source over a stream.</summary>
    /// <param name="stream">The stream, positioned at the first byte of the image.</param>
    /// <param name="retain">Whether the stream may be kept open for a later read; when false its bytes are read now.</param>
    /// <param name="ownsStream">Whether the stream is closed when its bytes were read or the source is released.</param>
    /// <returns>The source.</returns>
    internal static LazyImageSource FromStream(Stream stream, bool retain, bool ownsStream)
    {
        if (retain && stream.CanSeek && (stream.CanWrite || stream.Length > SmallStreamLength))
        {
            return new(stream, ownsStream);
        }

        try
        {
            return new(ReadToEnd(stream));
        }
        finally
        {
            if (ownsStream)
            {
                stream.Dispose();
            }
        }
    }

    /// <summary>Reads the header of the image without reading its pixels.</summary>
    /// <param name="header">The header, when the result is <see cref="ImageHeaderStatus.Ready"/>.</param>
    /// <returns>Whether the header was read, belongs to an unsupported container or is damaged.</returns>
    internal ImageHeaderStatus TryReadHeader(out ImageHeader? header)
    {
        if (_bytes is { } memory)
        {
            return ImageHeaderProbe.TryRead(memory, true, out header);
        }

        var stream = _stream ?? throw new ObjectDisposedException(nameof(LazyImageSource));
        int capacity = FirstPrefixSize;
        while (true)
        {
            stream.Position = _start;
            var prefix = ArrayPool<byte>.Shared.Rent(capacity);
            try
            {
                int length = ReadPrefix(stream, prefix, capacity);
                bool complete = length < capacity;
                var status = ImageHeaderProbe.TryRead(prefix.AsSpan(0, length), complete, out header);
                if (status != ImageHeaderStatus.NeedMore || complete || capacity >= LargestPrefixSize)
                {
                    stream.Position = _start;
                    return status == ImageHeaderStatus.NeedMore ? ImageHeaderStatus.Unsupported : status;
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(prefix);
            }

            capacity *= PrefixGrowth;
        }
    }

    /// <summary>Reads all the encoded bytes and releases the stream.</summary>
    /// <returns>The encoded image.</returns>
    /// <exception cref="ObjectDisposedException">The stream was closed by its owner before the bytes were read.</exception>
    internal byte[] Take()
    {
        if (_bytes is { } memory)
        {
            return memory;
        }

        var stream = _stream ?? throw new ObjectDisposedException(nameof(LazyImageSource));
        stream.Position = _start;
        _bytes = ReadToEnd(stream);
        Release();
        return _bytes;
    }

    /// <summary>Closes the stream when the source owns it and forgets it.</summary>
    internal void Release()
    {
        var stream = _stream;
        _stream = null;
        if (_ownsStream)
        {
            stream?.Dispose();
        }
    }

    /// <summary>Reads a stream from its current position to its end.</summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The bytes.</returns>
    private static byte[] ReadToEnd(Stream stream)
    {
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// <summary>Reads up to a number of bytes, fewer only at the end of the stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="count">The number of bytes to read.</param>
    /// <returns>The number of bytes read.</returns>
    private static int ReadPrefix(Stream stream, byte[] buffer, int count)
    {
        int total = 0;
        while (total < count)
        {
            int read = stream.Read(buffer, total, count - total);
            if (read == 0)
            {
                break;
            }

            total += read;
        }

        return total;
    }
}
