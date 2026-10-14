// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace NativeMediaProbe;

/// <summary>Mirrors only the owned public C header's capabilities binary layout.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 8)]
internal struct CapabilitiesPacket
{
    /// <summary>The native ByteSize field in ABI order.</summary>
    internal uint ByteSize;

    /// <summary>The native Version field in ABI order.</summary>
    internal uint Version;

    /// <summary>The native Flags field in ABI order.</summary>
    internal ulong Flags;

    /// <summary>The native AvformatMajor field in ABI order.</summary>
    internal uint AvformatMajor;

    /// <summary>The native AvcodecMajor field in ABI order.</summary>
    internal uint AvcodecMajor;

    /// <summary>The native AvutilMajor field in ABI order.</summary>
    internal uint AvutilMajor;

    /// <summary>The native SwscaleMajor field in ABI order.</summary>
    internal uint SwscaleMajor;

    /// <summary>The native SwresampleMajor field in ABI order.</summary>
    internal uint SwresampleMajor;

    /// <summary>The native Reserved field in ABI order.</summary>
    internal uint Reserved;

}

/// <summary>Mirrors only the owned public C header's create binary layout.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 8)]
internal struct CreatePacket
{
    /// <summary>The native ByteSize field in ABI order.</summary>
    internal uint ByteSize;

    /// <summary>The native Version field in ABI order.</summary>
    internal uint Version;

    /// <summary>The native VideoBytes field in ABI order.</summary>
    internal ulong VideoBytes;

    /// <summary>The native VideoFrames field in ABI order.</summary>
    internal uint VideoFrames;

    /// <summary>The native AudioMilliseconds field in ABI order.</summary>
    internal uint AudioMilliseconds;

    /// <summary>The native DecodeThreads field in ABI order.</summary>
    internal uint DecodeThreads;

    /// <summary>The native Reserved field in ABI order.</summary>
    internal uint Reserved;

}

/// <summary>Mirrors only the owned public C header's open binary layout.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 8)]
internal struct OpenPacket
{
    /// <summary>The native ByteSize field in ABI order.</summary>
    internal uint ByteSize;

    /// <summary>The native Version field in ABI order.</summary>
    internal uint Version;

    /// <summary>The native Generation field in ABI order.</summary>
    internal ulong Generation;

    /// <summary>The native Source field in ABI order.</summary>
    internal nint Source;

    /// <summary>The native SourceLength field in ABI order.</summary>
    internal ulong SourceLength;

    /// <summary>The native Desired field in ABI order.</summary>
    internal uint Desired;

    /// <summary>The native Scrubbing field in ABI order.</summary>
    internal uint Scrubbing;

    /// <summary>The native Rate field in ABI order.</summary>
    internal double Rate;

    /// <summary>The native Volume field in ABI order.</summary>
    internal double Volume;

    /// <summary>The native Balance field in ABI order.</summary>
    internal double Balance;

    /// <summary>The native Muted field in ABI order.</summary>
    internal uint Muted;

    /// <summary>The native Reserved field in ABI order.</summary>
    internal uint Reserved;

}

/// <summary>Mirrors only the owned public C header's command binary layout.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 8)]
internal struct CommandPacket
{
    /// <summary>The native ByteSize field in ABI order.</summary>
    internal uint ByteSize;

    /// <summary>The native Version field in ABI order.</summary>
    internal uint Version;

    /// <summary>The native Generation field in ABI order.</summary>
    internal ulong Generation;

    /// <summary>The native Serial field in ABI order.</summary>
    internal ulong Serial;

    /// <summary>The native Kind field in ABI order.</summary>
    internal uint Kind;

    /// <summary>The native Reserved field in ABI order.</summary>
    internal uint Reserved;

    /// <summary>The native Position field in ABI order.</summary>
    internal long Position;

    /// <summary>The native Value field in ABI order.</summary>
    internal double Value;

    /// <summary>The native Aux field in ABI order.</summary>
    internal double Aux;

    /// <summary>The native Flag field in ABI order.</summary>
    internal uint Flag;

    /// <summary>The native Padding field in ABI order.</summary>
    internal uint Padding;

}

/// <summary>Mirrors only the owned public C header's state binary layout.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 8)]
internal struct StatePacket
{
    /// <summary>The native ByteSize field in ABI order.</summary>
    internal uint ByteSize;

    /// <summary>The native Version field in ABI order.</summary>
    internal uint Version;

    /// <summary>The native Generation field in ABI order.</summary>
    internal ulong Generation;

    /// <summary>The native AcceptedSerial field in ABI order.</summary>
    internal ulong AcceptedSerial;

    /// <summary>The native Actual field in ABI order.</summary>
    internal uint Actual;

    /// <summary>The native Desired field in ABI order.</summary>
    internal uint Desired;

    /// <summary>The native Flags field in ABI order.</summary>
    internal uint Flags;

    /// <summary>The native DurationKind field in ABI order.</summary>
    internal uint DurationKind;

    /// <summary>The native Position field in ABI order.</summary>
    internal long Position;

    /// <summary>The native Duration field in ABI order.</summary>
    internal long Duration;

    /// <summary>The native Width field in ABI order.</summary>
    internal uint Width;

    /// <summary>The native Height field in ABI order.</summary>
    internal uint Height;

    /// <summary>The native DisplayAspect field in ABI order.</summary>
    internal double DisplayAspect;

    /// <summary>The native DroppedFrames field in ABI order.</summary>
    internal ulong DroppedFrames;

    /// <summary>The native AudioUnderruns field in ABI order.</summary>
    internal ulong AudioUnderruns;

    /// <summary>The native RetainedBytes field in ABI order.</summary>
    internal ulong RetainedBytes;

    /// <summary>The native QueuedAudioFrames field in ABI order.</summary>
    internal ulong QueuedAudioFrames;

    /// <summary>The native PendingCommands field in ABI order.</summary>
    internal uint PendingCommands;

    /// <summary>The native Reserved field in ABI order.</summary>
    internal uint Reserved;

}

/// <summary>Mirrors only the owned public C header's event binary layout.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 8)]
internal unsafe struct EventPacket
{
    /// <summary>The native ByteSize field in ABI order.</summary>
    internal uint ByteSize;

    /// <summary>The native Version field in ABI order.</summary>
    internal uint Version;

    /// <summary>The native Generation field in ABI order.</summary>
    internal ulong Generation;

    /// <summary>The native Serial field in ABI order.</summary>
    internal ulong Serial;

    /// <summary>The native Kind field in ABI order.</summary>
    internal uint Kind;

    /// <summary>The native Status field in ABI order.</summary>
    internal uint Status;

    /// <summary>The native Position field in ABI order.</summary>
    internal long Position;

    /// <summary>The native MessageLength field in ABI order.</summary>
    internal uint MessageLength;

    /// <summary>The native Reserved field in ABI order.</summary>
    internal uint Reserved;

    /// <summary>The exact native diagnostic capacity; output is bounded by MessageLength.</summary>
    internal fixed byte Message[NativeApi.MessageCapacity];

    /// <summary>Decodes only the actual bounded UTF-8 diagnostic bytes.</summary>
    internal string Text
    {
        get
        {
            ProbeSupport.Require(MessageLength <= NativeApi.MessageCapacity, "Native diagnostic exceeded its ABI buffer.");
            fixed (byte* pointer = Message)
            {
                return NativeApi.Utf8.GetString(pointer, checked((int)MessageLength));
            }
        }
    }
}

/// <summary>Mirrors only the owned public C header's frame binary layout.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 8)]
internal struct FramePacket
{
    /// <summary>The native ByteSize field in ABI order.</summary>
    internal uint ByteSize;

    /// <summary>The native Version field in ABI order.</summary>
    internal uint Version;

    /// <summary>The native Lease field in ABI order.</summary>
    internal ulong Lease;

    /// <summary>The native Session field in ABI order.</summary>
    internal ulong Session;

    /// <summary>The native Generation field in ABI order.</summary>
    internal ulong Generation;

    /// <summary>The native Sequence field in ABI order.</summary>
    internal ulong Sequence;

    /// <summary>The native Pts field in ABI order.</summary>
    internal long Pts;

    /// <summary>The native Duration field in ABI order.</summary>
    internal long Duration;

    /// <summary>The native Width field in ABI order.</summary>
    internal uint Width;

    /// <summary>The native Height field in ABI order.</summary>
    internal uint Height;

    /// <summary>The native PixelFormat field in ABI order.</summary>
    internal uint PixelFormat;

    /// <summary>The native ColorFlags field in ABI order.</summary>
    internal uint ColorFlags;

    /// <summary>The native Stride field in ABI order.</summary>
    internal ulong Stride;

    /// <summary>The native ByteLength field in ABI order.</summary>
    internal ulong ByteLength;

    /// <summary>The native Pixels field in ABI order.</summary>
    internal nint Pixels;

}

