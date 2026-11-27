// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.FFmpeg;

/// <summary>The unmanaged callbacks and the reads and seeks behind them.</summary>
internal sealed unsafe partial class NetworkSource
{
    /// <summary>FFmpeg's end-of-file error.</summary>
    private const int EndOfFile = -0x20464F45;

    /// <summary>FFmpeg's error for work that was cancelled.</summary>
    private const int Exit = -0x54495845;

    /// <summary>The input/output error code.</summary>
    private const int IoError = -5;

    /// <summary>The invalid argument error code.</summary>
    private const int InvalidArgument = -22;

    /// <summary>The seek request that asks for the length of the source.</summary>
    private const int SeekSize = 0x10000;

    /// <summary>The seek flag that asks for an exact position.</summary>
    private const int SeekForce = 0x20000;

    /// <summary>The seek origin that is the start of the source.</summary>
    private const int SeekSet = 0;

    /// <summary>The seek origin that is the current position.</summary>
    private const int SeekCurrent = 1;

    /// <summary>The seek origin that is the end of the source.</summary>
    private const int SeekEnd = 2;

    /// <summary>Gets the address of the read callback.</summary>
    private static nint ReadAddress => (nint)(delegate* unmanaged[Cdecl]<nint, byte*, int, int>)&ReadCallback;

    /// <summary>Gets the address of the seek callback.</summary>
    private static nint SeekAddress => (nint)(delegate* unmanaged[Cdecl]<nint, long, int, long>)&SeekCallback;

    /// <summary>Called by FFmpeg to read bytes.</summary>
    /// <param name="opaque">The handle of the source.</param>
    /// <param name="buffer">The destination.</param>
    /// <param name="size">The capacity of the destination.</param>
    /// <returns>The bytes read or a negative error.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int ReadCallback(nint opaque, byte* buffer, int size) => ((NetworkSource)GCHandle.FromIntPtr(opaque).Target!).Read(buffer, size);

    /// <summary>Called by FFmpeg to seek.</summary>
    /// <param name="opaque">The handle of the source.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="whence">The origin, possibly with flags.</param>
    /// <returns>The new position, the length, or a negative error.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static long SeekCallback(nint opaque, long offset, int whence) => ((NetworkSource)GCHandle.FromIntPtr(opaque).Target!).Seek(offset, whence);

    /// <summary>Reads the next bytes, reconnecting at the current position when the response was dropped.</summary>
    /// <param name="buffer">The destination.</param>
    /// <param name="size">The capacity of the destination.</param>
    /// <returns>The bytes read or a negative error.</returns>
    private int Read(byte* buffer, int size)
    {
        BeginOperation();
        try
        {
            var body = _body ?? Connect(_position);
            if (body is null)
            {
                return EndOfFile;
            }

            var count = body.Read(_scratch.AsSpan(0, Math.Min(size, _scratch.Length)));
            if (count == 0)
            {
                return EndOfFile;
            }

            new ReadOnlySpan<byte>(_scratch, 0, count).CopyTo(new(buffer, count));
            _position += count;
            NoteProgress();
            return count;
        }
        catch (Exception error) when (IsTransportFailure(error))
        {
            DropResponse();
            return _interrupt.Interrupted ? Exit : IoError;
        }
        finally
        {
            EndOperation();
        }
    }

    /// <summary>Moves the read position; the next read requests the source from there.</summary>
    /// <param name="offset">The offset.</param>
    /// <param name="whence">The origin, possibly with flags.</param>
    /// <returns>The new position, the length, or a negative error.</returns>
    private long Seek(long offset, int whence)
    {
        if ((whence & SeekSize) != 0)
        {
            return _length;
        }

        var target = (whence & ~SeekForce) switch
        {
            SeekSet => offset,
            SeekCurrent => _position + offset,
            SeekEnd when _length >= 0 => _length + offset,
            _ => -1,
        };
        if (target < 0)
        {
            return InvalidArgument;
        }

        if (target != _position)
        {
            DropResponse();
            _position = target;
        }

        return target;
    }
}
