// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.FFmpeg;

/// <summary>Declares the FFmpeg entry points the decoder calls. Handles are passed as raw pointers owned by the decoder.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Registers the resolver that maps the logical library names to the installed FFmpeg.</summary>
    static UnsafeNativeMethods() => NativeLibrary.SetDllImportResolver(typeof(UnsafeNativeMethods).Assembly, Resolve);

    /// <summary>Reads the libavformat version (avformat_version).</summary>
    /// <returns>The version packed as major, minor, micro.</returns>
    [LibraryImport(FFmpegLibraries.Format, EntryPoint = "avformat_version")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint FormatVersion();

    /// <summary>Allocates a demuxer context (avformat_alloc_context).</summary>
    /// <returns>The context, or zero.</returns>
    [LibraryImport(FFmpegLibraries.Format, EntryPoint = "avformat_alloc_context")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint AllocateFormat();

    /// <summary>Opens a media file (avformat_open_input).</summary>
    /// <param name="context">The context pointer, which FFmpeg frees on failure.</param>
    /// <param name="url">The NUL-terminated UTF-8 path.</param>
    /// <param name="format">The forced input format; zero to probe.</param>
    /// <param name="options">The option dictionary.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Format, EntryPoint = "avformat_open_input")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int OpenInput(nint* context, byte* url, nint format, nint* options);

    /// <summary>Reads stream information (avformat_find_stream_info).</summary>
    /// <param name="context">The context.</param>
    /// <param name="options">The per-stream options; zero.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Format, EntryPoint = "avformat_find_stream_info")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int FindStreamInfo(nint context, nint options);

    /// <summary>Finds the best stream of a media type (av_find_best_stream).</summary>
    /// <param name="context">The context.</param>
    /// <param name="type">The AVMediaType.</param>
    /// <param name="wanted">The wanted stream, or -1.</param>
    /// <param name="related">The related stream, or -1.</param>
    /// <param name="decoder">Receives the decoder; zero.</param>
    /// <param name="flags">The flags; zero.</param>
    /// <returns>The stream index or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Format, EntryPoint = "av_find_best_stream")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int FindBestStream(nint context, int type, int wanted, int related, nint decoder, int flags);

    /// <summary>Reads the next packet (av_read_frame).</summary>
    /// <param name="context">The context.</param>
    /// <param name="packet">The packet to fill.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Format, EntryPoint = "av_read_frame")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int ReadFrame(nint context, nint packet);

    /// <summary>Seeks (avformat_seek_file).</summary>
    /// <param name="context">The context.</param>
    /// <param name="stream">The stream, or -1 for the default.</param>
    /// <param name="minTimestamp">The smallest acceptable timestamp.</param>
    /// <param name="timestamp">The target timestamp.</param>
    /// <param name="maxTimestamp">The largest acceptable timestamp.</param>
    /// <param name="flags">The seek flags.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Format, EntryPoint = "avformat_seek_file")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int SeekFile(nint context, int stream, long minTimestamp, long timestamp, long maxTimestamp, int flags);

    /// <summary>Closes a demuxer (avformat_close_input).</summary>
    /// <param name="context">The context pointer, which is cleared.</param>
    [LibraryImport(FFmpegLibraries.Format, EntryPoint = "avformat_close_input")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void CloseInput(nint* context);

    /// <summary>Allocates a custom I/O context (avio_alloc_context).</summary>
    /// <param name="buffer">The av_malloc buffer the context owns.</param>
    /// <param name="bufferSize">The buffer size.</param>
    /// <param name="writeFlag">Zero for a read-only context.</param>
    /// <param name="opaque">The pointer passed to the callbacks.</param>
    /// <param name="read">The read callback.</param>
    /// <param name="write">The write callback; zero.</param>
    /// <param name="seek">The seek callback, or zero when the source cannot seek.</param>
    /// <returns>The context, or zero.</returns>
    [LibraryImport(FFmpegLibraries.Format, EntryPoint = "avio_alloc_context")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint AllocateIo(nint buffer, int bufferSize, int writeFlag, nint opaque, nint read, nint write, nint seek);

    /// <summary>Frees a custom I/O context without its buffer (avio_context_free).</summary>
    /// <param name="context">The context pointer, which is cleared.</param>
    [LibraryImport(FFmpegLibraries.Format, EntryPoint = "avio_context_free")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void FreeIo(nint* context);

    /// <summary>Allocates memory FFmpeg may free (av_malloc).</summary>
    /// <param name="size">The size in bytes.</param>
    /// <returns>The block, or zero.</returns>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_malloc")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint Allocate(nuint size);

    /// <summary>Frees memory from FFmpeg (av_free).</summary>
    /// <param name="block">The block.</param>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_free")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void Free(nint block);

    /// <summary>Guesses the sample aspect ratio (av_guess_sample_aspect_ratio).</summary>
    /// <param name="context">The context.</param>
    /// <param name="stream">The stream.</param>
    /// <param name="frame">The frame; zero.</param>
    /// <returns>The ratio packed as numerator then denominator.</returns>
    [LibraryImport(FFmpegLibraries.Format, EntryPoint = "av_guess_sample_aspect_ratio")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial AvRational GuessSampleAspectRatio(nint context, nint stream, nint frame);

    /// <summary>Reads the libavcodec version (avcodec_version).</summary>
    /// <returns>The version packed as major, minor, micro.</returns>
    [LibraryImport(FFmpegLibraries.Codec, EntryPoint = "avcodec_version")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint CodecVersion();

    /// <summary>Finds a decoder (avcodec_find_decoder).</summary>
    /// <param name="codecId">The codec identifier.</param>
    /// <returns>The decoder, or zero.</returns>
    [LibraryImport(FFmpegLibraries.Codec, EntryPoint = "avcodec_find_decoder")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint FindDecoder(int codecId);

    /// <summary>Allocates a codec context (avcodec_alloc_context3).</summary>
    /// <param name="codec">The codec.</param>
    /// <returns>The context, or zero.</returns>
    [LibraryImport(FFmpegLibraries.Codec, EntryPoint = "avcodec_alloc_context3")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint AllocateCodecContext(nint codec);

    /// <summary>Copies stream parameters into a codec context (avcodec_parameters_to_context).</summary>
    /// <param name="context">The codec context.</param>
    /// <param name="parameters">The stream parameters.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Codec, EntryPoint = "avcodec_parameters_to_context")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int ParametersToContext(nint context, nint parameters);

    /// <summary>Opens a decoder (avcodec_open2).</summary>
    /// <param name="context">The codec context.</param>
    /// <param name="codec">The codec.</param>
    /// <param name="options">The options; zero.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Codec, EntryPoint = "avcodec_open2")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int OpenCodec(nint context, nint codec, nint options);

    /// <summary>Frees a codec context (avcodec_free_context).</summary>
    /// <param name="context">The context pointer, which is cleared.</param>
    [LibraryImport(FFmpegLibraries.Codec, EntryPoint = "avcodec_free_context")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void FreeCodecContext(nint* context);

    /// <summary>Sends a packet to a decoder (avcodec_send_packet).</summary>
    /// <param name="context">The codec context.</param>
    /// <param name="packet">The packet, or zero to drain.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Codec, EntryPoint = "avcodec_send_packet")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int SendPacket(nint context, nint packet);

    /// <summary>Receives a decoded frame (avcodec_receive_frame).</summary>
    /// <param name="context">The codec context.</param>
    /// <param name="frame">The frame to fill.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Codec, EntryPoint = "avcodec_receive_frame")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int ReceiveFrame(nint context, nint frame);

    /// <summary>Discards buffered decoder state (avcodec_flush_buffers).</summary>
    /// <param name="context">The codec context.</param>
    [LibraryImport(FFmpegLibraries.Codec, EntryPoint = "avcodec_flush_buffers")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void FlushBuffers(nint context);

    /// <summary>Allocates a packet (av_packet_alloc).</summary>
    /// <returns>The packet, or zero.</returns>
    [LibraryImport(FFmpegLibraries.Codec, EntryPoint = "av_packet_alloc")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint AllocatePacket();

    /// <summary>Frees a packet (av_packet_free).</summary>
    /// <param name="packet">The packet pointer, which is cleared.</param>
    [LibraryImport(FFmpegLibraries.Codec, EntryPoint = "av_packet_free")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void FreePacket(nint* packet);

    /// <summary>Releases a packet's buffers (av_packet_unref).</summary>
    /// <param name="packet">The packet.</param>
    [LibraryImport(FFmpegLibraries.Codec, EntryPoint = "av_packet_unref")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void UnreferencePacket(nint packet);

    /// <summary>Finds a side-data entry (av_packet_side_data_get).</summary>
    /// <param name="sideData">The side-data array.</param>
    /// <param name="count">The entry count.</param>
    /// <param name="type">The side-data type.</param>
    /// <returns>The entry, or zero.</returns>
    [LibraryImport(FFmpegLibraries.Codec, EntryPoint = "av_packet_side_data_get")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint GetSideData(nint sideData, int count, int type);

    /// <summary>Reads the libavutil version (avutil_version).</summary>
    /// <returns>The version packed as major, minor, micro.</returns>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "avutil_version")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint UtilVersion();

    /// <summary>Allocates a frame (av_frame_alloc).</summary>
    /// <returns>The frame, or zero.</returns>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_frame_alloc")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint AllocateFrame();

    /// <summary>Frees a frame (av_frame_free).</summary>
    /// <param name="frame">The frame pointer, which is cleared.</param>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_frame_free")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void FreeFrame(nint* frame);

    /// <summary>Releases a frame's buffers (av_frame_unref).</summary>
    /// <param name="frame">The frame.</param>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_frame_unref")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void UnreferenceFrame(nint frame);

    /// <summary>Moves a frame's references to another frame (av_frame_move_ref).</summary>
    /// <param name="destination">The destination.</param>
    /// <param name="source">The source.</param>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_frame_move_ref")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void MoveFrameReference(nint destination, nint source);

    /// <summary>Applies the frame's cropping rectangle (av_frame_apply_cropping).</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="flags">The flags.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_frame_apply_cropping")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int ApplyCropping(nint frame, int flags);

    /// <summary>Sets a dictionary entry (av_dict_set).</summary>
    /// <param name="dictionary">The dictionary pointer.</param>
    /// <param name="key">The NUL-terminated key.</param>
    /// <param name="value">The NUL-terminated value.</param>
    /// <param name="flags">The flags.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_dict_set")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int SetDictionary(nint* dictionary, byte* key, byte* value, int flags);

    /// <summary>Frees a dictionary (av_dict_free).</summary>
    /// <param name="dictionary">The dictionary pointer, which is cleared.</param>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_dict_free")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void FreeDictionary(nint* dictionary);

    /// <summary>Fills a channel layout with the default for a channel count (av_channel_layout_default).</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="channels">The channel count.</param>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_channel_layout_default")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void DefaultChannelLayout(nint layout, int channels);

    /// <summary>Releases a channel layout (av_channel_layout_uninit).</summary>
    /// <param name="layout">The layout.</param>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_channel_layout_uninit")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void UninitializeChannelLayout(nint layout);

    /// <summary>Compares two channel layouts (av_channel_layout_compare).</summary>
    /// <param name="first">The first layout.</param>
    /// <param name="second">The second layout.</param>
    /// <returns>Zero when equal.</returns>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_channel_layout_compare")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int CompareChannelLayouts(nint first, nint second);

    /// <summary>Copies a channel layout (av_channel_layout_copy).</summary>
    /// <param name="destination">The destination.</param>
    /// <param name="source">The source.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_channel_layout_copy")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int CopyChannelLayout(nint destination, nint source);

    /// <summary>Reads a display-matrix rotation in degrees (av_display_rotation_get).</summary>
    /// <param name="matrix">The nine-element matrix.</param>
    /// <returns>The rotation in degrees.</returns>
    [LibraryImport(FFmpegLibraries.Util, EntryPoint = "av_display_rotation_get")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial double DisplayRotation(nint matrix);

    /// <summary>Reads the libswscale version (swscale_version).</summary>
    /// <returns>The version packed as major, minor, micro.</returns>
    [LibraryImport(FFmpegLibraries.Scale, EntryPoint = "swscale_version")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint ScaleVersion();

    /// <summary>Creates or reuses a scaler (sws_getCachedContext).</summary>
    /// <param name="context">The previous scaler, or zero.</param>
    /// <param name="sourceWidth">The source width.</param>
    /// <param name="sourceHeight">The source height.</param>
    /// <param name="sourceFormat">The source pixel format.</param>
    /// <param name="destinationWidth">The destination width.</param>
    /// <param name="destinationHeight">The destination height.</param>
    /// <param name="destinationFormat">The destination pixel format.</param>
    /// <param name="flags">The scaling flags.</param>
    /// <param name="sourceFilter">The source filter; zero.</param>
    /// <param name="destinationFilter">The destination filter; zero.</param>
    /// <param name="parameters">The parameters; zero.</param>
    /// <returns>The scaler, or zero.</returns>
    [LibraryImport(FFmpegLibraries.Scale, EntryPoint = "sws_getCachedContext")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint GetCachedScaler(
        nint context,
        int sourceWidth,
        int sourceHeight,
        int sourceFormat,
        int destinationWidth,
        int destinationHeight,
        int destinationFormat,
        int flags,
        nint sourceFilter,
        nint destinationFilter,
        nint parameters);

    /// <summary>Selects a colour matrix table (sws_getCoefficients).</summary>
    /// <param name="colorspace">The SWS_CS value.</param>
    /// <returns>The table.</returns>
    [LibraryImport(FFmpegLibraries.Scale, EntryPoint = "sws_getCoefficients")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint GetCoefficients(int colorspace);

    /// <summary>Sets the colour matrices and ranges of a scaler (sws_setColorspaceDetails).</summary>
    /// <param name="context">The scaler.</param>
    /// <param name="inverseTable">The source matrix.</param>
    /// <param name="sourceRange">The source range: one for full.</param>
    /// <param name="table">The destination matrix.</param>
    /// <param name="destinationRange">The destination range: one for full.</param>
    /// <param name="brightness">The brightness.</param>
    /// <param name="contrast">The contrast in 16.16 fixed point.</param>
    /// <param name="saturation">The saturation in 16.16 fixed point.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Scale, EntryPoint = "sws_setColorspaceDetails")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int SetColorspaceDetails(nint context, nint inverseTable, int sourceRange, nint table, int destinationRange, int brightness, int contrast, int saturation);

    /// <summary>Converts a picture (sws_scale).</summary>
    /// <param name="context">The scaler.</param>
    /// <param name="sourcePlanes">The source plane pointers.</param>
    /// <param name="sourceStrides">The source strides.</param>
    /// <param name="sourceY">The first source row.</param>
    /// <param name="sourceHeight">The number of source rows.</param>
    /// <param name="destinationPlanes">The destination plane pointers.</param>
    /// <param name="destinationStrides">The destination strides.</param>
    /// <returns>The number of output rows.</returns>
    [LibraryImport(FFmpegLibraries.Scale, EntryPoint = "sws_scale")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int Scale(nint context, nint sourcePlanes, nint sourceStrides, int sourceY, int sourceHeight, nint destinationPlanes, nint destinationStrides);

    /// <summary>Frees a scaler (sws_freeContext).</summary>
    /// <param name="context">The scaler.</param>
    [LibraryImport(FFmpegLibraries.Scale, EntryPoint = "sws_freeContext")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void FreeScaler(nint context);

    /// <summary>Reads the libswresample version (swresample_version).</summary>
    /// <returns>The version packed as major, minor, micro.</returns>
    [LibraryImport(FFmpegLibraries.Resample, EntryPoint = "swresample_version")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint ResampleVersion();

    /// <summary>Allocates a resampler for a conversion (swr_alloc_set_opts2).</summary>
    /// <param name="context">The resampler pointer.</param>
    /// <param name="outputLayout">The output layout.</param>
    /// <param name="outputFormat">The output sample format.</param>
    /// <param name="outputRate">The output rate.</param>
    /// <param name="inputLayout">The input layout.</param>
    /// <param name="inputFormat">The input sample format.</param>
    /// <param name="inputRate">The input rate.</param>
    /// <param name="logOffset">The log offset; zero.</param>
    /// <param name="logContext">The log context; zero.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Resample, EntryPoint = "swr_alloc_set_opts2")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int AllocateResampler(nint* context, nint outputLayout, int outputFormat, int outputRate, nint inputLayout, int inputFormat, int inputRate, int logOffset, nint logContext);

    /// <summary>Initializes a resampler (swr_init).</summary>
    /// <param name="context">The resampler.</param>
    /// <returns>Zero or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Resample, EntryPoint = "swr_init")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int InitializeResampler(nint context);

    /// <summary>Frees a resampler (swr_free).</summary>
    /// <param name="context">The resampler pointer, which is cleared.</param>
    [LibraryImport(FFmpegLibraries.Resample, EntryPoint = "swr_free")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void FreeResampler(nint* context);

    /// <summary>Predicts how many samples a conversion produces (swr_get_out_samples).</summary>
    /// <param name="context">The resampler.</param>
    /// <param name="inputSamples">The input sample count.</param>
    /// <returns>The output sample count or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Resample, EntryPoint = "swr_get_out_samples")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int GetOutputSamples(nint context, int inputSamples);

    /// <summary>Converts audio (swr_convert).</summary>
    /// <param name="context">The resampler.</param>
    /// <param name="output">The output channel pointers.</param>
    /// <param name="outputSamples">The output capacity in samples per channel.</param>
    /// <param name="input">The input channel pointers, or zero to drain.</param>
    /// <param name="inputSamples">The input samples per channel.</param>
    /// <returns>The number of samples produced or a negative error.</returns>
    [LibraryImport(FFmpegLibraries.Resample, EntryPoint = "swr_convert")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int ConvertAudio(nint context, byte** output, int outputSamples, nint input, int inputSamples);

    /// <summary>Reads the resampler's buffered delay (swr_get_delay).</summary>
    /// <param name="context">The resampler.</param>
    /// <param name="baseRate">The rate the result is expressed in.</param>
    /// <returns>The delay.</returns>
    [LibraryImport(FFmpegLibraries.Resample, EntryPoint = "swr_get_delay")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial long GetDelay(nint context, long baseRate);

    /// <summary>Resolves a logical library name.</summary>
    /// <param name="libraryName">The name the import declares.</param>
    /// <param name="assembly">The importing assembly.</param>
    /// <param name="searchPath">The requested search path.</param>
    /// <returns>The loaded library, or zero for default resolution.</returns>
    private static nint Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath) =>
        libraryName.StartsWith("rpf-av", StringComparison.Ordinal) || libraryName.StartsWith("rpf-sw", StringComparison.Ordinal)
            ? FFmpegLibraries.Resolve(libraryName)
            : 0;
}
