// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.FFmpeg;

/// <summary>Audio decoding and conversion to interleaved float samples.</summary>
internal sealed unsafe partial class MediaDecoder
{
    /// <summary>The output rate used until the audio device reports its own.</summary>
    private const int DefaultOutputRate = 48_000;

    /// <summary>The channel count used until the audio device reports its own.</summary>
    private const int DefaultOutputChannels = 2;

    /// <summary>The AVSampleFormat of interleaved 32-bit float.</summary>
    private const int SampleFormatFloat = 3;

    /// <summary>The largest input sample rate accepted.</summary>
    private const int MaximumSampleRate = 384_000;

    /// <summary>The largest input channel count accepted.</summary>
    private const int MaximumChannels = 64;

    /// <summary>The most float samples one converted frame may hold.</summary>
    private const int MaximumPcmSamples = 192_000 * 8 * 2;

    /// <summary>The value of EAGAIN, which FFmpeg returns negated.</summary>
    private static readonly int ErrorAgain = OperatingSystem.IsMacOS() ? 35 : 11;

    /// <summary>The resampler, or zero.</summary>
    private nint _resampler;

    /// <summary>The channel layout the resampler was built for, in native memory, or zero.</summary>
    private nint _inputLayout;

    /// <summary>The sample rate the resampler was built for.</summary>
    private int _inputRate;

    /// <summary>The sample format the resampler was built for.</summary>
    private int _inputFormat = -1;

    /// <summary>Receives an audio frame from the decoder and converts it.</summary>
    /// <returns>An item, or null when no audio frame was ready.</returns>
    private DecodedItem? NextAudio()
    {
        if (_audioDrained)
        {
            return null;
        }

        var got = UnsafeNativeMethods.ReceiveFrame(_audio, _frame);
        if (got == 0)
        {
            try
            {
                return DecodedItem.FromAudio(ConvertAudioFrame());
            }
            finally
            {
                UnsafeNativeMethods.UnreferenceFrame(_frame);
            }
        }

        if (got == EndOfFile)
        {
            _audioDrained = true;
            return null;
        }

        return got == -ErrorAgain ? null : throw new InvalidOperationException("Audio decoder receive failed");
    }

    /// <summary>Converts the decoded audio frame.</summary>
    /// <returns>The samples at the output format.</returns>
    private PcmChunk ConvertAudioFrame()
    {
        EnsureResampler();
        var best = AvMemory.ReadInt64(_frame, _layout.FrameBestEffort);
        long pts;
        if (best == NoTimestamp)
        {
            pts = _fallbackAudio;
        }
        else
        {
            var delay = UnsafeNativeMethods.GetDelay(_resampler, _inputRate) * MediaTicks.PerSecond / _inputRate;
            pts = (_audioTimeBase.ToTicks(best) ?? throw new InvalidOperationException("Audio timestamp overflow")) - _startTicks - delay;
        }

        var input = AvMemory.ReadPointer(_frame, AvLayout.FrameExtendedData);
        return ConvertSamples(input, AvMemory.ReadInt32(_frame, AvLayout.FrameSamples), pts)
            ?? new PcmChunk([], pts, _outputRate, _outputChannels);
    }

    /// <summary>Drains the resampler at the end of the stream.</summary>
    /// <returns>The remaining samples, or null when none are left.</returns>
    private PcmChunk? DrainAudio() => ConvertSamples(0, 0, _fallbackAudio);

    /// <summary>Runs the resampler.</summary>
    /// <param name="input">The input channel pointers, or zero to drain.</param>
    /// <param name="count">The input sample count per channel.</param>
    /// <param name="pts">The presentation time of the first output frame.</param>
    /// <returns>The converted samples, or null when nothing was produced.</returns>
    private PcmChunk? ConvertSamples(nint input, int count, long pts)
    {
        var capacity = UnsafeNativeMethods.GetOutputSamples(_resampler, count);
        if (capacity < 0 || (long)capacity * _outputChannels > MaximumPcmSamples)
        {
            throw new InvalidOperationException("Audio conversion exceeds frame budget");
        }

        var samples = new float[capacity * _outputChannels];
        int produced;
        fixed (float* destination = samples)
        {
            var plane = (byte*)destination;
            produced = UnsafeNativeMethods.ConvertAudio(_resampler, &plane, capacity, input, count);
        }

        if (produced < 0)
        {
            throw new InvalidOperationException("Audio conversion failed");
        }

        if (produced == 0)
        {
            return null;
        }

        Array.Resize(ref samples, produced * _outputChannels);
        _fallbackAudio = pts + (produced * MediaTicks.PerSecond / _outputRate);
        return new(samples, pts, _outputRate, _outputChannels);
    }

    /// <summary>Builds the resampler on first use and rejects mid-stream format changes.</summary>
    private void EnsureResampler()
    {
        var rate = AvMemory.ReadInt32(_frame, _layout.FrameSampleRate);
        var layout = _frame + _layout.FrameChannelLayout;
        var channels = AvMemory.ReadInt32(layout, AvLayout.ChannelLayoutChannels);
        if (rate is <= 0 or > MaximumSampleRate || channels is <= 0 or > MaximumChannels)
        {
            throw new InvalidOperationException("Invalid decoded audio format");
        }

        var format = AvMemory.ReadInt32(_frame, AvLayout.FrameFormat);
        if (_resampler == 0)
        {
            BuildResampler(rate, format, layout);
            return;
        }

        if (_inputRate == rate && _inputFormat == format && UnsafeNativeMethods.CompareChannelLayouts(_inputLayout, layout) == 0)
        {
            return;
        }

        throw new InvalidOperationException("Midstream audio format change unsupported in provider v1");
    }

    /// <summary>Creates the resampler from the decoded format to the device format.</summary>
    /// <param name="rate">The input rate.</param>
    /// <param name="format">The input sample format.</param>
    /// <param name="layout">The input channel layout.</param>
    private void BuildResampler(int rate, int format, nint layout)
    {
        if (format < 0)
        {
            throw new InvalidOperationException("Unsupported decoded sample format");
        }

        var output = (nint)NativeMemory.AllocZeroed(AvLayout.ChannelLayoutBytes);
        try
        {
            UnsafeNativeMethods.DefaultChannelLayout(output, _outputChannels);
            int result;
            fixed (nint* slot = &_resampler)
            {
                result = UnsafeNativeMethods.AllocateResampler(slot, output, SampleFormatFloat, _outputRate, layout, format, rate, 0, 0);
            }

            if (result < 0 || _resampler == 0 || UnsafeNativeMethods.InitializeResampler(_resampler) < 0)
            {
                throw new InvalidOperationException("Cannot initialize audio converter");
            }
        }
        finally
        {
            UnsafeNativeMethods.UninitializeChannelLayout(output);
            NativeMemory.Free((void*)output);
        }

        _inputRate = rate;
        _inputFormat = format;
        _inputLayout = (nint)NativeMemory.AllocZeroed(AvLayout.ChannelLayoutBytes);
        if (UnsafeNativeMethods.CopyChannelLayout(_inputLayout, layout) >= 0)
        {
            return;
        }

        throw new InvalidOperationException("Cannot retain audio channel layout");
    }

    /// <summary>Releases the resampler and the retained input layout.</summary>
    private void FreeResampler()
    {
        var resampler = _resampler;
        if (resampler != 0)
        {
            UnsafeNativeMethods.FreeResampler(&resampler);
        }

        _resampler = 0;
        if (_inputLayout != 0)
        {
            UnsafeNativeMethods.UninitializeChannelLayout(_inputLayout);
            NativeMemory.Free((void*)_inputLayout);
            _inputLayout = 0;
        }

        _inputRate = 0;
        _inputFormat = -1;
    }
}
