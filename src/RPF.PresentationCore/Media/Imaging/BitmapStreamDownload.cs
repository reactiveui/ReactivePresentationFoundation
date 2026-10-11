// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Imaging/BitmapDownload.cs.
using System.Buffers;

namespace System.Windows.Media.Imaging;

/// <summary>Reads a caller stream that cannot seek off the dispatcher thread, as WPF's <c>BitmapDownload</c> does for a late-bound decoder.</summary>
internal static class BitmapStreamDownload
{
    /// <summary>The percentage reported when a stream of unknown length has been read.</summary>
    internal const int CompletePercent = 100;

    /// <summary>The maximum encoded payload accepted by the portable decoders.</summary>
    private const int MaximumEncodedBytes = 32 * 1024 * 1024;

    /// <summary>The size of one read.</summary>
    private const int ReadSize = 81_920;

    /// <summary>Starts reading a stream on the thread pool.</summary>
    /// <param name="stream">The stream; it is closed when it has been read, as WPF closes it.</param>
    /// <param name="completed">Receives the result on a thread-pool thread.</param>
    internal static void Start(Stream stream, Action<Result> completed) =>
        _ = Task.Factory.StartNew(
            static state =>
            {
                var (source, callback) = ((Stream, Action<Result>))state!;
                callback(Read(source));
            },
            (stream, completed),
            CancellationToken.None,
            TaskCreationOptions.DenyChildAttach,
            TaskScheduler.Default);

    /// <summary>Reads a stream to its end.</summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The bytes read and the failure, if any.</returns>
    internal static Result Read(Stream stream)
    {
        if (!stream.CanRead)
        {
            // Stream.BeginRead throws before any read in WPF's download thread, which reports the failure and leaves the stream open.
            return new([], new NotSupportedException("Stream does not support reading."), false);
        }

        using var output = new MemoryStream();
        var buffer = ArrayPool<byte>.Shared.Rent(ReadSize);
        Exception? error = null;
        var readFailed = false;
        try
        {
            int read;
            while ((read = stream.Read(buffer, 0, ReadSize)) != 0)
            {
                if (output.Length > MaximumEncodedBytes - read)
                {
                    error = new FormatException("The bitmap payload exceeds the portable decoder limit.");
                    break;
                }

                output.Write(buffer, 0, read);
            }
        }
        catch (Exception exception)
        {
            // WPF's BitmapDownload.ReadCallback reports any failure of EndRead and then hands the bytes read so far to the decoder.
            error = exception;
            readFailed = true;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        stream.Dispose();
        return new(output.ToArray(), error, readFailed);
    }

    /// <summary>The outcome of reading a stream.</summary>
    /// <param name="Bytes">The bytes read, which are partial when the read failed.</param>
    /// <param name="Error">The failure, or null when the stream was read to its end.</param>
    /// <param name="ReadFailed">Whether the stream itself failed, after which WPF still decodes the partial bytes.</param>
    internal readonly record struct Result(byte[] Bytes, Exception? Error, bool ReadFailed);
}
