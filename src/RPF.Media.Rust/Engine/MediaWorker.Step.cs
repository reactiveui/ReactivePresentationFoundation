// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using RPF.Media.Rust.FFmpeg;

namespace RPF.Media.Rust.Engine;

/// <summary>The per-iteration decode, pacing and presentation step.</summary>
internal sealed partial class MediaWorker
{
    /// <summary>The decode items handled per step, which keeps command latency low.</summary>
    private const int BatchSize = 32;

    /// <summary>The bytes per RGBA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The longest tail wait for audio to drain, in seconds.</summary>
    private const double MaximumTailSeconds = 5;

    /// <summary>The outcome of handling one decoded item.</summary>
    private enum Outcome
    {
        /// <summary>Keep decoding in this batch.</summary>
        Continue,

        /// <summary>Stop the batch.</summary>
        Stop,
    }

    /// <summary>Runs one pacing and decode step.</summary>
    private void Step()
    {
        if (_output?.Ring.Failed == true)
        {
            throw new InvalidOperationException("Desktop audio device failed");
        }

        _position = Clock();
        PresentDueFrame();
        PushPendingAudio();
        StartAudioIfReady();
        DecodeBatch();
        if (_endOfSource && _preroll)
        {
            FinishPreroll();
        }

        CheckForEnd();
        PublishStatistics();
    }

    /// <summary>Shows the newest picture whose time has come and counts the older ones as dropped.</summary>
    private void PresentDueFrame()
    {
        if (_frames.Count == 0 || _desired != NativeProtocol.StatePlaying || _frames.Peek().Pts > _position)
        {
            return;
        }

        var due = _frames.Dequeue();
        while (_frames.Count > 0 && _frames.Peek().Pts <= _position)
        {
            due.Release();
            due = _frames.Dequeue();
            _session.UpdateState(_generation, static (ref NativeState state) => state.DroppedFrames++);
        }

        Present(due);
    }

    /// <summary>Publishes a picture as the current frame together with the playback position.</summary>
    /// <param name="frame">The picture; the session takes over the worker's hold.</param>
    private void Present(PixelBuffer frame)
    {
        _position = Clock();
        lock (_session.SharedLock)
        {
            if (!_session.IsValid(frame.Generation) || _session.State.ActualState == NativeProtocol.StateClosed)
            {
                frame.Release();
                return;
            }

            // Position and pixels are one publication, so reading state after acquiring the frame never shows an older position.
            var state = _session.State;
            state.Position = _position;
            state.Width = (uint)frame.Width;
            state.Height = (uint)frame.Height;
            _session.State = state;
            _session.Current?.Release();
            _session.Current = frame;
        }
    }

    /// <summary>Moves decoded audio into the device ring when there is room.</summary>
    private void PushPendingAudio()
    {
        var pending = _pendingPcm;
        _pendingPcm = null;
        if (pending is null || _rate is not 1 || _output is not { } output)
        {
            return;
        }

        if (pending.Remaining > output.Ring.Available)
        {
            _pendingPcm = pending;
            return;
        }

        _audioAnchor ??= pending.Start;
        _ = output.Ring.Push(pending.Samples.AsSpan(pending.Offset));
        if (!_preroll || !(_decoder is { Metadata.HasVideo: false } || _frames.Count > 0 || HasCurrentFrame()))
        {
            return;
        }

        FinishPreroll();
    }

    /// <summary>Checks whether a picture has been published.</summary>
    /// <returns>Whether a current frame exists.</returns>
    private bool HasCurrentFrame()
    {
        lock (_session.SharedLock)
        {
            return _session.Current is not null;
        }
    }

    /// <summary>Starts the audio device once playback may begin.</summary>
    private void StartAudioIfReady()
    {
        if (_desired != NativeProtocol.StatePlaying || _rate is not 1 || _preroll || _output is not { } output || output.Ring.Active)
        {
            return;
        }

        output.Play();
    }

    /// <summary>Decodes a bounded batch of items.</summary>
    private void DecodeBatch()
    {
        var decoder = _decoder!;
        if (!ShouldDecode() || !HasRoomForPicture(decoder.Metadata))
        {
            return;
        }

        for (var i = 0; i < BatchSize && QueueIsEmpty(); i++)
        {
            var clock = ClockSnapshot();
            var discardLate = _desired == NativeProtocol.StatePlaying && !_preroll && !_ended;
            var item = decoder.Next(() => discardLate ? clock.Position() - MediaTicks.PerTenthSecond : null);
            if (HandleItem(item) == Outcome.Stop)
            {
                return;
            }
        }
    }

    /// <summary>Checks whether more decoding is wanted now.</summary>
    /// <returns>Whether the worker should decode.</returns>
    private bool ShouldDecode() => ((_desired == NativeProtocol.StatePlaying && _rate > 0) || _preroll) && !_endOfSource && _pendingPcm is null;

    /// <summary>Checks whether another picture fits the frame and byte limits.</summary>
    /// <param name="metadata">The source description.</param>
    /// <returns>Whether a picture can be retained.</returns>
    private bool HasRoomForPicture(FFmpeg.MediaMetadata metadata)
    {
        var videoSize = (ulong)metadata.Width * (ulong)metadata.Height * BytesPerPixel;
        return _frames.Count < _session.Budget.VideoFrames && (ulong)_session.Bytes.Value + videoSize <= _session.Budget.VideoBytes;
    }

    /// <summary>Handles one decoded item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether the batch should stop.</returns>
    private Outcome HandleItem(DecodedItem item)
    {
        return item.Kind switch
        {
            DecodedKind.Interrupted => HandleInterrupted(),
            DecodedKind.End => HandleEnd(),
            DecodedKind.DroppedVideo => HandleDroppedVideo(item),
            DecodedKind.Video => HandleVideo(item.Video!),
            DecodedKind.Audio => HandleAudio(item.Audio!),
            _ => Outcome.Continue,
        };
    }

    /// <summary>Handles blocking I/O that was interrupted.</summary>
    /// <returns>Stop, when newer work is waiting.</returns>
    /// <exception cref="InvalidOperationException">Nothing newer is queued, so the I/O was cancelled for no reason the worker can recover from.</exception>
    private Outcome HandleInterrupted() => QueueIsEmpty() ? throw new InvalidOperationException("Media IO cancelled") : Outcome.Stop;

    /// <summary>Handles the end of the source.</summary>
    /// <returns>Stop, which ends the batch.</returns>
    private Outcome HandleEnd()
    {
        _endOfSource = true;
        return Outcome.Stop;
    }

    /// <summary>Records a picture the decoder dropped for being late.</summary>
    /// <param name="item">The dropped-video item.</param>
    /// <returns>Continue, since dropping never ends a batch.</returns>
    private Outcome HandleDroppedVideo(DecodedItem item)
    {
        _lastVideoEnd = Math.Max(_lastVideoEnd, item.DroppedPts + item.DroppedDuration);
        if (item.Replaced)
        {
            _session.UpdateState(_generation, static (ref NativeState state) => state.DroppedFrames++);
        }

        return Outcome.Continue;
    }

    /// <summary>Handles a decoded picture.</summary>
    /// <param name="video">The picture.</param>
    /// <returns>Whether the batch should stop.</returns>
    private Outcome HandleVideo(VideoPicture video)
    {
        if (video.DiscardedLate)
        {
            _session.UpdateState(_generation, static (ref NativeState state) => state.DroppedFrames++);
        }

        if (_seeking is { } seek && video.Pts + video.Duration <= seek.Target)
        {
            return Outcome.Continue;
        }

        _lastVideoEnd = Math.Max(_lastVideoEnd, video.Pts + video.Duration);
        if ((ulong)_session.Bytes.Value + (ulong)video.Pixels.Length > _session.Budget.VideoBytes)
        {
            throw new InvalidOperationException("Retained frame byte limit reached");
        }

        _sequence++;
        PlaceFrame(new(video, _generation, _sequence, _session.Bytes));
        return Outcome.Stop;
    }

    /// <summary>Shows a picture at once during preroll or queues it for its time.</summary>
    /// <param name="frame">The picture.</param>
    private void PlaceFrame(PixelBuffer frame)
    {
        var hasAudio = _decoder!.Metadata.HasAudio;
        if (_preroll && (_desired != NativeProtocol.StatePlaying || frame.Pts <= _position))
        {
            PlacePrerollFrame(frame, hasAudio);
            return;
        }

        _frames.Enqueue(frame);
        if (!_preroll || (hasAudio && _rate is 1))
        {
            return;
        }

        FinishPreroll();
    }

    /// <summary>Shows or queues the first picture after a start or seek.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="hasAudio">Whether the source has an audio stream.</param>
    private void PlacePrerollFrame(PixelBuffer frame, bool hasAudio)
    {
        if (_seeking is null || _scrub || _desired == NativeProtocol.StatePlaying)
        {
            Present(frame);
        }
        else
        {
            _frames.Enqueue(frame);
        }

        if (hasAudio && _rate is 1 && _audioAnchor is null)
        {
            return;
        }

        FinishPreroll();
    }

    /// <summary>Handles decoded audio: trims samples before a seek target and holds the rest for the ring.</summary>
    /// <param name="pcm">The samples.</param>
    /// <returns>Whether the batch should stop.</returns>
    private Outcome HandleAudio(PcmChunk pcm)
    {
        pcm = TrimBeforeSeekTarget(pcm);
        if (pcm.Remaining == 0)
        {
            return Outcome.Continue;
        }

        if (_output is { } output && pcm.Remaining > output.Ring.Available + (output.Ring.Queued * output.Ring.Channels))
        {
            throw new InvalidOperationException("Decoded PCM frame exceeds ring capacity");
        }

        _pendingPcm = pcm;
        return Outcome.Stop;
    }

    /// <summary>Drops audio frames that lie before the seek target.</summary>
    /// <param name="pcm">The samples.</param>
    /// <returns>The samples from the target on.</returns>
    private PcmChunk TrimBeforeSeekTarget(PcmChunk pcm)
    {
        var target = _seeking?.Target ?? 0;
        if (pcm.Start >= target)
        {
            return pcm;
        }

        var frames = (target - pcm.Start) * pcm.Rate;
        return pcm.Trim((int)Math.Max((frames + MediaTicks.PerSecond - 1) / MediaTicks.PerSecond, 0));
    }

    /// <summary>Ends the buffering phase after a start or seek and reports a completed seek.</summary>
    private void FinishPreroll()
    {
        _preroll = false;
        _anchorPosition = _position;
        _anchorTimestamp = Stopwatch.GetTimestamp();
        if (_seeking is not { } seek)
        {
            return;
        }

        _seeking = null;
        _session.Publish(MediaEvents.Create(_generation, seek.Serial, NativeProtocol.EventSeeked, NativeMethods.Ok, _position, string.Empty));
    }

    /// <summary>Detects the end of playback once everything decoded has been shown and heard.</summary>
    private void CheckForEnd()
    {
        var finished = IsFinishing();
        if (finished)
        {
            ArmTailDeadline();
        }

        if (!finished || !IsDrained())
        {
            return;
        }

        _output?.Pause();
        _ended = true;
        var position = _position;
        _session.UpdateState(_generation, static (ref NativeState state) => state.ActualState = NativeProtocol.StateEnded);
        _session.Publish(MediaEvents.Create(_generation, 0, NativeProtocol.EventEnd, NativeMethods.Ok, position, string.Empty));
    }

    /// <summary>Checks whether the source ended and no decoded audio is left to play.</summary>
    /// <returns>Whether the end-of-playback wait should run.</returns>
    private bool IsFinishing()
    {
        var audioEmpty = _output is null || _output.Ring.Queued == 0 || _rate is not 1;
        return _endOfSource && _pendingPcm is null && audioEmpty && _desired == NativeProtocol.StatePlaying && !_ended;
    }

    /// <summary>Checks that every picture was shown and the audio tail has played out.</summary>
    /// <returns>Whether playback has finished.</returns>
    private bool IsDrained() => _frames.Count == 0 && _position >= _lastVideoEnd && _tailDeadline != 0 && Stopwatch.GetTimestamp() >= _tailDeadline;

    /// <summary>Starts the wait for buffered audio to drain, once, after the source ended.</summary>
    private void ArmTailDeadline()
    {
        if (_tailDeadline != 0)
        {
            return;
        }

        var delay = _output is { } output && _rate is 1 ? (double)(output.Ring.Latency + output.Ring.PeriodFrames) / output.Ring.Rate : 0;
        _anchorPosition = _position;
        _anchorTimestamp = Stopwatch.GetTimestamp();
        _tailDeadline = _anchorTimestamp + (long)(Math.Min(delay, MaximumTailSeconds) * Stopwatch.Frequency);
    }

    /// <summary>Publishes position and counters.</summary>
    private void PublishStatistics()
    {
        var position = _position;
        var bytes = (ulong)_session.Bytes.Value;
        var queued = (ulong)(_output?.Ring.Queued ?? 0);
        var underruns = (ulong)(_output?.Ring.Underruns ?? 0);
        _session.UpdateState(_generation, (ref NativeState state) =>
        {
            state.Position = position;
            state.RetainedVideoBytes = bytes;
            state.QueuedAudioFrames = queued;
            state.AudioUnderruns = underruns;
        });
    }
}
