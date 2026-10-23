// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;

namespace RPF.Media.Rust.Audio.CoreAudio;

/// <summary>Plays audio through an AudioToolbox output queue with a small pool of buffers.</summary>
internal sealed unsafe class CoreAudioSink : IAudioSink
{
    /// <summary>The four-character code 'lpcm' for linear PCM.</summary>
    private const uint LinearPcm = 0x6C70636D;

    /// <summary>The flags for packed 32-bit float samples (kAudioFormatFlagIsFloat | kAudioFormatFlagIsPacked).</summary>
    private const uint FloatPacked = 9;

    /// <summary>The stream rate.</summary>
    private const int StreamRate = 48_000;

    /// <summary>The stream channel count.</summary>
    private const int StreamChannels = 2;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The number of buffers.</summary>
    private const int BufferCount = 4;

    /// <summary>The bytes of a frame.</summary>
    private const int FrameBytes = StreamChannels * sizeof(float);

    /// <summary>The offset of AudioQueueBuffer.mAudioData.</summary>
    private const int DataOffset = 8;

    /// <summary>The offset of AudioQueueBuffer.mAudioDataByteSize.</summary>
    private const int SizeOffset = 16;

    /// <summary>The longest wait for a free buffer, in milliseconds.</summary>
    private const int FreeBufferTimeoutMilliseconds = 2000;

    /// <summary>The buffers the callback has returned.</summary>
    private readonly ConcurrentQueue<nint> _free = new();

    /// <summary>Counts the free buffers.</summary>
    private readonly SemaphoreSlim _available = new(0);

    /// <summary>The audio queue.</summary>
    private readonly AudioQueueHandle _queue;

    /// <summary>The handle the callback uses to find this object.</summary>
    private GCHandle _self;

    /// <summary>The bytes allocated per buffer.</summary>
    private int _bufferBytes;

    /// <summary>Whether the queue was started.</summary>
    private bool _started;

    /// <summary>Initializes a new instance of the <see cref="CoreAudioSink"/> class.</summary>
    /// <exception cref="InvalidOperationException">No output device is available.</exception>
    internal CoreAudioSink()
    {
        _self = GCHandle.Alloc(this);
        StreamDescription format = new()
        {
            SampleRate = StreamRate,
            FormatId = LinearPcm,
            FormatFlags = FloatPacked,
            BytesPerPacket = FrameBytes,
            FramesPerPacket = 1,
            BytesPerFrame = FrameBytes,
            ChannelsPerFrame = StreamChannels,
            BitsPerChannel = sizeof(float) * BitsPerByte,
        };
        nint queue;
        var callback = (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&BufferFinished;
        if (UnsafeNativeMethods.NewOutput(&format, callback, GCHandle.ToIntPtr(_self), 0, 0, 0, &queue) != 0)
        {
            _self.Free();
            throw new InvalidOperationException("No desktop audio output device");
        }

        _queue = new(queue);
    }

    /// <inheritdoc />
    public int Rate => StreamRate;

    /// <inheritdoc />
    public int Channels => StreamChannels;

    /// <inheritdoc />
    public double LatencySeconds => (double)(BufferCount * _bufferBytes) / (StreamRate * FrameBytes);

    /// <inheritdoc />
    public void Write(ReadOnlySpan<float> interleaved)
    {
        var bytes = interleaved.Length * sizeof(float);
        EnsureBuffers(bytes);
        if (!_available.Wait(FreeBufferTimeoutMilliseconds) || !_free.TryDequeue(out var buffer))
        {
            throw new InvalidOperationException("Desktop audio device stopped consuming samples");
        }

        Span<float> target = new((void*)*(nint*)(buffer + DataOffset), interleaved.Length);
        interleaved.CopyTo(target);
        *(uint*)(buffer + SizeOffset) = (uint)bytes;
        if (UnsafeNativeMethods.EnqueueBuffer(_queue.Pointer, buffer, 0, 0) != 0)
        {
            throw new InvalidOperationException("Cannot write desktop audio");
        }

        _started = _started || UnsafeNativeMethods.Start(_queue.Pointer, 0) == 0;
    }

    /// <inheritdoc />
    public void Flush() => _ = UnsafeNativeMethods.Reset(_queue.Pointer);

    /// <inheritdoc />
    public void Dispose()
    {
        _queue.Dispose();
        if (_self.IsAllocated)
        {
            _self.Free();
        }

        _available.Dispose();
    }

    /// <summary>Called by AudioToolbox when a buffer finished playing.</summary>
    /// <param name="userData">The pointer to this sink.</param>
    /// <param name="queue">The queue.</param>
    /// <param name="buffer">The buffer that finished.</param>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void BufferFinished(nint userData, nint queue, nint buffer)
    {
        var sink = (CoreAudioSink)GCHandle.FromIntPtr(userData).Target!;
        sink._free.Enqueue(buffer);
        _ = sink._available.Release();
    }

    /// <summary>Allocates the buffers on first use and marks them free.</summary>
    /// <param name="bytes">The bytes per write.</param>
    private void EnsureBuffers(int bytes)
    {
        if (_bufferBytes != 0)
        {
            return;
        }

        _bufferBytes = bytes;
        for (var i = 0; i < BufferCount; i++)
        {
            nint buffer;
            if (UnsafeNativeMethods.AllocateBuffer(_queue.Pointer, (uint)bytes, &buffer) != 0)
            {
                throw new InvalidOperationException("Cannot allocate desktop audio buffer");
            }

            _free.Enqueue(buffer);
            _ = _available.Release();
        }
    }
}
