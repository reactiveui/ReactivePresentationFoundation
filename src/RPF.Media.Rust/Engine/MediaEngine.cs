// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Media.Rust.FFmpeg;

namespace RPF.Media.Rust.Engine;

/// <summary>The in-process media provider behind the version-one media contract: sessions, commands, events and frame leases.</summary>
internal static partial class MediaEngine
{
    /// <summary>The most sessions that may exist.</summary>
    private const int MaximumSessions = 64;

    /// <summary>The most frame leases that may exist.</summary>
    private const int MaximumLeases = 1024;

    /// <summary>The most frame leases one session may hold.</summary>
    private const int MaximumLeasesPerSession = 8;

    /// <summary>The longest source path in bytes.</summary>
    private const ulong MaximumPathBytes = 32_768;

    /// <summary>The capability flags: video, audio and seeking are supported.</summary>
    private const ulong CapabilityFlags = 7;

    /// <summary>The bit shift from a packed FFmpeg version to its major.</summary>
    private const int MajorShift = 16;

    /// <summary>The smallest video byte budget.</summary>
    private const ulong MinimumVideoBytes = 1_048_576;

    /// <summary>The largest video byte budget.</summary>
    private const ulong MaximumVideoBytes = 536_870_912;

    /// <summary>The most video frames that may be queued.</summary>
    private const uint MaximumVideoFrames = 8;

    /// <summary>The smallest audio buffer in milliseconds.</summary>
    private const uint MinimumAudioMilliseconds = 50;

    /// <summary>The largest audio buffer in milliseconds.</summary>
    private const uint MaximumAudioMilliseconds = 2000;

    /// <summary>The most decode threads.</summary>
    private const uint MaximumThreads = 4;

    /// <summary>The largest playback rate.</summary>
    private const double MaximumRate = 16;

    /// <summary>The RGBA pixel format value of the frame contract.</summary>
    private const uint PixelRgba = 1;

    /// <summary>The bytes per RGBA pixel.</summary>
    private const int RgbaBytesPerPixel = 4;

    /// <summary>Guards the registries.</summary>
    private static readonly object Gate = new();

    /// <summary>The live sessions by handle.</summary>
    private static readonly Dictionary<ulong, MediaSession> Sessions = [];

    /// <summary>The live frame leases by identifier.</summary>
    private static readonly Dictionary<ulong, FrameLease> Leases = [];

    /// <summary>The next session handle.</summary>
    private static ulong _nextSession = 1;

    /// <summary>The next lease identifier.</summary>
    private static ulong _nextLease = 1;

    /// <summary>Reports the supported FFmpeg and feature set.</summary>
    /// <param name="capabilities">The packet to fill; its header must be set.</param>
    /// <returns>The status.</returns>
    internal static uint Capabilities(ref NativeCapabilities capabilities)
    {
        if (!HasValidHeader(capabilities.ByteSize, capabilities.AbiVersion, NativeCapabilities.PacketBytes))
        {
            return NativeMethods.Invalid;
        }

        if (!FFmpegLibraries.TryInitialize())
        {
            return NativeMethods.Unsupported;
        }

        capabilities = new()
        {
            ByteSize = NativeCapabilities.PacketBytes,
            AbiVersion = NativeMethods.AbiVersion,
            Flags = CapabilityFlags,
            AvformatMajor = UnsafeNativeMethods.FormatVersion() >> MajorShift,
            AvcodecMajor = UnsafeNativeMethods.CodecVersion() >> MajorShift,
            AvutilMajor = UnsafeNativeMethods.UtilVersion() >> MajorShift,
            SwscaleMajor = UnsafeNativeMethods.ScaleVersion() >> MajorShift,
            SwresampleMajor = UnsafeNativeMethods.ResampleVersion() >> MajorShift,
        };
        return NativeMethods.Ok;
    }

    /// <summary>Creates a session owned by the calling thread and starts its worker.</summary>
    /// <param name="create">The limits.</param>
    /// <param name="handle">Receives the session handle.</param>
    /// <returns>The status.</returns>
    internal static uint Create(ref NativeCreate create, out ulong handle)
    {
        handle = 0;
        var request = create;
        if (!HasValidHeader(request.ByteSize, request.AbiVersion, NativeCreate.PacketBytes) || !HasValidLimits(request))
        {
            return NativeMethods.Invalid;
        }

        var capabilities = new NativeCapabilities { ByteSize = NativeCapabilities.PacketBytes, AbiVersion = NativeMethods.AbiVersion };
        var status = Capabilities(ref capabilities);
        if (status != NativeMethods.Ok)
        {
            return status;
        }

        lock (Gate)
        {
            if (Sessions.Count >= MaximumSessions)
            {
                return NativeMethods.Busy;
            }

            var session = new MediaSession(request);
            var id = _nextSession++;
            Sessions[id] = session;
            MediaWorker.Start(session);
            handle = id;
            return NativeMethods.Ok;
        }
    }

    /// <summary>Finds a session without checking the thread.</summary>
    /// <param name="handle">The session handle.</param>
    /// <returns>The session, or null.</returns>
    private static MediaSession? Find(ulong handle)
    {
        lock (Gate)
        {
            return Sessions.TryGetValue(handle, out var session) ? session : null;
        }
    }

    /// <summary>Finds a session and checks the caller owns it.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="session">Receives the session.</param>
    /// <returns>Ok, Stale or Thread.</returns>
    private static uint Owner(ulong handle, out MediaSession session)
    {
        var found = Find(handle);
        session = found!;
        if (found is null)
        {
            return NativeMethods.Stale;
        }

        return found.IsOwnerThread() ? NativeMethods.Ok : NativeMethods.Thread;
    }

    /// <summary>Checks a packet header.</summary>
    /// <param name="byteSize">The declared size.</param>
    /// <param name="abiVersion">The declared version.</param>
    /// <param name="expected">The expected size.</param>
    /// <returns>Whether the header matches.</returns>
    private static bool HasValidHeader(uint byteSize, uint abiVersion, uint expected) => byteSize == expected && abiVersion == NativeMethods.AbiVersion;

    /// <summary>Checks the limits of a create request.</summary>
    /// <param name="r">The request.</param>
    /// <returns>Whether they are in range.</returns>
    private static bool HasValidLimits(NativeCreate r) =>
        r.Reserved == 0
        && r.VideoBytes is >= MinimumVideoBytes and <= MaximumVideoBytes
        && r.VideoFrames is >= 1 and <= MaximumVideoFrames
        && r.AudioMilliseconds is >= MinimumAudioMilliseconds and <= MaximumAudioMilliseconds
        && r.DecodeThreads is >= 1 and <= MaximumThreads;
}
