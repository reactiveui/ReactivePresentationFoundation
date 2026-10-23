// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Audio;

/// <summary>Plays a ring of samples on the desktop audio device from a dedicated thread.</summary>
internal sealed class AudioOutput : IDisposable
{
    /// <summary>The length of one device write in milliseconds.</summary>
    private const int PeriodMilliseconds = 20;

    /// <summary>The milliseconds in a second.</summary>
    private const int MillisecondsPerSecond = 1000;

    /// <summary>The time the audio thread sleeps between checks while paused, in milliseconds.</summary>
    private const int PausedPollMilliseconds = 10;

    /// <summary>The time a pause waits for the audio thread to stop touching the device.</summary>
    private const int QuiesceMilliseconds = 2000;

    /// <summary>The device.</summary>
    private readonly IAudioSink _sink;

    /// <summary>Held by the audio thread while it renders and writes, so a pause can wait for it.</summary>
    private readonly object _gate = new();

    /// <summary>Wakes the audio thread when playback starts or the output closes.</summary>
    private readonly ManualResetEventSlim _wake = new(false);

    /// <summary>The audio thread.</summary>
    private readonly Thread _thread;

    /// <summary>Whether the output was disposed.</summary>
    private volatile bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="AudioOutput"/> class.</summary>
    /// <param name="sink">The opened device.</param>
    /// <param name="milliseconds">The ring length in milliseconds.</param>
    private AudioOutput(IAudioSink sink, int milliseconds)
    {
        _sink = sink;
        Ring = new(sink.Rate, sink.Channels, milliseconds);
        _thread = new(Run) { IsBackground = true, Name = "rpf-media-audio" };
        _thread.Start();
    }

    /// <summary>Gets the ring the decode worker fills.</summary>
    internal AudioRing Ring { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        _disposed = true;
        Ring.Active = false;
        _wake.Set();
        _ = _thread.Join(QuiesceMilliseconds);
        _sink.Dispose();
        _wake.Dispose();
    }

    /// <summary>Opens the default desktop audio device.</summary>
    /// <param name="milliseconds">The ring length in milliseconds.</param>
    /// <returns>The output.</returns>
    /// <exception cref="InvalidOperationException">No audio device could be opened.</exception>
    internal static AudioOutput Open(int milliseconds) => new(AudioSinkFactory.Open(), milliseconds);

    /// <summary>Starts playback.</summary>
    internal void Play()
    {
        Ring.Active = true;
        _wake.Set();
    }

    /// <summary>Stops playback and discards audio the device queued.</summary>
    /// <exception cref="InvalidOperationException">The audio thread did not stop in time.</exception>
    internal void Pause()
    {
        Ring.Active = false;
        if (!Monitor.TryEnter(_gate, QuiesceMilliseconds))
        {
            throw new InvalidOperationException("Desktop audio callback did not quiesce");
        }

        try
        {
            _sink.Flush();
        }
        finally
        {
            Monitor.Exit(_gate);
        }
    }

    /// <summary>The audio thread: render a period, write it, repeat while playing.</summary>
    private void Run()
    {
        var frames = Ring.Rate * PeriodMilliseconds / MillisecondsPerSecond;
        var buffer = new float[frames * Ring.Channels];
        while (!_disposed)
        {
            if (!Ring.Active)
            {
                _ = _wake.Wait(PausedPollMilliseconds);
                _wake.Reset();
                continue;
            }

            RenderPeriod(buffer, frames);
        }
    }

    /// <summary>Renders and writes one period, marking the output failed if the device throws.</summary>
    /// <param name="buffer">The period buffer.</param>
    /// <param name="frames">The frames in a period.</param>
    private void RenderPeriod(float[] buffer, int frames)
    {
        try
        {
            lock (_gate)
            {
                if (!Ring.Active)
                {
                    return;
                }

                Ring.Render(buffer);
                Ring.SetLatency((long)(_sink.LatencySeconds * Ring.Rate) + frames);
                _sink.Write(buffer);
            }
        }
        catch (Exception error) when (error is InvalidOperationException or ObjectDisposedException or DllNotFoundException)
        {
            Ring.Failed = true;
            Ring.Active = false;
        }
    }
}
