// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Audio;

/// <summary>A single-producer, single-consumer ring of float samples between the decode worker and the audio thread.</summary>
internal sealed class AudioRing
{
    /// <summary>The smallest ring in frames.</summary>
    private const int MinimumFrames = 1024;

    /// <summary>The milliseconds in a second.</summary>
    private const int MillisecondsPerSecond = 1000;

    /// <summary>The volume before the owner sets one.</summary>
    private const float DefaultVolume = 0.5F;

    /// <summary>The sample storage.</summary>
    private readonly float[] _samples;

    /// <summary>The total samples ever read.</summary>
    private long _read;

    /// <summary>The total samples ever written.</summary>
    private long _written;

    /// <summary>The total frames handed to the device.</summary>
    private long _consumed;

    /// <summary>The number of callbacks that ran short.</summary>
    private long _underruns;

    /// <summary>The device latency in frames.</summary>
    private long _latency;

    /// <summary>The frames in the latest device period.</summary>
    private long _periodFrames;

    /// <summary>The volume as float bits.</summary>
    private int _volumeBits = BitConverter.SingleToInt32Bits(DefaultVolume);

    /// <summary>The balance as float bits.</summary>
    private int _balanceBits;

    /// <summary>Whether output is muted.</summary>
    private int _muted;

    /// <summary>Initializes a new instance of the <see cref="AudioRing"/> class.</summary>
    /// <param name="rate">The sample rate.</param>
    /// <param name="channels">The channel count.</param>
    /// <param name="milliseconds">The ring length in milliseconds.</param>
    internal AudioRing(int rate, int channels, int milliseconds)
    {
        Rate = rate;
        Channels = channels;
        var frames = Math.Max((long)rate * milliseconds / MillisecondsPerSecond, MinimumFrames);
        _samples = new float[checked((int)frames * channels)];
    }

    /// <summary>Gets the sample rate.</summary>
    internal int Rate { get; }

    /// <summary>Gets the channel count.</summary>
    internal int Channels { get; }

    /// <summary>Gets the frames the device has consumed since the last clear.</summary>
    internal long Consumed => Volatile.Read(ref _consumed);

    /// <summary>Gets the number of device periods that ran out of samples.</summary>
    internal long Underruns => Volatile.Read(ref _underruns);

    /// <summary>Gets the device latency in frames.</summary>
    internal long Latency => Volatile.Read(ref _latency);

    /// <summary>Gets the frames in the latest device period.</summary>
    internal long PeriodFrames => Volatile.Read(ref _periodFrames);

    /// <summary>Gets or sets a value indicating whether the device is playing.</summary>
    internal bool Active
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, value);
    }

    /// <summary>Gets or sets a value indicating whether the device failed.</summary>
    internal bool Failed
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, value);
    }

    /// <summary>Gets the whole frames waiting to be played.</summary>
    internal long Queued => (Volatile.Read(ref _written) - Volatile.Read(ref _read)) / Channels;

    /// <summary>Gets the free space in samples.</summary>
    internal int Available => (int)(_samples.Length - (Volatile.Read(ref _written) - Volatile.Read(ref _read)));

    /// <summary>Gets the total capacity in samples.</summary>
    internal int Capacity => _samples.Length;

    /// <summary>Appends samples if they all fit.</summary>
    /// <param name="samples">The samples.</param>
    /// <returns>Whether they fit.</returns>
    internal bool Push(ReadOnlySpan<float> samples)
    {
        if (samples.Length > Available)
        {
            return false;
        }

        var start = _written;
        for (var i = 0; i < samples.Length; i++)
        {
            _samples[(int)((start + i) % _samples.Length)] = samples[i];
        }

        Volatile.Write(ref _written, start + samples.Length);
        return true;
    }

    /// <summary>Discards queued samples and resets the position counter. Call only while the device is paused.</summary>
    internal void Clear()
    {
        Volatile.Write(ref _read, Volatile.Read(ref _written));
        Volatile.Write(ref _consumed, 0);
    }

    /// <summary>Sets volume, balance and mute.</summary>
    /// <param name="volume">The volume from zero through one.</param>
    /// <param name="balance">The balance from minus one (left) through one (right).</param>
    /// <param name="muted">Whether output is muted.</param>
    internal void Mix(double volume, double balance, bool muted)
    {
        Volatile.Write(ref _volumeBits, BitConverter.SingleToInt32Bits((float)volume));
        Volatile.Write(ref _balanceBits, BitConverter.SingleToInt32Bits((float)balance));
        Volatile.Write(ref _muted, muted ? 1 : 0);
    }

    /// <summary>Records the device latency.</summary>
    /// <param name="frames">The latency in frames.</param>
    internal void SetLatency(long frames) => Volatile.Write(ref _latency, frames);

    /// <summary>Fills a device buffer from the ring, applying volume and balance and padding with silence.</summary>
    /// <param name="output">The interleaved device buffer.</param>
    internal void Render(Span<float> output)
    {
        Volatile.Write(ref _periodFrames, output.Length / Channels);
        if (!Active)
        {
            output.Clear();
            return;
        }

        var start = Volatile.Read(ref _read);
        var available = (int)Math.Min(Volatile.Read(ref _written) - start, output.Length);
        available -= available % Channels;
        var volume = Volatile.Read(ref _muted) != 0 ? 0F : BitConverter.Int32BitsToSingle(Volatile.Read(ref _volumeBits));
        var balance = BitConverter.Int32BitsToSingle(Volatile.Read(ref _balanceBits));
        for (var n = 0; n < output.Length; n++)
        {
            var sample = n < available ? _samples[(int)((start + n) % _samples.Length)] : 0F;
            output[n] = Math.Clamp(sample * volume * ChannelGain(n % Channels, balance), -1F, 1F);
        }

        Volatile.Write(ref _read, start + available);
        _ = Interlocked.Add(ref _consumed, available / Channels);
        _ = Interlocked.Add(ref _underruns, available < output.Length ? 1 : 0);
    }

    /// <summary>Computes the balance gain for one channel.</summary>
    /// <param name="channel">The channel index.</param>
    /// <param name="balance">The balance.</param>
    /// <returns>The gain.</returns>
    private static float ChannelGain(int channel, float balance) => channel switch
    {
        0 => 1F - Math.Max(balance, 0F),
        1 => 1F + Math.Min(balance, 0F),
        _ => 1F,
    };
}
