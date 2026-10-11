// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Blittable version-one State packet matching the independently authored C header.</summary>
[SuppressMessage("Style", "SST1401", Justification = "Private-to-the-assembly blittable C ABI packet; explicit fields preserve the independently specified native layout.")]
[SuppressMessage("Performance", "PSH1005", Justification = "Interop packet is never compared or hashed; equality adds unused work and does not describe native ownership.")]
[StructLayout(LayoutKind.Sequential)]
internal struct NativeState
{
    /// <summary>The version-one packet byte size.</summary>
    internal const uint PacketBytes = 112;

    /// <summary>The ByteSize ABI field.</summary>
    internal uint ByteSize;

    /// <summary>The AbiVersion ABI field.</summary>
    internal uint AbiVersion;

    /// <summary>The SourceGeneration ABI field.</summary>
    internal ulong SourceGeneration;

    /// <summary>The AcceptedSerial ABI field.</summary>
    internal ulong AcceptedSerial;

    /// <summary>The ActualState ABI field.</summary>
    internal uint ActualState;

    /// <summary>The DesiredState ABI field.</summary>
    internal uint DesiredState;

    /// <summary>The Flags ABI field.</summary>
    internal uint Flags;

    /// <summary>The DurationKind ABI field.</summary>
    internal uint DurationKind;

    /// <summary>The Position ABI field.</summary>
    internal long Position;

    /// <summary>The Duration ABI field.</summary>
    internal long Duration;

    /// <summary>The Width ABI field.</summary>
    internal uint Width;

    /// <summary>The Height ABI field.</summary>
    internal uint Height;

    /// <summary>The DisplayAspect ABI field.</summary>
    internal double DisplayAspect;

    /// <summary>The DroppedFrames ABI field.</summary>
    internal ulong DroppedFrames;

    /// <summary>The AudioUnderruns ABI field.</summary>
    internal ulong AudioUnderruns;

    /// <summary>The RetainedVideoBytes ABI field.</summary>
    internal ulong RetainedVideoBytes;

    /// <summary>The QueuedAudioFrames ABI field.</summary>
    internal ulong QueuedAudioFrames;

    /// <summary>The PendingCommands ABI field.</summary>
    internal uint PendingCommands;

    /// <summary>The download progress in millionths of the source length; valid only with the download-known flag.</summary>
    internal uint DownloadParts;
}
