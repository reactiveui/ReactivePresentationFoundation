// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Audio.Pulse;

/// <summary>Plays audio through the PulseAudio simple API.</summary>
internal sealed unsafe class PulseSink : IAudioSink
{
    /// <summary>The PA_STREAM_PLAYBACK direction.</summary>
    private const int Playback = 1;

    /// <summary>The PA_SAMPLE_FLOAT32LE format.</summary>
    private const int Float32LittleEndian = 5;

    /// <summary>The stream rate; the server converts to the device rate.</summary>
    private const uint StreamRate = 48_000;

    /// <summary>The stream channel count.</summary>
    private const int StreamChannels = 2;

    /// <summary>The target buffer length in milliseconds.</summary>
    private const int TargetMilliseconds = 100;

    /// <summary>The microseconds in a second.</summary>
    private const double MicrosecondsPerSecond = 1_000_000;

    /// <summary>The milliseconds in a second.</summary>
    private const int MillisecondsPerSecond = 1000;

    /// <summary>The PulseAudio value that means "use the server default" for a buffer attribute.</summary>
    private const uint ServerDefault = uint.MaxValue;

    /// <summary>The PulseAudio stream.</summary>
    private readonly PulseStreamHandle _stream;

    /// <summary>Initializes a new instance of the <see cref="PulseSink"/> class.</summary>
    /// <exception cref="InvalidOperationException">The server refused the stream.</exception>
    internal PulseSink()
    {
        var spec = new SampleSpec { Format = Float32LittleEndian, Rate = StreamRate, Channels = StreamChannels };
        var bytesPerSecond = StreamRate * StreamChannels * sizeof(float);
        var attributes = new BufferAttributes
        {
            MaximumLength = ServerDefault,
            TargetLength = bytesPerSecond * TargetMilliseconds / MillisecondsPerSecond,
            PreBuffer = ServerDefault,
            MinimumRequest = ServerDefault,
            FragmentSize = ServerDefault,
        };
        var error = 0;
        var stream = UnsafeNativeMethods.Create(null, "RPF", Playback, null, "Media", &spec, 0, &attributes, &error);
        if (stream == 0)
        {
            throw new InvalidOperationException($"PulseAudio refused the stream (error {error})");
        }

        _stream = new(stream);
    }

    /// <inheritdoc />
    public int Rate => (int)StreamRate;

    /// <inheritdoc />
    public int Channels => StreamChannels;

    /// <inheritdoc />
    public double LatencySeconds
    {
        get
        {
            var error = 0;
            var microseconds = UnsafeNativeMethods.GetLatency(_stream.Pointer, &error);
            return microseconds == ulong.MaxValue ? 0 : microseconds / MicrosecondsPerSecond;
        }
    }

    /// <inheritdoc />
    public void Write(ReadOnlySpan<float> interleaved)
    {
        var error = 0;
        int result;
        fixed (float* data = interleaved)
        {
            result = UnsafeNativeMethods.Write(_stream.Pointer, data, (nuint)(interleaved.Length * sizeof(float)), &error);
        }

        if (result >= 0)
        {
            return;
        }

        throw new InvalidOperationException($"PulseAudio write failed (error {error})");
    }

    /// <inheritdoc />
    public void Flush()
    {
        var error = 0;
        _ = UnsafeNativeMethods.Flush(_stream.Pointer, &error);
    }

    /// <inheritdoc />
    public void Dispose() => _stream.Dispose();
}
