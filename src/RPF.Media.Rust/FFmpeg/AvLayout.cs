// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.FFmpeg;

/// <summary>
/// The byte offsets of the public FFmpeg structure fields the decoder reads, for one FFmpeg generation. FFmpeg keeps these
/// layouts fixed within a library major version, so each generation's values were measured with offsetof against that
/// release's headers (FFmpeg 6.1, 7.1, 8.0 and 9.0.2).
/// </summary>
internal sealed class AvLayout
{
    /// <summary>The oldest supported FFmpeg generation (FFmpeg 6.1, libavcodec 60).</summary>
    internal const int OldestGeneration = 60;

    /// <summary>The newest supported FFmpeg generation (FFmpeg 9, libavcodec 63).</summary>
    internal const int NewestGeneration = 63;

    /// <summary>The FFmpeg 7 generation (libavcodec 61).</summary>
    internal const int Generation61 = 61;

    /// <summary>The FFmpeg 8 generation (libavcodec 62).</summary>
    internal const int Generation62 = 62;

    /// <summary>The size of an AVChannelLayout in every supported generation.</summary>
    internal const int ChannelLayoutBytes = 24;

    /// <summary>The offset of AVChannelLayout.nb_channels.</summary>
    internal const int ChannelLayoutChannels = 4;

    /// <summary>The offset of AVFrame.data, the array of plane pointers.</summary>
    internal const int FrameData = 0;

    /// <summary>The offset of AVFrame.linesize, the array of plane strides.</summary>
    internal const int FrameLineSize = 64;

    /// <summary>The offset of AVFrame.extended_data.</summary>
    internal const int FrameExtendedData = 96;

    /// <summary>The offset of AVFrame.width.</summary>
    internal const int FrameWidth = 104;

    /// <summary>The offset of AVFrame.height.</summary>
    internal const int FrameHeight = 108;

    /// <summary>The offset of AVFrame.nb_samples.</summary>
    internal const int FrameSamples = 112;

    /// <summary>The offset of AVFrame.format.</summary>
    internal const int FrameFormat = 116;

    /// <summary>The offset of AVPacket.stream_index.</summary>
    internal const int PacketStreamIndex = 36;

    /// <summary>The offset of AVStream.codecpar.</summary>
    internal const int StreamParameters = 16;

    /// <summary>The offset of AVStream.time_base.</summary>
    internal const int StreamTimeBase = 32;

    /// <summary>The offset of AVFormatContext.pb.</summary>
    internal const int FormatIo = 32;

    /// <summary>The offset of AVFormatContext.streams.</summary>
    internal const int FormatStreams = 48;

    /// <summary>The offset of AVCodecParameters.codec_id.</summary>
    internal const int ParametersCodecId = 4;

    /// <summary>The offset of AVPacketSideData.size.</summary>
    internal const int SideDataSize = 8;

    /// <summary>The offset of AVIOContext.seekable on 64-bit systems where C <c>long</c> is 8 bytes.</summary>
    private const int IoSeekableLp64 = 144;

    /// <summary>The offset on 64-bit Windows, where the 4-byte C <c>long</c> checksum field makes the struct 8 bytes shorter at this point.</summary>
    private const int IoSeekableLlp64 = 136;

    /// <summary>The per-generation offsets as <c>name=offset</c> pairs, measured from each release's headers.</summary>
    private const string Generation60Offsets =
        "FormatInterruptCallback=200;FormatStartTime=64;FormatDuration=72;ParametersSideData=176;ParametersSideDataCount=184;"
        + "CodecThreadCount=636;CodecMaxPixels=856;CodecWidth=116;CodecHeight=120;CodecTransfer=328;CodecColorSpace=332;CodecColorRange=336;"
        + "FrameBestEffort=344;FrameDuration=472;FrameTransfer=328;FrameColorSpace=332;FrameColorRange=320;FrameSampleRate=208;FrameChannelLayout=448";

    /// <summary>The offsets of FFmpeg 7 (libavcodec 61).</summary>
    private const string Generation61Offsets =
        "FormatInterruptCallback=216;FormatStartTime=96;FormatDuration=104;ParametersSideData=32;ParametersSideDataCount=40;"
        + "CodecThreadCount=656;CodecMaxPixels=792;CodecWidth=116;CodecHeight=120;CodecTransfer=152;CodecColorSpace=156;CodecColorRange=160;"
        + "FrameBestEffort=320;FrameDuration=432;FrameTransfer=304;FrameColorSpace=308;FrameColorRange=296;FrameSampleRate=192;FrameChannelLayout=408";

    /// <summary>The offsets of FFmpeg 8 and 9 (libavcodec 62 and 63), which share one layout.</summary>
    private const string Generation62Offsets =
        "FormatInterruptCallback=216;FormatStartTime=96;FormatDuration=104;ParametersSideData=32;ParametersSideDataCount=40;"
        + "CodecThreadCount=656;CodecMaxPixels=792;CodecWidth=112;CodecHeight=116;CodecTransfer=148;CodecColorSpace=152;CodecColorRange=156;"
        + "FrameBestEffort=304;FrameDuration=408;FrameTransfer=288;FrameColorSpace=292;FrameColorRange=280;FrameSampleRate=180;FrameChannelLayout=384";

    /// <summary>Initializes a new instance of the <see cref="AvLayout"/> class from a table of offsets.</summary>
    /// <param name="offsets">The <c>name=offset</c> pairs separated by semicolons.</param>
    private AvLayout(string offsets)
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var pair in offsets.Split(';'))
        {
            var parts = pair.Split('=');
            map[parts[0]] = int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
        }

        FormatInterruptCallback = map[nameof(FormatInterruptCallback)];
        FormatStartTime = map[nameof(FormatStartTime)];
        FormatDuration = map[nameof(FormatDuration)];
        ParametersSideData = map[nameof(ParametersSideData)];
        ParametersSideDataCount = map[nameof(ParametersSideDataCount)];
        CodecThreadCount = map[nameof(CodecThreadCount)];
        CodecMaxPixels = map[nameof(CodecMaxPixels)];
        CodecWidth = map[nameof(CodecWidth)];
        CodecHeight = map[nameof(CodecHeight)];
        CodecTransfer = map[nameof(CodecTransfer)];
        CodecColorSpace = map[nameof(CodecColorSpace)];
        CodecColorRange = map[nameof(CodecColorRange)];
        FrameBestEffort = map[nameof(FrameBestEffort)];
        FrameDuration = map[nameof(FrameDuration)];
        FrameTransfer = map[nameof(FrameTransfer)];
        FrameColorSpace = map[nameof(FrameColorSpace)];
        FrameColorRange = map[nameof(FrameColorRange)];
        FrameSampleRate = map[nameof(FrameSampleRate)];
        FrameChannelLayout = map[nameof(FrameChannelLayout)];
        IoSeekable = OperatingSystem.IsWindows() ? IoSeekableLlp64 : IoSeekableLp64;
    }

    /// <summary>Gets the offset of AVFormatContext.interrupt_callback.</summary>
    internal int FormatInterruptCallback { get; }

    /// <summary>Gets the offset of AVFormatContext.start_time.</summary>
    internal int FormatStartTime { get; }

    /// <summary>Gets the offset of AVFormatContext.duration.</summary>
    internal int FormatDuration { get; }

    /// <summary>Gets the offset of AVCodecParameters.coded_side_data.</summary>
    internal int ParametersSideData { get; }

    /// <summary>Gets the offset of AVCodecParameters.nb_coded_side_data.</summary>
    internal int ParametersSideDataCount { get; }

    /// <summary>Gets the offset of AVCodecContext.thread_count.</summary>
    internal int CodecThreadCount { get; }

    /// <summary>Gets the offset of AVCodecContext.max_pixels.</summary>
    internal int CodecMaxPixels { get; }

    /// <summary>Gets the offset of AVCodecContext.width.</summary>
    internal int CodecWidth { get; }

    /// <summary>Gets the offset of AVCodecContext.height.</summary>
    internal int CodecHeight { get; }

    /// <summary>Gets the offset of AVCodecContext.color_trc.</summary>
    internal int CodecTransfer { get; }

    /// <summary>Gets the offset of AVCodecContext.colorspace.</summary>
    internal int CodecColorSpace { get; }

    /// <summary>Gets the offset of AVCodecContext.color_range.</summary>
    internal int CodecColorRange { get; }

    /// <summary>Gets the offset of AVFrame.best_effort_timestamp.</summary>
    internal int FrameBestEffort { get; }

    /// <summary>Gets the offset of AVFrame.duration.</summary>
    internal int FrameDuration { get; }

    /// <summary>Gets the offset of AVFrame.color_trc.</summary>
    internal int FrameTransfer { get; }

    /// <summary>Gets the offset of AVFrame.colorspace.</summary>
    internal int FrameColorSpace { get; }

    /// <summary>Gets the offset of AVFrame.color_range.</summary>
    internal int FrameColorRange { get; }

    /// <summary>Gets the offset of AVFrame.sample_rate.</summary>
    internal int FrameSampleRate { get; }

    /// <summary>Gets the offset of AVFrame.ch_layout.</summary>
    internal int FrameChannelLayout { get; }

    /// <summary>Gets the offset of AVIOContext.seekable for this operating system's C data model.</summary>
    internal int IoSeekable { get; }

    /// <summary>Selects the layout for a generation.</summary>
    /// <param name="generation">The libavcodec major version.</param>
    /// <returns>The layout, or null when the generation is not supported.</returns>
    internal static AvLayout? For(int generation) => generation switch
    {
        OldestGeneration => new(Generation60Offsets),
        Generation61 => new(Generation61Offsets),
        Generation62 or NewestGeneration => new(Generation62Offsets),
        _ => null,
    };
}
