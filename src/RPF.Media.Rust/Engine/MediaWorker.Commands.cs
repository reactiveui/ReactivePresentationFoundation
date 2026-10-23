// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace RPF.Media.Rust.Engine;

/// <summary>Command execution.</summary>
internal sealed partial class MediaWorker
{
    /// <summary>The action for each command kind.</summary>
    private static readonly Dictionary<uint, Action<MediaWorker, NativeCommand, long>> Handlers = new()
    {
        [NativeProtocol.CommandPlay] = static (worker, command, epoch) => worker.Play(command.Serial, epoch),
        [NativeProtocol.CommandPause] = static (worker, _, _) => worker.Pause(),
        [NativeProtocol.CommandStop] = static (worker, command, epoch) => worker.StopPlayback(command, epoch),
        [NativeProtocol.CommandSeek] = static (worker, command, epoch) => worker.Seek(command.Position, command.Serial, epoch),
        [NativeProtocol.CommandRate] = static (worker, command, epoch) => worker.ChangeRate(command, epoch),
        [NativeProtocol.CommandMix] = static (worker, command, _) => worker.Mix(command),
        [NativeProtocol.CommandScrub] = static (worker, command, _) => worker._scrub = command.Flag != 0,
        [CloseCommand] = static (worker, command, _) => worker.Close(command.Serial),
    };

    /// <summary>Runs one accepted command and publishes its result.</summary>
    /// <param name="command">The command.</param>
    /// <param name="epoch">The epoch the command was accepted under.</param>
    private void Execute(NativeCommand command, long epoch)
    {
        _position = Clock();
        _anchorPosition = _position;
        _anchorTimestamp = Stopwatch.GetTimestamp();
        try
        {
            Apply(command, epoch);
        }
        catch (InvalidOperationException error)
        {
            // A newer seek or close can interrupt an older seek; keep the decoder for the replacement instead of poisoning the source.
            if (_session.IsValid(_generation) && (epoch == _session.Epoch.Value || QueueIsEmpty()))
            {
                Fail(error.Message);
            }

            return;
        }

        var desired = _desired;
        var position = _position;
        var open = _decoder is not null;
        _session.UpdateState(_generation, (ref NativeState state) =>
        {
            state.AcceptedSerial = command.Serial;
            state.DesiredState = desired;
            state.Position = position;
            if (state.ActualState == NativeProtocol.StateFailed)
            {
                return;
            }

            state.ActualState = open ? desired : NativeProtocol.StateClosed;
        });
    }

    /// <summary>Applies a command to the worker.</summary>
    /// <param name="command">The command.</param>
    /// <param name="epoch">The epoch the command was accepted under.</param>
    private void Apply(NativeCommand command, long epoch)
    {
        if (!Handlers.TryGetValue(command.Kind, out var handler))
        {
            throw new InvalidOperationException("Unsupported media command");
        }

        handler(this, command, epoch);
    }

    /// <summary>Pauses playback.</summary>
    private void Pause()
    {
        _desired = NativeProtocol.StatePaused;
        _output?.Pause();
    }

    /// <summary>Stops playback and returns to the start.</summary>
    /// <param name="command">The stop command.</param>
    /// <param name="epoch">The epoch the command was accepted under.</param>
    private void StopPlayback(NativeCommand command, long epoch)
    {
        _desired = NativeProtocol.StateStopped;
        Seek(0, command.Serial, epoch);
    }

    /// <summary>Applies volume, balance and mute.</summary>
    /// <param name="command">The mix command.</param>
    private void Mix(NativeCommand command)
    {
        _volume = command.Value;
        _balance = command.Aux;
        _muted = command.Flag != 0;
        _output?.Ring.Mix(_volume, _balance, _muted);
    }

    /// <summary>Starts or resumes playback, restarting from the beginning after the end.</summary>
    /// <param name="serial">The command serial.</param>
    /// <param name="epoch">The epoch the command was accepted under.</param>
    private void Play(ulong serial, long epoch)
    {
        if (_ended)
        {
            Seek(0, serial, epoch);
        }
        else
        {
            // Acceptance can advance the epoch while a preceding seek finished but has not published; adopt it without rewinding that seek.
            _decoder?.ResumeIo(epoch);
        }

        _desired = NativeProtocol.StatePlaying;
        if (_rate is not 1 || _preroll)
        {
            return;
        }

        _output?.Play();
    }

    /// <summary>Changes the rate, which refills audio from the current position.</summary>
    /// <param name="command">The command.</param>
    /// <param name="epoch">The epoch the command was accepted under.</param>
    private void ChangeRate(NativeCommand command, long epoch)
    {
        _output?.Pause();
        _rate = command.Value;
        if (_decoder is null)
        {
            return;
        }

        Seek(_position, command.Serial, epoch);
    }

    /// <summary>Closes the source and resets the state.</summary>
    /// <param name="serial">The command serial.</param>
    private void Close(ulong serial)
    {
        Clear();
        _desired = NativeProtocol.StateClosed;
        _position = 0;
        _session.UpdateState(_generation, static (ref NativeState state) =>
        {
            var generation = state.SourceGeneration;
            state = MediaSession.NewState();
            state.SourceGeneration = generation;
        });
        _session.Publish(MediaEvents.Create(_generation, serial, NativeProtocol.EventClosed, NativeMethods.Ok, 0, string.Empty));
    }

    /// <summary>Moves the decoder to a position and starts refilling buffers.</summary>
    /// <param name="target">The position in ticks.</param>
    /// <param name="serial">The command serial.</param>
    /// <param name="epoch">The epoch the command was accepted under.</param>
    private void Seek(long target, ulong serial, long epoch)
    {
        var decoder = _decoder ?? throw new InvalidOperationException("Media is not open");
        if (_output is { } output)
        {
            output.Pause();
            output.Ring.Clear();
        }

        decoder.Seek(target, epoch);
        foreach (var frame in _frames)
        {
            frame.Release();
        }

        _frames.Clear();
        _pendingPcm = null;
        _audioAnchor = null;
        _endOfSource = false;
        _ended = false;
        _tailDeadline = 0;
        _lastVideoEnd = target;
        _position = target;
        _anchorPosition = target;
        _anchorTimestamp = Stopwatch.GetTimestamp();
        _seeking = (target, serial);
        _preroll = true;
    }
}
