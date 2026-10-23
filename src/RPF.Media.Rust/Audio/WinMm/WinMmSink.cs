// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Audio.WinMm;

/// <summary>Plays audio through the Windows multimedia waveform API with a small ring of queued buffers.</summary>
internal sealed unsafe class WinMmSink : IAudioSink
{
    /// <summary>The WAVE_FORMAT_IEEE_FLOAT tag.</summary>
    private const ushort FloatFormat = 3;

    /// <summary>The WAVE_MAPPER device identifier.</summary>
    private const uint DefaultDevice = 0xFFFFFFFF;

    /// <summary>The stream rate.</summary>
    private const int StreamRate = 48_000;

    /// <summary>The stream channel count.</summary>
    private const int StreamChannels = 2;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The number of queued buffers.</summary>
    private const int BufferCount = 4;

    /// <summary>The bytes of one WAVEHDR on 64-bit Windows.</summary>
    private const int HeaderBytes = 48;

    /// <summary>The offset of WAVEHDR.dwBufferLength.</summary>
    private const int LengthOffset = 8;

    /// <summary>The offset of WAVEHDR.dwFlags.</summary>
    private const int FlagsOffset = 24;

    /// <summary>The WHDR_DONE flag.</summary>
    private const uint Done = 1;

    /// <summary>The longest wait for a free buffer, in milliseconds.</summary>
    private const int FreeBufferTimeoutMilliseconds = 2000;

    /// <summary>The time between checks for a finished buffer, in milliseconds.</summary>
    private const int PollMilliseconds = 2;

    /// <summary>Waits between polls for a free buffer.</summary>
    private readonly ManualResetEventSlim _tick = new(false);

    /// <summary>The device.</summary>
    private readonly WaveOutHandle _device;

    /// <summary>The native memory holding the headers and audio data.</summary>
    private nint _memory;

    /// <summary>The bytes of audio per buffer.</summary>
    private int _bufferBytes;

    /// <summary>The index of the next buffer to fill.</summary>
    private int _next;

    /// <summary>Initializes a new instance of the <see cref="WinMmSink"/> class.</summary>
    /// <exception cref="InvalidOperationException">No output device is available.</exception>
    internal WinMmSink()
    {
        var blockAlign = (ushort)(StreamChannels * sizeof(float));
        WaveFormat format = new()
        {
            FormatTag = FloatFormat,
            Channels = StreamChannels,
            SamplesPerSecond = StreamRate,
            AverageBytesPerSecond = (uint)(StreamRate * blockAlign),
            BlockAlign = blockAlign,
            BitsPerSample = sizeof(float) * BitsPerByte,
        };
        nint device;
        if (UnsafeNativeMethods.Open(&device, DefaultDevice, &format, 0, 0, 0) != 0)
        {
            throw new InvalidOperationException("No desktop audio output device");
        }

        _device = new(device);
    }

    /// <inheritdoc />
    public int Rate => StreamRate;

    /// <inheritdoc />
    public int Channels => StreamChannels;

    /// <inheritdoc />
    public double LatencySeconds => _bufferBytes == 0 ? 0 : (double)(BufferCount * _bufferBytes) / (StreamRate * StreamChannels * sizeof(float));

    /// <inheritdoc />
    public void Write(ReadOnlySpan<float> interleaved)
    {
        var bytes = interleaved.Length * sizeof(float);
        EnsureBuffers(bytes);
        var header = WaitForFreeBuffer();
        Span<float> target = new((void*)DataOf(header), interleaved.Length);
        interleaved.CopyTo(target);
        *(uint*)(header + LengthOffset) = (uint)bytes;
        *(uint*)(header + FlagsOffset) &= ~Done;
        if (UnsafeNativeMethods.Write(_device.Pointer, header, HeaderBytes) == 0)
        {
            return;
        }

        throw new InvalidOperationException("Cannot write desktop audio");
    }

    /// <inheritdoc />
    public void Flush() => _ = UnsafeNativeMethods.Reset(_device.Pointer);

    /// <inheritdoc />
    public void Dispose()
    {
        _ = UnsafeNativeMethods.Reset(_device.Pointer);
        for (var i = 0; _memory != 0 && i < BufferCount; i++)
        {
            _ = UnsafeNativeMethods.Unprepare(_device.Pointer, _memory + (i * HeaderBytes), HeaderBytes);
        }

        _device.Dispose();
        NativeMemory.Free((void*)_memory);
        _memory = 0;
        _tick.Dispose();
    }

    /// <summary>Gets the audio data address of a header.</summary>
    /// <param name="header">The header address.</param>
    /// <returns>The address of the sample bytes.</returns>
    private static nint DataOf(nint header) => *(nint*)header;

    /// <summary>Allocates and prepares the buffers on first use.</summary>
    /// <param name="bytes">The bytes per write.</param>
    private void EnsureBuffers(int bytes)
    {
        if (_memory != 0)
        {
            return;
        }

        _bufferBytes = bytes;
        _memory = (nint)NativeMemory.AllocZeroed((nuint)(BufferCount * (HeaderBytes + bytes)));
        for (var i = 0; i < BufferCount; i++)
        {
            var header = _memory + (i * HeaderBytes);
            *(nint*)header = _memory + (BufferCount * HeaderBytes) + (i * bytes);
            *(uint*)(header + LengthOffset) = (uint)bytes;
            if (UnsafeNativeMethods.Prepare(_device.Pointer, header, HeaderBytes) != 0)
            {
                throw new InvalidOperationException("Cannot prepare desktop audio buffer");
            }

            *(uint*)(header + FlagsOffset) |= Done;
        }
    }

    /// <summary>Waits until the next buffer has finished playing.</summary>
    /// <returns>The header address.</returns>
    private nint WaitForFreeBuffer()
    {
        var header = _memory + (_next * HeaderBytes);
        var deadline = Environment.TickCount64 + FreeBufferTimeoutMilliseconds;
        while ((*(uint*)(header + FlagsOffset) & Done) == 0)
        {
            if (Environment.TickCount64 > deadline)
            {
                throw new InvalidOperationException("Desktop audio device stopped consuming samples");
            }

            _ = _tick.Wait(PollMilliseconds);
        }

        _next = (_next + 1) % BufferCount;
        return header;
    }
}
