// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.FFmpeg;

/// <summary>Opens a local media file or an http or https source with FFmpeg and decodes it to RGBA pictures and float PCM. Use it from one thread.</summary>
internal sealed unsafe partial class MediaDecoder : IDisposable
{
    /// <summary>The AVMediaType of video.</summary>
    private const int MediaTypeVideo = 0;

    /// <summary>The AVMediaType of audio.</summary>
    private const int MediaTypeAudio = 1;

    /// <summary>The seek flag that lands on or before the target (AVSEEK_FLAG_BACKWARD).</summary>
    private const int SeekBackward = 1;

    /// <summary>The AVIO flag that marks a seekable source (AVIO_SEEKABLE_NORMAL).</summary>
    private const int SeekableNormal = 1;

    /// <summary>The largest picture edge accepted.</summary>
    private const int MaximumDimension = 8192;

    /// <summary>The bytes per RGBA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The converted frames that must fit the budget together.</summary>
    private const int RetainedFrames = 2;

    /// <summary>The AVPacketSideData type of the display matrix.</summary>
    private const int DisplayMatrixType = 5;

    /// <summary>The smallest side-data size that holds a nine-element display matrix.</summary>
    private const int DisplayMatrixBytes = 36;

    /// <summary>The rotation in degrees below which a picture counts as upright.</summary>
    private const double RotationTolerance = 0.01;

    /// <summary>The deadline for reading one packet, in milliseconds.</summary>
    private const long ReadDeadlineMilliseconds = 10_000;

    /// <summary>The negative of the FFmpeg end-of-file tag.</summary>
    private const int EndOfFile = -0x20464F45;

    /// <summary>The value FFmpeg uses for an unknown timestamp.</summary>
    private const long NoTimestamp = long.MinValue;

    /// <summary>The media source opened.</summary>
    private readonly string _path;

    /// <summary>The field offsets of the loaded FFmpeg.</summary>
    private readonly AvLayout _layout;

    /// <summary>The cancellation state shared with FFmpeg's I/O callback.</summary>
    private readonly InterruptState _interrupt;

    /// <summary>The receiver of download progress for a network source, or null.</summary>
    private readonly NetworkProgressHandler? _progress;

    /// <summary>The byte budget for retained pictures.</summary>
    private readonly ulong _maximumVideoBytes;

    /// <summary>The managed download serving a network source, or null for a file.</summary>
    private NetworkSource? _network;

    /// <summary>The demuxer.</summary>
    private nint _format;

    /// <summary>The video decoder, or zero.</summary>
    private nint _video;

    /// <summary>The audio decoder, or zero.</summary>
    private nint _audio;

    /// <summary>The reusable packet.</summary>
    private nint _packet;

    /// <summary>The reusable frame.</summary>
    private nint _frame;

    /// <summary>The held late video frame.</summary>
    private nint _lateFrame;

    /// <summary>The video stream index, or -1.</summary>
    private int _videoIndex = -1;

    /// <summary>The audio stream index, or -1.</summary>
    private int _audioIndex = -1;

    /// <summary>The video time base.</summary>
    private AvRational _videoTimeBase;

    /// <summary>The audio time base.</summary>
    private AvRational _audioTimeBase;

    /// <summary>The ticks of the container's start time.</summary>
    private long _startTicks;

    /// <summary>Whether a read packet has not yet been consumed.</summary>
    private bool _packetPending;

    /// <summary>Whether the demuxer reached the end.</summary>
    private bool _endOfInput;

    /// <summary>Whether the video decoder was told to drain.</summary>
    private bool _videoFlushed;

    /// <summary>Whether the audio decoder was told to drain.</summary>
    private bool _audioFlushed;

    /// <summary>Whether the video decoder has no more frames.</summary>
    private bool _videoDrained;

    /// <summary>Whether the audio decoder has no more frames.</summary>
    private bool _audioDrained;

    /// <summary>Whether the resampler has been drained.</summary>
    private bool _resamplerDrained;

    /// <summary>The output sample rate.</summary>
    private int _outputRate = DefaultOutputRate;

    /// <summary>The output channel count.</summary>
    private int _outputChannels = DefaultOutputChannels;

    /// <summary>The timestamp assumed for the next video frame without one.</summary>
    private long _fallbackVideo;

    /// <summary>The timestamp assumed for the next audio frame without one.</summary>
    private long _fallbackAudio;

    /// <summary>Initializes a new instance of the <see cref="MediaDecoder"/> class.</summary>
    /// <param name="path">The media path.</param>
    /// <param name="layout">The field offsets.</param>
    /// <param name="interrupt">The cancellation state.</param>
    /// <param name="maximumVideoBytes">The byte budget for retained pictures.</param>
    /// <param name="progress">The download progress receiver for a network source.</param>
    private MediaDecoder(string path, AvLayout layout, InterruptState interrupt, ulong maximumVideoBytes, NetworkProgressHandler? progress)
    {
        _progress = progress;
        _path = path;
        _layout = layout;
        _interrupt = interrupt;
        _maximumVideoBytes = maximumVideoBytes;
        Metadata = new(0, 0, 0, null, false, false, false);
    }

    /// <summary>Gets what the source contains.</summary>
    internal MediaMetadata Metadata { get; private set; }

    /// <inheritdoc />
    public void Dispose()
    {
        FreeResampler();
        UnsafeNativeMethods.FreeScaler(_scaler);
        _scaler = 0;
        ReleaseFrame(ref _frame);
        ReleaseFrame(ref _lateFrame);
        var packet = _packet;
        UnsafeNativeMethods.FreePacket(&packet);
        _packet = 0;
        ReleaseCodec(ref _video);
        ReleaseCodec(ref _audio);
        var format = _format;
        UnsafeNativeMethods.CloseInput(&format);
        _format = 0;
        _network?.Dispose();
        _network = null;
        _interrupt.Dispose();
    }

    /// <summary>Opens a media file.</summary>
    /// <param name="path">The absolute path of a regular file.</param>
    /// <param name="epoch">The cancelling counter.</param>
    /// <param name="expected">The epoch value the open is valid under.</param>
    /// <param name="threads">The decoder thread count.</param>
    /// <param name="videoBytes">The byte budget for retained pictures.</param>
    /// <param name="progress">The download progress receiver for a network source.</param>
    /// <returns>The decoder.</returns>
    /// <exception cref="InvalidOperationException">The file cannot be opened or decoded.</exception>
    internal static MediaDecoder Open(string path, EpochCounter epoch, long expected, int threads, ulong videoBytes, NetworkProgressHandler? progress = null)
    {
        if (!FFmpegLibraries.TryInitialize() || FFmpegLibraries.Layout is not { } layout)
        {
            throw new InvalidOperationException("FFmpeg is not installed or its version is not supported");
        }

        if (!NetworkSource.IsNetwork(path) && !File.Exists(path))
        {
            throw new InvalidOperationException("The media source is neither a local file nor an http or https address");
        }

        var decoder = new MediaDecoder(path, layout, new(epoch, expected), videoBytes, progress);
        try
        {
            decoder.Initialize(threads);
            return decoder;
        }
        catch
        {
            decoder.Dispose();
            throw;
        }
    }

    /// <summary>Tells the decoder the output format of the audio device.</summary>
    /// <param name="rate">The device sample rate.</param>
    /// <param name="channels">The device channel count.</param>
    internal void ConfigureAudio(int rate, int channels)
    {
        _outputRate = rate;
        _outputChannels = channels;
    }

    /// <summary>Accepts a newer epoch after the owner changed state.</summary>
    /// <param name="epoch">The new epoch.</param>
    internal void ResumeIo(long epoch) => _interrupt.Resume(epoch);

    /// <summary>Seeks to a position and discards buffered data.</summary>
    /// <param name="position">The target in ticks.</param>
    /// <param name="epoch">The epoch the seek is valid under.</param>
    /// <exception cref="InvalidOperationException">The source cannot seek or the seek failed.</exception>
    internal void Seek(long position, long epoch)
    {
        ResumeIo(epoch);
        if (!Metadata.Seekable)
        {
            throw new InvalidOperationException("Media source does not support seeking");
        }

        var target = checked((position + _startTicks) / MediaTicks.PerMicrosecond);
        if (UnsafeNativeMethods.SeekFile(_format, -1, long.MinValue, target, target, SeekBackward) < 0)
        {
            throw new InvalidOperationException("Media seek failed");
        }

        FlushAfterSeek(position);
    }

    /// <summary>Produces the next decoded item.</summary>
    /// <param name="staleCutoff">Returns the time before which a video frame is too late to show, or null to keep every frame.</param>
    /// <returns>The item.</returns>
    /// <exception cref="InvalidOperationException">Decoding failed.</exception>
    internal DecodedItem Next(Func<long?> staleCutoff)
    {
        if (_interrupt.Interrupted)
        {
            return DecodedItem.Interrupted;
        }

        return NextVideo(staleCutoff) ?? NextAudio() ?? (_endOfInput ? DrainOnEnd() : ReadPacket());
    }

    /// <summary>Tells a decoder there is no more input.</summary>
    /// <param name="context">The codec context.</param>
    /// <returns>Whether the drain request was accepted.</returns>
    private static bool DrainDecoder(nint context)
    {
        var result = UnsafeNativeMethods.SendPacket(context, 0);
        if (result >= 0 || result == EndOfFile)
        {
            return true;
        }

        return result == -ErrorAgain ? false : throw new InvalidOperationException("EOF drain failed");
    }

    /// <summary>Frees a frame and clears the pointer.</summary>
    /// <param name="frame">The frame pointer.</param>
    private static void ReleaseFrame(ref nint frame)
    {
        var value = frame;
        UnsafeNativeMethods.FreeFrame(&value);
        frame = 0;
    }

    /// <summary>Frees a codec context and clears the pointer.</summary>
    /// <param name="context">The codec context pointer.</param>
    private static void ReleaseCodec(ref nint context)
    {
        var value = context;
        UnsafeNativeMethods.FreeCodecContext(&value);
        context = 0;
    }

    /// <summary>Opens the demuxer, probes streams and opens decoders.</summary>
    /// <param name="threads">The decoder thread count.</param>
    private void Initialize(int threads)
    {
        _format = UnsafeNativeMethods.AllocateFormat();
        if (_format == 0)
        {
            throw new InvalidOperationException("Cannot allocate media demuxer");
        }

        // The cancellation callback is installed before open and probe so a stalled open can be interrupted.
        AvMemory.WritePointer(_format, _layout.FormatInterruptCallback, InterruptState.CallbackAddress);
        AvMemory.WritePointer(_format, _layout.FormatInterruptCallback + sizeof(nint), _interrupt.Opaque);
        if (NetworkSource.IsNetwork(_path))
        {
            _network = NetworkSource.Open(_path, _interrupt, _progress);
            AvMemory.WritePointer(_format, AvLayout.FormatIo, _network.Io);
        }

        OpenInput();
        if (UnsafeNativeMethods.FindStreamInfo(_format, 0) < 0)
        {
            throw new InvalidOperationException("Cannot probe media");
        }

        var start = AvMemory.ReadInt64(_format, _layout.FormatStartTime);
        _startTicks = start == NoTimestamp ? 0 : start * MediaTicks.PerMicrosecond;
        _videoIndex = UnsafeNativeMethods.FindBestStream(_format, MediaTypeVideo, -1, -1, 0, 0);
        _audioIndex = UnsafeNativeMethods.FindBestStream(_format, MediaTypeAudio, -1, -1, 0, 0);
        Metadata = OpenStreams(threads);
        AllocateBuffers();
    }

    /// <summary>Opens the decoders and describes what the source contains.</summary>
    /// <param name="threads">The decoder thread count.</param>
    /// <returns>The metadata.</returns>
    private MediaMetadata OpenStreams(int threads)
    {
        var duration = AvMemory.ReadInt64(_format, _layout.FormatDuration);
        var video = OpenVideo(threads);
        var audio = OpenAudio(threads);
        if (video is null && !audio)
        {
            throw new InvalidOperationException("No supported audio/video stream");
        }

        var (width, height, aspect) = video ?? default;
        return new(width, height, aspect, duration >= 0 ? duration * MediaTicks.PerMicrosecond : null, audio, video is not null, IsSeekable());
    }

    /// <summary>Checks whether the source supports random access.</summary>
    /// <returns>Whether seeking is possible.</returns>
    private bool IsSeekable()
    {
        var io = AvMemory.ReadPointer(_format, AvLayout.FormatIo);
        return io != 0 && (AvMemory.ReadInt32(io, _layout.IoSeekable) & SeekableNormal) != 0;
    }

    /// <summary>Allocates the reusable packet and frames.</summary>
    private void AllocateBuffers()
    {
        _packet = UnsafeNativeMethods.AllocatePacket();
        _frame = UnsafeNativeMethods.AllocateFrame();
        _lateFrame = UnsafeNativeMethods.AllocateFrame();
        if (_packet != 0 && _frame != 0 && _lateFrame != 0)
        {
            return;
        }

        throw new InvalidOperationException("Cannot allocate media decode buffers");
    }

    /// <summary>Opens the file for reading with only the file protocol allowed.</summary>
    private void OpenInput()
    {
        nint options = 0;
        fixed (byte* key = "protocol_whitelist\0"u8)
        {
            fixed (byte* value = "file\0"u8)
            {
                _ = UnsafeNativeMethods.SetDictionary(&options, key, value, 0);
            }
        }

        var path = Encoding.UTF8.GetBytes($"{_path}\0");
        int opened;
        fixed (byte* url = path)
        {
            var format = _format;
            opened = UnsafeNativeMethods.OpenInput(&format, url, 0, &options);
            _format = format;
        }

        UnsafeNativeMethods.FreeDictionary(&options);
        if (opened >= 0)
        {
            return;
        }

        throw new InvalidOperationException(_interrupt.Interrupted ? "Media open cancelled" : "Cannot open media");
    }

    /// <summary>Opens the video decoder if the source has video.</summary>
    /// <param name="threads">The decoder thread count.</param>
    /// <returns>The picture size and aspect, or null without video.</returns>
    private (int Width, int Height, double Aspect)? OpenVideo(int threads)
    {
        if (_videoIndex < 0)
        {
            _videoDrained = true;
            _videoFlushed = true;
            return null;
        }

        var stream = StreamAt(_videoIndex);
        _video = OpenCodec(stream, threads);
        _videoTimeBase = AvMemory.ReadRational(stream, AvLayout.StreamTimeBase);
        var width = AvMemory.ReadInt32(_video, _layout.CodecWidth);
        var height = AvMemory.ReadInt32(_video, _layout.CodecHeight);
        ValidateVideoSize(width, height);
        RejectRotation(AvMemory.ReadPointer(stream, AvLayout.StreamParameters));
        var sar = UnsafeNativeMethods.GuessSampleAspectRatio(_format, stream, 0);
        var factor = sar.Numerator > 0 && sar.Denominator > 0 ? (double)sar.Numerator / sar.Denominator : 1.0;
        return (width, height, (double)width / height * factor);
    }

    /// <summary>Opens the audio decoder if the source has audio.</summary>
    /// <param name="threads">The decoder thread count.</param>
    /// <returns>Whether audio will be played.</returns>
    private bool OpenAudio(int threads)
    {
        if (_audioIndex < 0)
        {
            _audioDrained = true;
            _audioFlushed = true;
            _resamplerDrained = true;
            return false;
        }

        var stream = StreamAt(_audioIndex);
        _audio = OpenCodec(stream, threads);
        _audioTimeBase = AvMemory.ReadRational(stream, AvLayout.StreamTimeBase);
        return true;
    }

    /// <summary>Gets the stream at an index.</summary>
    /// <param name="index">The stream index.</param>
    /// <returns>The AVStream pointer.</returns>
    private nint StreamAt(int index) => AvMemory.ReadPointer(AvMemory.ReadPointer(_format, AvLayout.FormatStreams), index * sizeof(nint));

    /// <summary>Allocates and opens a decoder for a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="threads">The decoder thread count.</param>
    /// <returns>The codec context.</returns>
    private nint OpenCodec(nint stream, int threads)
    {
        var parameters = AvMemory.ReadPointer(stream, AvLayout.StreamParameters);
        var codec = UnsafeNativeMethods.FindDecoder(AvMemory.ReadInt32(parameters, AvLayout.ParametersCodecId));
        if (codec == 0)
        {
            throw new InvalidOperationException("Unsupported media codec");
        }

        var context = UnsafeNativeMethods.AllocateCodecContext(codec);
        if (context == 0)
        {
            throw new InvalidOperationException("Cannot allocate codec context");
        }

        AvMemory.WriteInt32(context, _layout.CodecThreadCount, threads);
        AvMemory.WriteInt64(context, _layout.CodecMaxPixels, (long)MaximumDimension * MaximumDimension);
        if (UnsafeNativeMethods.ParametersToContext(context, parameters) < 0 || UnsafeNativeMethods.OpenCodec(context, codec, 0) < 0)
        {
            UnsafeNativeMethods.FreeCodecContext(&context);
            throw new InvalidOperationException("Cannot initialize media decoder");
        }

        return context;
    }

    /// <summary>Rejects pictures that need rotating, which this provider cannot do.</summary>
    /// <param name="parameters">The stream's codec parameters.</param>
    private void RejectRotation(nint parameters)
    {
        var data = AvMemory.ReadPointer(parameters, _layout.ParametersSideData);
        var count = AvMemory.ReadInt32(parameters, _layout.ParametersSideDataCount);
        var entry = UnsafeNativeMethods.GetSideData(data, count, DisplayMatrixType);
        if (entry == 0 || AvMemory.ReadInt64(entry, AvLayout.SideDataSize) < DisplayMatrixBytes)
        {
            return;
        }

        var matrix = AvMemory.ReadPointer(entry, 0);
        if (matrix == 0 || Math.Abs(UnsafeNativeMethods.DisplayRotation(matrix)) <= RotationTolerance)
        {
            return;
        }

        throw new InvalidOperationException("Rotated media requires an orientation converter unavailable in provider v1");
    }

    /// <summary>Checks a picture size against the dimension and byte limits.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private void ValidateVideoSize(int width, int height)
    {
        if (width <= 0 || height <= 0 || width > MaximumDimension || height > MaximumDimension
            || (ulong)width * (ulong)height * BytesPerPixel > _maximumVideoBytes)
        {
            throw new InvalidOperationException("Decoded video exceeds configured dimensions/byte budget");
        }

        // The published frame stays alive until its replacement exists, so two converted frames must fit.
        if ((ulong)width * (ulong)height * BytesPerPixel * RetainedFrames <= _maximumVideoBytes)
        {
            return;
        }

        throw new InvalidOperationException("Video byte budget must retain at least two converted frames");
    }

    /// <summary>Resets decoding state after the demuxer moved.</summary>
    /// <param name="position">The seek target.</param>
    private void FlushAfterSeek(long position)
    {
        if (_video != 0)
        {
            UnsafeNativeMethods.FlushBuffers(_video);
        }

        if (_audio != 0)
        {
            UnsafeNativeMethods.FlushBuffers(_audio);
        }

        UnsafeNativeMethods.UnreferencePacket(_packet);
        UnsafeNativeMethods.UnreferenceFrame(_frame);
        UnsafeNativeMethods.UnreferenceFrame(_lateFrame);
        _lateTiming = null;
        _latePreviewDeadline = Environment.TickCount64 + LatePreviewMilliseconds;
        _packetPending = false;
        FreeResampler();
        _endOfInput = false;
        _videoFlushed = _video == 0;
        _audioFlushed = _audio == 0;
        _videoDrained = _video == 0;
        _audioDrained = _audio == 0;
        _resamplerDrained = _audio == 0;
        _fallbackAudio = position;
        _fallbackVideo = position;
    }

    /// <summary>Handles a decoding step after the demuxer reached the end: drains decoders and the resampler.</summary>
    /// <returns>The next item, or the end marker.</returns>
    private DecodedItem DrainOnEnd()
    {
        if (!_videoFlushed)
        {
            _videoFlushed = DrainDecoder(_video);
        }

        if (!_audioFlushed)
        {
            _audioFlushed = DrainDecoder(_audio);
        }

        if (_audioDrained && !_resamplerDrained)
        {
            _resamplerDrained = true;
            if (_resampler != 0 && DrainAudio() is { } pcm)
            {
                _resamplerDrained = false;
                return DecodedItem.FromAudio(pcm);
            }
        }

        return _videoDrained && _audioDrained && _resamplerDrained ? DecodedItem.End : DecodedItem.NeedInput;
    }

    /// <summary>Reads one packet and feeds it to its decoder.</summary>
    /// <returns>Always the need-input result unless reading was cancelled or ended.</returns>
    private DecodedItem ReadPacket()
    {
        if (!_packetPending && FetchPacket() is { } early)
        {
            return early;
        }

        var index = AvMemory.ReadInt32(_packet, AvLayout.PacketStreamIndex);
        var context = DecoderFor(index);
        if (context != 0)
        {
            var sent = UnsafeNativeMethods.SendPacket(context, _packet);
            if (sent == -ErrorAgain)
            {
                return DecodedItem.NeedInput;
            }

            if (sent < 0)
            {
                ConsumePacket();
                throw new InvalidOperationException("Media decoder send failed");
            }
        }

        ConsumePacket();
        return DecodedItem.NeedInput;
    }

    /// <summary>Reads the next packet from the demuxer.</summary>
    /// <returns>A result to return at once when nothing was read, or null when a packet is pending.</returns>
    private DecodedItem? FetchPacket()
    {
        _interrupt.SetDeadline(ReadDeadlineMilliseconds);
        var read = UnsafeNativeMethods.ReadFrame(_format, _packet);
        if (read == EndOfFile)
        {
            _endOfInput = true;
            return DecodedItem.NeedInput;
        }

        if (read >= 0)
        {
            _packetPending = true;
            return null;
        }

        return _interrupt.Interrupted ? DecodedItem.Interrupted : throw new InvalidOperationException("Media read failed or exceeded deadline");
    }

    /// <summary>Picks the decoder that handles a stream.</summary>
    /// <param name="streamIndex">The packet's stream index.</param>
    /// <returns>The codec context, or zero when the stream is ignored.</returns>
    private nint DecoderFor(int streamIndex)
    {
        if (streamIndex == _videoIndex)
        {
            return _video;
        }

        return streamIndex == _audioIndex ? _audio : 0;
    }

    /// <summary>Runs the scaler into a pinned buffer.</summary>
    /// <param name="pixels">The destination.</param>
    /// <param name="stride">The destination stride.</param>
    /// <param name="height">The picture height.</param>
    private void ScaleInto(byte[] pixels, int stride, int height)
    {
        var planes = stackalloc nint[PlaneCount];
        var strides = stackalloc int[PlaneCount];
        planes[0] = Marshal.UnsafeAddrOfPinnedArrayElement(pixels, 0);
        strides[0] = stride;
        var rows = UnsafeNativeMethods.Scale(_scaler, _frame + AvLayout.FrameData, _frame + AvLayout.FrameLineSize, 0, height, (nint)planes, (nint)strides);
        if (rows == height)
        {
            return;
        }

        throw new InvalidOperationException("Video conversion failed");
    }

    /// <summary>Releases the pending packet's buffers.</summary>
    private void ConsumePacket()
    {
        UnsafeNativeMethods.UnreferencePacket(_packet);
        _packetPending = false;
    }
}
