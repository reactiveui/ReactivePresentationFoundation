// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using RPF.Media.Audio;
using RPF.Media.FFmpeg;

namespace RPF.Media.Engine;

/// <summary>The decode worker of one session: opens sources, runs commands and moves decoded media toward the screen and speakers.</summary>
internal sealed partial class MediaWorker
{
    /// <summary>The command kind that closes the source.</summary>
    internal const uint CloseCommand = 8;

    /// <summary>The longest the worker sleeps between loop passes, in milliseconds.</summary>
    private const int IdleWaitMilliseconds = 3;

    /// <summary>The playing-to-paused sentinel for an unset state.</summary>
    private const uint Paused = NativeProtocol.StatePaused;

    /// <summary>The session this worker serves.</summary>
    private readonly MediaSession _session;

    /// <summary>The pictures waiting for their presentation time.</summary>
    private readonly Queue<PixelBuffer> _frames = new();

    /// <summary>The open source, or null.</summary>
    private MediaDecoder? _decoder;

    /// <summary>The audio output, or null.</summary>
    private AudioOutput? _output;

    /// <summary>The source generation being served.</summary>
    private ulong _generation;

    /// <summary>The state the owner wants.</summary>
    private uint _desired = Paused;

    /// <summary>The playback rate.</summary>
    private double _rate = 1;

    /// <summary>Whether scrubbing previews are wanted.</summary>
    private bool _scrub;

    /// <summary>The volume.</summary>
    private double _volume = 0.5;

    /// <summary>The balance.</summary>
    private double _balance;

    /// <summary>Whether output is muted.</summary>
    private bool _muted;

    /// <summary>The playback position in ticks.</summary>
    private long _position;

    /// <summary>The position at the wall-clock anchor.</summary>
    private long _anchorPosition;

    /// <summary>The wall-clock anchor.</summary>
    private long _anchorTimestamp = Stopwatch.GetTimestamp();

    /// <summary>The position of the first audio sample after the last seek or start, or null.</summary>
    private long? _audioAnchor;

    /// <summary>Decoded audio waiting for ring space.</summary>
    private PcmChunk? _pendingPcm;

    /// <summary>The number of pictures produced.</summary>
    private ulong _sequence;

    /// <summary>The seek target and the serial of the command that asked for it, while a seek is in progress.</summary>
    private (long Target, ulong Serial)? _seeking;

    /// <summary>Whether the worker is filling buffers before playback may begin.</summary>
    private bool _preroll;

    /// <summary>Whether the decoder reached the end of the source.</summary>
    private bool _endOfSource;

    /// <summary>Whether playback reached the end.</summary>
    private bool _ended;

    /// <summary>The timestamp after which playback may be declared ended, or zero.</summary>
    private long _tailDeadline;

    /// <summary>The end of the last decoded picture.</summary>
    private long _lastVideoEnd;

    /// <summary>Initializes a new instance of the <see cref="MediaWorker"/> class.</summary>
    /// <param name="session">The session to serve.</param>
    internal MediaWorker(MediaSession session) => _session = session;

    /// <summary>Starts the worker thread.</summary>
    /// <param name="session">The session to serve.</param>
    internal static void Start(MediaSession session)
    {
        var thread = new Thread(() => new MediaWorker(session).RunGuarded()) { IsBackground = true, Name = "rpf-media-decode" };
        thread.Start();
    }

    /// <summary>Runs the loop and turns an unexpected crash into a failed session.</summary>
    private void RunGuarded()
    {
        try
        {
            Run();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            var generation = _session.Generation.Read();
            _session.UpdateState(generation, static (ref NativeState state) => state.ActualState = NativeProtocol.StateFailed);
            _session.Publish(MediaEvents.Create(generation, 0, NativeProtocol.EventError, NativeMethods.Panic, 0, "Native media worker panicked"));
        }
    }

    /// <summary>The worker loop.</summary>
    private void Run()
    {
        while (!_session.Released)
        {
            var work = TakeWork();
            if (work is not null)
            {
                Dispatch(work);
                continue;
            }

            if (_decoder is not null && _session.IsValid(_generation))
            {
                StepGuarded();
            }
            else if (!_session.IsValid(_generation))
            {
                Clear();
            }

            lock (_session.QueueLock)
            {
                if (_session.Commands.Count == 0 && !_session.Released)
                {
                    _ = Monitor.Wait(_session.QueueLock, IdleWaitMilliseconds);
                }
            }
        }

        Clear();
    }

    /// <summary>Removes the next queued work item.</summary>
    /// <returns>The work, or null when the queue is empty.</returns>
    private QueuedWork? TakeWork()
    {
        lock (_session.QueueLock)
        {
            if (_session.Commands.Count == 0)
            {
                return null;
            }

            var work = _session.Commands[0];
            _session.Commands.RemoveAt(0);
            return work;
        }
    }

    /// <summary>Runs one work item if it still applies.</summary>
    /// <param name="work">The work.</param>
    private void Dispatch(QueuedWork work)
    {
        if (work.Open is { } open)
        {
            if (_session.IsValid(open.Generation))
            {
                Open(open);
            }

            return;
        }

        var command = work.Command;
        var interruptible = command.Kind is NativeProtocol.CommandSeek or NativeProtocol.CommandStop or NativeProtocol.CommandRate;
        if (!_session.IsValid(command.SourceGeneration) || command.SourceGeneration != _generation || (interruptible && work.Epoch != _session.Epoch.Value))
        {
            return;
        }

        Execute(command, work.Epoch);
    }

    /// <summary>Runs one decode step and fails the session if it throws.</summary>
    private void StepGuarded()
    {
        try
        {
            Step();
        }
        catch (InvalidOperationException error)
        {
            if (_session.IsValid(_generation))
            {
                Fail(error.Message);
            }
        }
    }

    /// <summary>Releases the decoder, audio and queued pictures.</summary>
    private void Clear()
    {
        if (_output is { } output)
        {
            _output = null;
            output.Pause();
            output.Dispose();
        }

        _decoder?.Dispose();
        _decoder = null;
        foreach (var frame in _frames)
        {
            frame.Release();
        }

        _frames.Clear();
        _pendingPcm = null;
        _audioAnchor = null;
        _seeking = null;
        _preroll = false;
        _endOfSource = false;
        _ended = false;
        _tailDeadline = 0;
        _lastVideoEnd = 0;
    }

    /// <summary>Opens a source and publishes its metadata.</summary>
    /// <param name="open">The request.</param>
    private void Open(OpenRequest open)
    {
        Clear();
        _generation = open.Generation;
        _desired = open.Desired;
        _scrub = open.Scrub;
        _rate = open.Rate;
        _volume = open.Volume;
        _balance = open.Balance;
        _muted = open.Muted;
        _position = 0;
        _anchorPosition = 0;
        _anchorTimestamp = Stopwatch.GetTimestamp();
        MediaDecoder decoder;
        try
        {
            decoder = MediaDecoder.Open(open.Path, _session.Epoch, open.Epoch, (int)_session.Budget.DecodeThreads, _session.Budget.VideoBytes, PublishNetwork);
        }
        catch (InvalidOperationException error)
        {
            if (_session.IsValid(open.Generation) && (open.Epoch == _session.Epoch.Value || QueueIsEmpty()))
            {
                Fail(error.Message);
            }

            return;
        }

        if (!_session.IsValid(open.Generation))
        {
            decoder.Dispose();
            return;
        }

        if (decoder.Metadata.HasAudio && !TryOpenAudio(decoder))
        {
            decoder.Dispose();
            return;
        }

        PublishOpened(decoder);
    }

    /// <summary>Publishes the download state of a network source into the session state.</summary>
    /// <param name="progress">The furthest byte received as a fraction of the length, or null when unknown.</param>
    /// <param name="buffering">Whether the source is waiting for data.</param>
    private void PublishNetwork(double? progress, bool buffering)
    {
        var parts = progress is { } value ? (uint)Math.Round(value * NativeProtocol.DownloadComplete) : 0U;
        var flags = (buffering ? NativeProtocol.BufferingFlag : 0U) | (progress.HasValue ? NativeProtocol.DownloadKnownFlag : 0U);
        _session.UpdateState(_generation, (ref NativeState state) =>
        {
            state.Flags = (state.Flags & ~NativeProtocol.NetworkFlagMask) | flags;
            state.DownloadParts = parts;
        });
    }

    /// <summary>Opens the audio device for a source with audio.</summary>
    /// <param name="decoder">The decoder.</param>
    /// <returns>Whether audio is ready; on failure the session was failed.</returns>
    private bool TryOpenAudio(MediaDecoder decoder)
    {
        try
        {
            var output = AudioOutput.Open((int)_session.Budget.AudioMilliseconds);
            decoder.ConfigureAudio(output.Ring.Rate, output.Ring.Channels);
            output.Ring.Mix(_volume, _balance, _muted);
            _output = output;
            return true;
        }
        catch (InvalidOperationException error)
        {
            Fail(error.Message);
            return false;
        }
    }

    /// <summary>Commits the metadata of a freshly opened source and announces it.</summary>
    /// <param name="decoder">The decoder.</param>
    private void PublishOpened(MediaDecoder decoder)
    {
        var meta = decoder.Metadata;
        var flags = (meta.HasVideo ? NativeProtocol.VideoFlag : 0)
            | (meta.HasAudio ? NativeProtocol.AudioFlag | NativeProtocol.AudioDeviceFlag | NativeProtocol.EstimatedAudioClockFlag : 0)
            | (meta.Seekable ? NativeProtocol.CanSeekFlag : 0)
            | NativeProtocol.CanPauseFlag;
        var desired = _desired;
        _session.UpdateState(_generation, (ref NativeState state) =>
        {
            state.Flags = flags | (state.Flags & NativeProtocol.NetworkFlagMask);
            state.DurationKind = meta.Duration is null ? 0U : 1U;
            state.Duration = meta.Duration ?? 0;
            state.Width = (uint)meta.Width;
            state.Height = (uint)meta.Height;
            state.DisplayAspect = meta.Aspect;
            state.ActualState = desired;
            state.DesiredState = desired;
        });
        _decoder = decoder;
        _preroll = true;

        // Metadata is committed before the lifecycle event becomes visible.
        _session.Publish(MediaEvents.Create(_generation, 0, NativeProtocol.EventOpened, NativeMethods.Ok, 0, string.Empty));
    }

    /// <summary>Stops everything and marks the session failed.</summary>
    /// <param name="message">The diagnostic message.</param>
    private void Fail(string message)
    {
        Clear();
        lock (_session.SharedLock)
        {
            if (_session.IsValid(_generation))
            {
                _session.Current?.Release();
                _session.Current = null;
            }
        }

        _session.UpdateState(_generation, static (ref NativeState state) =>
        {
            state.ActualState = NativeProtocol.StateFailed;
            state.Flags &= ~NativeProtocol.AudioDeviceFlag;
        });
        _session.Publish(MediaEvents.Create(_generation, 0, NativeProtocol.EventError, NativeMethods.Failure, _position, message));
    }

    /// <summary>Checks whether no work is queued.</summary>
    /// <returns>Whether the queue is empty.</returns>
    private bool QueueIsEmpty()
    {
        lock (_session.QueueLock)
        {
            return _session.Commands.Count == 0;
        }
    }

    /// <summary>Captures the playback clock.</summary>
    /// <returns>The snapshot.</returns>
    private ClockSample ClockSnapshot()
    {
        var stopped = _desired != NativeProtocol.StatePlaying || _rate is 0 || _preroll || _ended;
        (AudioRing, long)? audio = null;
        if (_rate is 1 && _tailDeadline == 0 && _output is { } output && _audioAnchor is { } anchor)
        {
            audio = (output.Ring, anchor);
        }

        return new(stopped ? _position : null, _anchorPosition, _anchorTimestamp, _rate, audio);
    }

    /// <summary>Gets the current playback position.</summary>
    /// <returns>The position in ticks.</returns>
    private long Clock() => ClockSnapshot().Position();
}
