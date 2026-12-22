// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Media.FFmpeg;

namespace RPF.Media.Engine;

/// <summary>Session operations after creation.</summary>
internal static partial class MediaEngine
{
    /// <summary>Rejects malformed source bytes before dispatch to a decoder.</summary>
    private static readonly UTF8Encoding SourceEncoding = new(false, true);

    /// <summary>Submits a source to open, replacing any earlier one.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="open">The request packet.</param>
    /// <returns>The status.</returns>
    internal static unsafe uint Open(ulong handle, ref NativeOpen open)
    {
        var request = open;
        if (!HasValidHeader(request.ByteSize, request.AbiVersion, NativeOpen.PacketBytes) || !HasValidOpen(request))
        {
            return NativeMethods.Invalid;
        }

        string source;
        try
        {
            source = SourceEncoding.GetString((byte*)request.Source, (int)request.SourceLength);
        }
        catch (ArgumentException)
        {
            return NativeMethods.Invalid;
        }

        // The provider has resolved the URI and rejected credentials before encoding this packet.
        if (source.Contains('\0') || (!Path.IsPathFullyQualified(source) && !NetworkSource.IsNetwork(source)))
        {
            return NativeMethods.Unsupported;
        }

        var owner = Owner(handle, out var session);
        return owner != NativeMethods.Ok ? owner : SubmitOpen(session, request, source);
    }

    /// <summary>Queues a command.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="command">The command packet.</param>
    /// <returns>The status.</returns>
    internal static uint Command(ulong handle, ref NativeCommand command)
    {
        var request = command;
        if (!HasValidHeader(request.ByteSize, request.AbiVersion, NativeCommand.PacketBytes) || !HasValidCommand(request))
        {
            return NativeMethods.Invalid;
        }

        var owner = Owner(handle, out var session);
        return owner != NativeMethods.Ok ? owner : SubmitCommand(session, request);
    }

    /// <summary>Reads a consistent state snapshot.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="state">The packet to fill.</param>
    /// <returns>The status.</returns>
    internal static uint State(ulong handle, ref NativeState state)
    {
        if (!HasValidHeader(state.ByteSize, state.AbiVersion, NativeState.PacketBytes))
        {
            return NativeMethods.Invalid;
        }

        var owner = Owner(handle, out var session);
        if (owner != NativeMethods.Ok)
        {
            return owner;
        }

        int queued;
        lock (session.QueueLock)
        {
            queued = session.Commands.Count;
        }

        NativeState snapshot;
        lock (session.SharedLock)
        {
            snapshot = session.State;
        }

        snapshot.PendingCommands = (uint)queued;
        snapshot.RetainedVideoBytes = (ulong)session.Bytes.Value;
        state = snapshot;
        return NativeMethods.Ok;
    }

    /// <summary>Removes the next lifecycle event.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="record">The packet to fill.</param>
    /// <returns>The status; Empty when no event is queued.</returns>
    internal static uint PollEvent(ulong handle, ref NativeEvent record)
    {
        if (!HasValidHeader(record.ByteSize, record.AbiVersion, NativeEvent.PacketBytes))
        {
            return NativeMethods.Invalid;
        }

        var owner = Owner(handle, out var session);
        if (owner != NativeMethods.Ok)
        {
            return owner;
        }

        lock (session.SharedLock)
        {
            if (!session.Events.TryDequeue(out var next))
            {
                return NativeMethods.Empty;
            }

            record = next;
        }

        session.Wake();
        return NativeMethods.Ok;
    }

    /// <summary>Retains the current picture under a lease.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="frame">The packet to fill.</param>
    /// <returns>The status; Empty when no picture is available.</returns>
    internal static uint AcquireFrame(ulong handle, ref NativeFrame frame)
    {
        if (!HasValidHeader(frame.ByteSize, frame.AbiVersion, NativeFrame.PacketBytes))
        {
            return NativeMethods.Invalid;
        }

        var owner = Owner(handle, out var session);
        if (owner != NativeMethods.Ok)
        {
            return owner;
        }

        PixelBuffer? pixels;
        lock (session.SharedLock)
        {
            pixels = session.Current;
            pixels?.Retain();
        }

        if (pixels is null)
        {
            return NativeMethods.Empty;
        }

        var lease = IssueLease(handle, pixels);
        if (lease == 0)
        {
            pixels.Release();
            return NativeMethods.Busy;
        }

        frame = new()
        {
            ByteSize = NativeFrame.PacketBytes,
            AbiVersion = NativeMethods.AbiVersion,
            Lease = lease,
            Session = handle,
            SourceGeneration = pixels.Generation,
            Sequence = pixels.Sequence,
            Pts = pixels.Pts,
            Duration = pixels.Duration,
            Width = (uint)pixels.Width,
            Height = (uint)pixels.Height,
            PixelFormat = PixelRgba,
            ColorFlags = NativeProtocol.SdrColorFlag | (pixels.LatePreview ? NativeProtocol.LatePreviewColorFlag : 0),
            Stride = (ulong)pixels.Width * RgbaBytesPerPixel,
            ByteLength = (ulong)pixels.Bytes.Length,
            Pixels = pixels.Address,
        };
        return NativeMethods.Ok;
    }

    /// <summary>Releases a frame lease from any thread.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="lease">The lease identifier.</param>
    /// <returns>The status.</returns>
    internal static uint ReleaseFrame(ulong handle, ulong lease)
    {
        FrameLease? removed;
        lock (Gate)
        {
            if (!Leases.TryGetValue(lease, out removed) || removed.Session != handle)
            {
                return NativeMethods.Stale;
            }

            _ = Leases.Remove(lease);
        }

        removed.Pixels.Release();
        return NativeMethods.Ok;
    }

    /// <summary>Interrupts blocking source work from any thread.</summary>
    /// <param name="handle">The session handle.</param>
    /// <returns>The status.</returns>
    internal static uint Cancel(ulong handle)
    {
        var session = Find(handle);
        if (session is null)
        {
            return NativeMethods.Stale;
        }

        _ = session.Epoch.Advance();
        session.Wake();
        return NativeMethods.Ok;
    }

    /// <summary>Releases a session from any thread. Outstanding leases stay valid.</summary>
    /// <param name="handle">The session handle.</param>
    /// <returns>The status.</returns>
    internal static uint Release(ulong handle)
    {
        MediaSession? session;
        lock (Gate)
        {
            if (!Sessions.Remove(handle, out session))
            {
                return NativeMethods.Stale;
            }
        }

        session.MarkReleased();
        _ = session.Epoch.Advance();
        lock (session.QueueLock)
        {
            session.Commands.Clear();
        }

        lock (session.SharedLock)
        {
            session.ResetShared();
        }

        session.Wake();
        return NativeMethods.Ok;
    }

    /// <summary>Registers a lease.</summary>
    /// <param name="session">The session handle.</param>
    /// <param name="pixels">The retained picture.</param>
    /// <returns>The lease identifier, or zero when the limits are reached.</returns>
    private static ulong IssueLease(ulong session, PixelBuffer pixels)
    {
        lock (Gate)
        {
            var perSession = 0;
            foreach (var lease in Leases.Values)
            {
                perSession += lease.Session == session ? 1 : 0;
            }

            if (Leases.Count >= MaximumLeases || perSession >= MaximumLeasesPerSession)
            {
                return 0;
            }

            var id = _nextLease++;
            Leases[id] = new(session, pixels);
            return id;
        }
    }

    /// <summary>Checks the fields of an open request.</summary>
    /// <param name="r">The request.</param>
    /// <returns>Whether it is valid.</returns>
    private static bool HasValidOpen(NativeOpen r) =>
        HasValidOpenFlags(r)
        && r.DesiredState is NativeProtocol.StatePlaying or NativeProtocol.StatePaused or NativeProtocol.StateStopped
        && InRange(r.Rate, 0, MaximumRate)
        && InRange(r.Volume, 0, 1)
        && InRange(r.Balance, -1, 1);

    /// <summary>Checks the non-numeric fields of an open request.</summary>
    /// <param name="r">The request.</param>
    /// <returns>Whether they are valid.</returns>
    private static bool HasValidOpenFlags(NativeOpen r) =>
        r.Reserved == 0
        && r.SourceGeneration != 0
        && r.Source != 0
        && r.SourceLength is > 0 and <= MaximumPathBytes
        && r.Scrubbing <= 1
        && r.Muted <= 1;

    /// <summary>Checks that a number is finite and inside a range.</summary>
    /// <param name="value">The number.</param>
    /// <param name="minimum">The lowest allowed value.</param>
    /// <param name="maximum">The highest allowed value.</param>
    /// <returns>Whether the number is allowed.</returns>
    private static bool InRange(double value, double minimum, double maximum) => double.IsFinite(value) && value >= minimum && value <= maximum;

    /// <summary>Checks the fields of a command.</summary>
    /// <param name="r">The command.</param>
    /// <returns>Whether it is valid.</returns>
    private static bool HasValidCommand(NativeCommand r)
    {
        if (r.Reserved != 0 || r.Padding != 0 || r.Serial == 0 || r.Kind is < NativeProtocol.CommandPlay or > MediaWorker.CloseCommand || r.Flag > 1)
        {
            return false;
        }

        return r.Kind switch
        {
            NativeProtocol.CommandSeek => r.Position >= 0,
            NativeProtocol.CommandRate => InRange(r.Value, 0, MaximumRate),
            NativeProtocol.CommandMix => InRange(r.Value, 0, 1) && InRange(r.Aux, -1, 1),
            _ => true,
        };
    }
}
